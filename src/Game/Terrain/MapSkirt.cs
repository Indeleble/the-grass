using System;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The skirt of the map (ADR-0017 D6): flat ground around the drawn terrain, out to the view distance, at the height and
/// colour of the nearest edge cell. It replaces the engine's plain background, which left a dark wall between the edge and
/// a floor at height 0. Built from the replica, and again when its edge cells change (see
/// <see cref="SkirtStaleness"/>); it has no simulation, plants or water and is not part of picking. A rebuild keeps the node,
/// the mesh, the material and the arrays, and only writes heights and colours again: it can happen on many frames in a
/// row while a work site reaches the edge.
/// </summary>
public sealed class MapSkirt : IDisposable
{
    /// <summary>The cells the engine draws on each side: the map plus the margin that completes its last region (D125).</summary>
    public readonly record struct DrawnCells(int Columns, int Rows);

    // The surface as the engine takes it; the indices and normals never change, so they are set once.
    private readonly Godot.Collections.Array _arrays = [];
    private readonly ArrayMesh _mesh = new();
    private readonly StandardMaterial3D _material = SkirtMaterial();
    private readonly EdgeGround _ground;
    private readonly Ribbon _ribbon;

    private MapSkirt(EdgeGround ground, Ribbon ribbon)
    {
        _ground = ground;
        _ribbon = ribbon;
        _arrays.Resize((int)Mesh.ArrayType.Max);
        var normals = new Vector3[ribbon.Vertices.Length];
        Array.Fill(normals, Vector3.Up);
        _arrays[(int)Mesh.ArrayType.Normal] = normals;
        _arrays[(int)Mesh.ArrayType.Index] = ribbon.Indices;
        Node = new MeshInstance3D
        {
            Name = "MapSkirt",
            Mesh = _mesh,
            // Ground only: it casts no shadow and hides nothing from the picking, which does not know it.
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        Rebuild();
    }

    /// <summary>The node that draws the skirt: the same one through every rebuild.</summary>
    public MeshInstance3D Node { get; }

    /// <param name="drawn">The grid the terrain engine draws; the skirt starts where it ends.</param>
    /// <param name="viewDistanceM">How far from the edge the skirt reaches (<c>view_distance_m</c> of data/).</param>
    public static MapSkirt Create(
        TerrainHeightSampler heights,
        MirrorLayer<byte> substrate,
        SubstratePalette palette,
        TerrainHeightLayout layout,
        DrawnCells drawn,
        float viewDistanceM)
    {
        ArgumentNullException.ThrowIfNull(heights);
        ArgumentNullException.ThrowIfNull(substrate);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(viewDistanceM);

        var cell = layout.CellSideMetres;
        // The engine puts the first and last height points at the centres of the first and last drawn cells.
        var west = cell / 2f;
        var north = cell / 2f;
        var east = (drawn.Columns - 0.5f) * cell;
        var south = (drawn.Rows - 0.5f) * cell;

        var alongX = AlongAxis(drawn.Columns, cell, viewDistanceM);
        var alongZ = InnerOnly(AlongAxis(drawn.Rows, cell, viewDistanceM));
        var ribbon = new Ribbon((alongX.Length + alongZ.Length) * 2);
        // North and south run the whole width, so they also cover the four corners; west and east run between them.
        // On the east and south the engine drops the last vertices of a coarse level, so its terrain can end short of
        // the drawn edge (a gap of 2^(level+1) - 2 m). The skirt starts at the last cell centre of the map instead, under
        // the flat margin, which has the same height: nothing is left uncovered at any level of detail.
        var eastStart = (layout.WidthCells - 0.5f) * cell;
        var southStart = (layout.HeightCells - 0.5f) * cell;
        ribbon.AddStrip(alongX, north, north - viewDistanceM, horizontalAlong: true);
        ribbon.AddStrip(alongX, southStart, south + viewDistanceM, horizontalAlong: true, UnderMargin);
        ribbon.AddStrip(alongZ, west, west - viewDistanceM, horizontalAlong: false);
        ribbon.AddStrip(alongZ, eastStart, east + viewDistanceM, horizontalAlong: false, UnderMargin);

        return new MapSkirt(new EdgeGround(heights, substrate, palette, layout), ribbon);
    }

    /// <summary>Copies the height and colour of the edge cells again, into the same mesh.</summary>
    public void Rebuild()
    {
        var vertices = _ribbon.Vertices;
        var colours = _ribbon.Colours;
        for (var pair = 0; pair < _ribbon.Samples.Length; pair++)
        {
            var sample = _ribbon.Samples[pair];
            var (height, colour) = _ground.At(sample.At.X, sample.At.Y);
            var (inner, outer) = (pair * 2, (pair * 2) + 1);
            vertices[inner].Y = vertices[outer].Y = height - sample.Lowering;
            colours[inner] = colours[outer] = colour;
        }

        // Disposed here: left to the collector, each rebuild would hold on to a copy of the arrays for a while.
        using Variant vertexData = vertices;
        using Variant colourData = colours;
        _arrays[(int)Mesh.ArrayType.Vertex] = vertexData;
        _arrays[(int)Mesh.ArrayType.Color] = colourData;
        _mesh.ClearSurfaces();
        _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, _arrays);
        _mesh.SurfaceSetMaterial(0, _material);
    }

