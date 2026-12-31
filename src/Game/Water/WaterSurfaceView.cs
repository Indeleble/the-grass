using System;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.View;
using TheGrass.WaterGpu;

namespace TheGrass.Game.Water;

/// <summary>
/// The surface of the water over the valley (story 026): blocks of one shared plane that the shader raises to the level
/// of the solver's texture. It takes the texture as the host gives it each frame and decides nothing about the water.
/// </summary>
public partial class WaterSurfaceView : Node3D
{
    // Technical value: where the shader of the surface lives in the project.
    private const string ShaderPath = "res://Water/water_surface.gdshader";

    // Technical values: a vertex every 2 cells, the density measured in S-4 (1 M vertices for the real map), and blocks
    // of 256 cells, so that the camera culls the sheet in pieces. Not design: neither changes what the water is.
    private const int VertexStrideCells = 2;
    private const int BlockSideCells = 256;

    // Technical value: the lowest priority, so that the water never covers a mark (ADR-0019).
    private const int UnderTheMarks = (int)Material.RenderPriorityMin;

    // The uniforms of water_look.gdshaderinc, which the ribbon of the ditches takes from the sheet.
    private static readonly string[] LookUniforms =
    [
        "surface", "map_cells", "cell_side_m", "drawn_min_depth_m", "edge_fade_depth_m", "shallow_colour",
        "deep_colour", "deep_colour_depth_m", "shallow_opacity", "deep_opacity",
    ];

    private readonly Texture2Drd _texture = new();
    private ShaderMaterial? _material;
    private Rid _bound;

    /// <summary>Builds the blocks over the map once the ground is there, whose range of heights bounds each block.
    /// </summary>
    /// <returns>The material of the sheet, for what else it reads of the ground.</returns>
    public ShaderMaterial Attach(TerrainHeightLayout layout, TerrainHeightSampler ground, WaterViewParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(parameters);
        _material = MaterialOf(layout, parameters, _texture);
        var (lowest, highest) = HeightRangeOf(layout, ground);
        BuildBlocks(layout, _material, lowest, highest);
        Visible = false;
        return _material;
    }

    /// <summary>
    /// Gives another material the texture and the look of the sheet (story obras-hidraulicas 017h), once attached. The
    /// texture is the same object, so what <see cref="Show"/> binds reaches both.
    /// </summary>
    public void Share(ShaderMaterial other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var own = _material ?? throw new InvalidOperationException("The sheet of water is not attached yet.");
        foreach (var uniform in LookUniforms)
        {
            other.SetShaderParameter(uniform, own.GetShaderParameter(uniform));
        }

        other.RenderPriority = own.RenderPriority;
    }

    /// <summary>
    /// Draws the texture the host gives this frame. Another texture (another game, a load) is bound again, and without
    /// one (water on the processor, D80) the valley is drawn dry.
    /// </summary>
    public void Show(WaterSurfaceTexture? surface)
    {
        if (_material is null)
        {
            return;
        }

        var texture = surface?.Texture ?? default;
        if (texture == _bound)
        {
            return;
        }

        _bound = texture;
        _texture.TextureRdRid = texture;
        if (surface is { } bound)
        {
            _material.SetShaderParameter("map_cells", new Vector2I(bound.WidthCells, bound.HeightCells));
        }

        Visible = texture.IsValid;
    }

    // The texture is the solver's: it is let go before the solver frees it (render 024).
    public override void _ExitTree()
    {
        _texture.TextureRdRid = default;
        _bound = default;
    }

    private static ShaderMaterial MaterialOf(
        TerrainHeightLayout layout, WaterViewParameters parameters, Texture2Drd texture)
    {
        var shader = GD.Load<Shader>(ShaderPath)
            ?? throw new InvalidOperationException($"The water shader {ShaderPath} could not be loaded.");
        var material = new ShaderMaterial { Shader = shader, RenderPriority = UnderTheMarks };
        material.SetShaderParameter("surface", texture);
        material.SetShaderParameter("map_cells", new Vector2I(layout.WidthCells, layout.HeightCells));
        material.SetShaderParameter("cell_side_m", layout.CellSideMetres);
        material.SetShaderParameter("shore_reach_cells", VertexStrideCells);
        material.SetShaderParameter("drawn_min_depth_m", (float)parameters.DrawnMinDepthM);
        material.SetShaderParameter("edge_fade_depth_m", (float)parameters.EdgeFadeDepthM);
        material.SetShaderParameter("shallow_colour", ColourOf(parameters.ShallowColour));
        material.SetShaderParameter("deep_colour", ColourOf(parameters.DeepColour));
        material.SetShaderParameter("deep_colour_depth_m", (float)parameters.DeepColourDepthM);
        material.SetShaderParameter("shallow_opacity", (float)parameters.ShallowOpacity);
        material.SetShaderParameter("deep_opacity", (float)parameters.DeepOpacity);

        return material;
    }

    private static Color ColourOf(TerrainColour colour) => Color.Color8(colour.Red, colour.Green, colour.Blue);

    // Over the vertices the sheet has: the water lies on the ground, so its level stays within the ground's range.
    private static (float Lowest, float Highest) HeightRangeOf(TerrainHeightLayout layout, TerrainHeightSampler ground)
    {
        var (lowest, highest) = (float.MaxValue, float.MinValue);
        for (var row = 0; row < layout.HeightCells; row += VertexStrideCells)
        {
            for (var column = 0; column < layout.WidthCells; column += VertexStrideCells)
            {
                var height = ground.HeightAt(CentreOf(column, row, layout.CellSideMetres));
                (lowest, highest) = (Math.Min(lowest, height), Math.Max(highest, height));
            }
        }

        return (lowest, highest);
    }

    private static WorldPoint CentreOf(int column, int row, float cellSideMetres) =>
        new((column + 0.5f) * cellSideMetres, (row + 0.5f) * cellSideMetres);

    // The first vertex sits one stride before the centre of the first cell, so that the sheet reaches the edge of the
    // map; the shader drops what falls outside it.
    private void BuildBlocks(TerrainHeightLayout layout, ShaderMaterial material, float lowest, float highest)
    {
        var side = layout.CellSideMetres;
        var blockMetres = BlockSideCells * side;
        var mesh = new PlaneMesh
        {
            Size = new Vector2(blockMetres, blockMetres),
            SubdivideWidth = (BlockSideCells / VertexStrideCells) - 1,
            SubdivideDepth = (BlockSideCells / VertexStrideCells) - 1,
            Material = material,
        };
        var bounds = new Aabb(
            new Vector3(-blockMetres / 2, lowest, -blockMetres / 2),
            new Vector3(blockMetres, highest - lowest, blockMetres));
        var origin = (0.5f - VertexStrideCells) * side;
        for (var blockZ = 0; blockZ < BlocksToCover(layout.HeightCells); blockZ++)
        {
            for (var blockX = 0; blockX < BlocksToCover(layout.WidthCells); blockX++)
            {
                var centre = new Vector3(
                    origin + ((blockX + 0.5f) * blockMetres), 0, origin + ((blockZ + 0.5f) * blockMetres));
                AddChild(BlockAt(mesh, bounds, centre));
            }
        }
    }

    private static int BlocksToCover(int cells) => (cells + VertexStrideCells + BlockSideCells - 1) / BlockSideCells;

    private static MeshInstance3D BlockAt(PlaneMesh mesh, Aabb bounds, Vector3 centre) => new()
    {
        Mesh = mesh,
        CustomAabb = bounds,
        Position = centre,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };
}
