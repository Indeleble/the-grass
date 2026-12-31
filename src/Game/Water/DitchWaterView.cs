using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Water;

/// <summary>
/// The water of the irrigation ditches (story obras-hidraulicas 017h): the ribbon of each chunk, raised and cut by its
/// shader. It reads the texture and the look of the sheet of water, and hangs from it, so that both show at once.
/// </summary>
public partial class DitchWaterView : Node3D
{
    // Technical value: where the shader of the ribbon lives in the project.
    private const string ShaderPath = "res://Water/ditch_water.gdshader";

    // Technical value: the shader moves the corners from the ground to the water, just beyond the bounds of the mesh.
    private const float CullMarginM = 2f;

    private const int ChannelsPerCustom = 4;

    private readonly Dictionary<int, MeshInstance3D> _chunks = [];
    private ShaderMaterial? _material;
    private TerrainHeightSampler? _ground;
    private int _widthCells;

    /// <summary>Takes the texture and the look of the sheet, already attached.</summary>
    /// <returns>The material of the ribbons, which the ground gives the field of the ditches.</returns>
    public ShaderMaterial Attach(WaterSurfaceView sheet, TerrainHeightLayout layout, TerrainHeightSampler ground)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(ground);
        var shader = GD.Load<Shader>(ShaderPath)
            ?? throw new InvalidOperationException($"The ditch water shader {ShaderPath} could not be loaded.");
        _material = new ShaderMaterial { Shader = shader };
        sheet.Share(_material);
        (_ground, _widthCells) = (ground, layout.WidthCells);
        sheet.AddChild(this);
        return _material;
    }

    /// <summary>Puts the ribbon of a chunk in place of the one it had; null takes it away.</summary>
    public void Draw(int chunkIndex, DitchWaterRibbon? ribbon)
    {
        if (_chunks.Remove(chunkIndex, out var old))
        {
            old.QueueFree();
        }

        if (ribbon is null || ribbon.Vertices.Count == 0)
        {
            return;
        }

        var instance = new MeshInstance3D
        {
            Mesh = MeshOf(ribbon),
            MaterialOverride = _material,
            ExtraCullMargin = CullMarginM,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _chunks.Add(chunkIndex, instance);
        AddChild(instance);
    }

    private ArrayMesh MeshOf(DitchWaterRibbon ribbon)
    {
        var count = ribbon.Vertices.Count;
        var positions = new Vector3[count];
        var cells = new float[count * ChannelsPerCustom];
        var axes = new float[count * ChannelsPerCustom];
        for (var i = 0; i < count; i++)
        {
            var vertex = ribbon.Vertices[i];
            // Each section is a left corner and then a right one: the axis lies between them.
            var opposite = ribbon.Vertices[i ^ 1].Point;
            positions[i] = new Vector3(vertex.Point.X, _ground!.HeightAt(vertex.Point), vertex.Point.Z);
            new[]
            {
                (float)(vertex.CellFrom % _widthCells), vertex.CellFrom / _widthCells,
                vertex.CellTo % _widthCells, vertex.CellTo / _widthCells,
            }.CopyTo(cells, i * ChannelsPerCustom);
            new[]
            {
                (vertex.Point.X + opposite.X) / 2, (vertex.Point.Z + opposite.Z) / 2,
                vertex.Weight, vertex.Draws ? 1f : 0f,
            }.CopyTo(axes, i * ChannelsPerCustom);
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = positions;
        arrays[(int)Mesh.ArrayType.Custom0] = cells;
        arrays[(int)Mesh.ArrayType.Custom1] = axes;
        arrays[(int)Mesh.ArrayType.Index] = ribbon.Indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: CustomFormats());
        return mesh;
    }

    private static Mesh.ArrayFormat CustomFormats()
    {
        const long FourFloats = (long)Mesh.ArrayCustomFormat.RgbaFloat;
        return (Mesh.ArrayFormat)((FourFloats << (int)Mesh.ArrayFormat.FormatCustom0Shift)
            | (FourFloats << (int)Mesh.ArrayFormat.FormatCustom1Shift));
    }
}