    /// <summary>Releases the resources; the node belongs to the tree it was added to.</summary>
    public void Dispose()
    {
        _mesh.Dispose();
        _material.Dispose();
        _arrays.Dispose();
    }

    private static StandardMaterial3D SkirtMaterial() => new()
    {
        VertexColorUseAsAlbedo = true,
        // The colours are bytes as the terrain's colour map holds them.
        VertexColorIsSrgb = true,
        // With culling off the engine lights a back face with the normal turned over, so the winding is right instead.
        CullMode = BaseMaterial3D.CullModeEnum.Back,
        Roughness = 1f,
    };

    // A technical value, not a design one: just enough to stop the skirt fighting the terrain margin over the same depth.
    private const float UnderMargin = 0.02f;

    // The points along one side: a step past each end (the corner) and the centre of every drawn cell.
    private static float[] AlongAxis(int cells, float cell, float distance)
    {
        var points = new float[cells + 2];
        points[0] = (cell / 2f) - distance;
        for (var index = 0; index < cells; index++)
        {
            points[index + 1] = (index + 0.5f) * cell;
        }

        points[^1] = ((cells - 0.5f) * cell) + distance;
        return points;
    }

    private static float[] InnerOnly(float[] along) => along[1..^1];

    // What the skirt copies: the height and colour of the edge cell nearest to a point, as the replica gives them.
    private sealed class EdgeGround(
        TerrainHeightSampler heights, MirrorLayer<byte> substrate, SubstratePalette palette, TerrainHeightLayout layout)
    {
        public (float Height, Color Colour) At(float x, float z)
        {
            var column = Math.Clamp((int)MathF.Floor(x / layout.CellSideMetres), 0, layout.WidthCells - 1);
            var row = Math.Clamp((int)MathF.Floor(z / layout.CellSideMetres), 0, layout.HeightCells - 1);
            var paint = palette.ColourOf(substrate.Chunk(layout.ChunkOf(column, row))[layout.IndexInChunk(column, row)]);

            // The sampler clamps to the edge cell, so a point outside the map takes its height.
            return (heights.HeightAt(new WorldPoint(x, z)), Color.Color8(paint.Red, paint.Green, paint.Blue));
        }
    }

    // Where a pair of vertices (one on each line of a strip) takes its ground from.
    private readonly record struct Sample(Vector2 At, float Lowering);

    // The geometry that does not change: the plan of every vertex, its triangles and where each pair samples. The sizes
    // are exact and filled once.
    private sealed class Ribbon(int pairs)
    {
        private const int IndicesPerQuad = 6;
        private const int Strips = 4;

        private int _pair;
        private int _index;

        public Vector3[] Vertices { get; } = new Vector3[pairs * 2];

        public Color[] Colours { get; } = new Color[pairs * 2];

        public int[] Indices { get; } = new int[(pairs - Strips) * IndicesPerQuad];

        public Sample[] Samples { get; } = new Sample[pairs];

        // The strip is a row of quads between two lines parallel to the side: the one on the edge of the drawn terrain
        // and the one at the view distance. Each pair of vertices shares the height and colour of the edge cell.
        public void AddStrip(float[] along, float inner, float outer, bool horizontalAlong, float lowering = 0f)
        {
            var first = _pair * 2;
            // North and east have the outer line on the side that makes the order clockwise from above.
            var facesUp = horizontalAlong ? outer < inner : outer > inner;
            foreach (var position in along)
            {
                Samples[_pair] = new Sample(PlanOf(horizontalAlong, position, inner), lowering);
                AddVertex(_pair * 2, PlanOf(horizontalAlong, position, inner));
                AddVertex((_pair * 2) + 1, PlanOf(horizontalAlong, position, outer));
                _pair++;
            }

            for (var step = 0; step < along.Length - 1; step++)
            {
                var a = first + (step * 2);
                // Seen from above, the faces must run clockwise; the south and west strips grow the other way.
                ReadOnlySpan<int> quad = facesUp ? [a, a + 1, a + 2, a + 1, a + 3, a + 2] : [a, a + 2, a + 1, a + 1, a + 2, a + 3];
                quad.CopyTo(Indices.AsSpan(_index));
                _index += IndicesPerQuad;
            }
        }

        private static Vector2 PlanOf(bool horizontalAlong, float along, float across) =>
            horizontalAlong ? new Vector2(along, across) : new Vector2(across, along);

        private void AddVertex(int index, Vector2 plan) => Vertices[index] = new Vector3(plan.X, 0f, plan.Y);
    }
}
