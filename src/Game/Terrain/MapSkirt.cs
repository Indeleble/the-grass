using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The skirt of the map (ADR-0017 D6): flat ground around the drawn terrain, out to the view distance, at the height and
/// colour of the nearest edge cell. It replaces the engine's plain background, which left a dark wall between the edge and
/// a floor at height 0. Built from the replica, and again when its edge cells change (see
/// <see cref="SkirtStaleness"/>); it has no simulation, plants or water and is not part of picking.
/// </summary>
public static class MapSkirt
{
    /// <summary>The cells the engine draws on each side: the map plus the margin that completes its last region (D125).</summary>
    public readonly record struct DrawnCells(int Columns, int Rows);

    /// <param name="drawn">The grid the terrain engine draws; the skirt starts where it ends.</param>
    /// <param name="viewDistanceM">How far from the edge the skirt reaches (<c>view_distance_m</c> of data/).</param>
    public static MeshInstance3D Create(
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

        var ground = new EdgeGround(heights, substrate, palette, layout);
        var builder = new RibbonBuilder();
        var alongX = AlongAxis(drawn.Columns, cell, viewDistanceM);
        var alongZ = AlongAxis(drawn.Rows, cell, viewDistanceM);
        // North and south run the whole width, so they also cover the four corners; west and east run between them.
        // On the east and south the engine drops the last vertices of a coarse level, so its terrain can end short of
        // the drawn edge (a gap of 2^(level+1) - 2 m). The skirt starts at the last cell centre of the map instead, under
        // the flat margin, which has the same height: nothing is left uncovered at any level of detail.
        var eastStart = (layout.WidthCells - 0.5f) * cell;
        var southStart = (layout.HeightCells - 0.5f) * cell;
        builder.AddStrip(ground, alongX, north, north - viewDistanceM, horizontalAlong: true);
        builder.AddStrip(ground, alongX, southStart, south + viewDistanceM, horizontalAlong: true, UnderMargin);
        builder.AddStrip(ground, InnerOnly(alongZ), west, west - viewDistanceM, horizontalAlong: false);
        builder.AddStrip(ground, InnerOnly(alongZ), eastStart, east + viewDistanceM, horizontalAlong: false, UnderMargin);

        return new MeshInstance3D
        {
            Name = "MapSkirt",
            Mesh = builder.ToMesh(),
            // Ground only: it casts no shadow and hides nothing from the picking, which does not know it.
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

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

    private sealed class RibbonBuilder
    {
        private readonly List<Vector3> _vertices = [];
        private readonly List<Color> _colours = [];
        private readonly List<int> _indices = [];

        // The strip is a row of quads between two lines parallel to the side: the one on the edge of the drawn terrain
        // and the one at the view distance. Each pair of vertices shares the height and colour of the edge cell.
        public void AddStrip(
            EdgeGround ground, float[] along, float inner, float outer, bool horizontalAlong, float lowering = 0f)
        {
            var first = _vertices.Count;
            // North and east have the outer line on the side that makes the order clockwise from above.
            var facesUp = horizontalAlong ? outer < inner : outer > inner;
            foreach (var position in along)
            {
                var sampleAt = horizontalAlong ? (position, inner) : (inner, position);
                var (edgeHeight, colour) = ground.At(sampleAt.Item1, sampleAt.Item2);
                var height = edgeHeight - lowering;
                AddVertex(horizontalAlong, position, inner, height, colour);
                AddVertex(horizontalAlong, position, outer, height, colour);
            }

            for (var step = 0; step < along.Length - 1; step++)
            {
                var a = first + (step * 2);
                // Seen from above, the faces must run clockwise; the south and west strips grow the other way.
                _indices.AddRange(facesUp ? [a, a + 1, a + 2, a + 1, a + 3, a + 2] : [a, a + 2, a + 1, a + 1, a + 2, a + 3]);
            }
        }

        public ArrayMesh ToMesh()
        {
            var normals = new Vector3[_vertices.Count];
            Array.Fill(normals, Vector3.Up);
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = normals;
            arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();

            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, SkirtMaterial());
            return mesh;
        }

        private void AddVertex(bool horizontalAlong, float along, float across, float height, Color colour)
        {
            _vertices.Add(horizontalAlong ? new Vector3(along, height, across) : new Vector3(across, height, along));
            _colours.Add(colour);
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
    }
}
