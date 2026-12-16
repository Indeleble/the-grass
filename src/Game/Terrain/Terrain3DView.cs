using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The Terrain3D adapter (ADR-0017 D1-D4): one height point per cell centre, written straight into the image of each
/// region and sent to the card once per commit. The extension is reached by name, so no engine type leaks out.
/// </summary>
public sealed partial class Terrain3DView : Node3D, ITerrainView
{
    private const string NodeClass = "Terrain3D";
    private const string TextureClass = "Terrain3DTextureAsset";
    // The side of a published chunk: 256 values (ChunkDeltaSet.ValuesPerChunk), checked against the layout in Build.
    private const int ChunkSideCells = 16;

    // Terrain3D's enum values: no collision, the height map and every map type (ADR-0017 D1, D3, D4).
    private const int CollisionDisabled = 0;
    private const int HeightMapType = 0;
    private const int AllMapTypes = 3;

    // A universal unit conversion: the relief is in 0.1 mm (ADR-0008 D2).
    private const float ElevationUnitsPerMetre = 10_000f;

    // A technical size: the smallest texture the engine accepts for a smooth ground.
    private const int PlainTextureSide = 16;

    // Placeholder ground until the substrate colours of data/game/terrain_view are wired (a later story).
    private static readonly Color PlainGround = new(0.55f, 0.52f, 0.45f);

    private readonly Dictionary<Vector2I, RegionImage> _regions = [];
    private readonly HashSet<Vector2I> _pending = [];
    private readonly float[] _scratchHeights = new float[ChunkSideCells * ChunkSideCells];
    private readonly byte[] _scratchBytes = new byte[ChunkSideCells * ChunkSideCells * sizeof(float)];
    private readonly Image _scratch = Image.CreateEmpty(ChunkSideCells, ChunkSideCells, false, Image.Format.Rf);

    private GodotObject? _terrain;
    private GodotObject? _data;
    private int _chunksX;
    private int _regionSizeCells;

    /// <summary>Wraps what the loop of one region needs: the engine object and its height image.</summary>
    private readonly record struct RegionImage(GodotObject Region, Image Heights);

    public void Build(TerrainBuildSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ValidateSource(source);
        if (!IsInsideTree())
        {
            throw new InvalidOperationException("The terrain view must be in the scene tree before it builds.");
        }

        (_chunksX, _regionSizeCells) = (source.Layout.WidthCells / source.Layout.ChunkSideCells, source.RegionSizeCells);
        CreateTerrain(source.Layout);
        CreateRegions(source.Layout);
        for (var chunk = 0; chunk < source.Relief.ChunkCount; chunk++)
        {
            WriteChunk(chunk, source.Relief.Chunk(chunk));
        }

        Commit(AllMapTypes);
    }

    public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
    {
        if (_data is null)
        {
            throw new InvalidOperationException("The terrain view has not been built.");
        }

        if (heights.Length != _scratchHeights.Length)
        {
            throw new ArgumentException($"A chunk has {_scratchHeights.Length} heights, not {heights.Length}.", nameof(heights));
        }

        WriteChunk(chunkIndex, heights);
    }

    public void CommitUploads() => Commit(HeightMapType);

    private void Commit(int mapType)
    {
        if (_pending.Count == 0 || _data is null)
        {
            return;
        }

        _data.Call("update_maps", mapType, false, false);
        // The engine sends every region flagged as edited and never lowers the flag: left up, each commit would send
        // again every region touched since the build.
        foreach (var location in _pending)
        {
            _regions[location].Region.Set("edited", false);
        }

        _pending.Clear();
    }

    private static void ValidateSource(TerrainBuildSource source)
    {
        var layout = source.Layout;
        var size = source.RegionSizeCells;
        if (layout.ChunkSideCells != ChunkSideCells)
        {
            throw new ArgumentException($"The publication's chunks are {ChunkSideCells} cells wide, not {layout.ChunkSideCells}.", nameof(source));
        }

        if (size <= 0 || size % ChunkSideCells != 0 || layout.WidthCells % size != 0 || layout.HeightCells % size != 0)
        {
            throw new ArgumentException(
                $"Regions of {size} cells are not whole chunks that tile a map of {layout.WidthCells} × {layout.HeightCells}.", nameof(source));
        }
    }

    private void CreateTerrain(TerrainHeightLayout layout)
    {
        _terrain?.Free();
        _regions.Clear();
        _pending.Clear();

        var terrain = ClassDB.Instantiate(NodeClass).As<Node>();
        // The assets live in memory, never in a file: the engine warns on exit unless it is told so.
        terrain.Set("free_editor_textures", false);
        AddChild(terrain);
        // The size must be set once the node is in the tree (ADR-0017 D1).
        terrain.Set("region_size", _regionSizeCells);
        terrain.Set("vertex_spacing", layout.CellSideMetres);
        terrain.Set("collision_mode", CollisionDisabled);
        ApplyPlainMaterial(terrain);

        // A height point sits at the centre of its cell, so the ground moves half a cell (ADR-0017 D2).
        var half = layout.CellSideMetres / 2f;
        terrain.Set("position", new Vector3(half, 0f, half));

        _terrain = terrain;
        _data = terrain.Get("data").As<GodotObject>();
    }

    private static void ApplyPlainMaterial(GodotObject terrain)
    {
        terrain.Get("material").As<GodotObject>().Set("show_checkered", false);

        var plain = Image.CreateEmpty(PlainTextureSide, PlainTextureSide, true, Image.Format.Rgba8);
        plain.Fill(PlainGround);
        plain.GenerateMipmaps();

        var texture = ClassDB.Instantiate(TextureClass).As<Resource>();
        texture.Set("albedo_texture", ImageTexture.CreateFromImage(plain));
        terrain.Get("assets").As<GodotObject>().Set("texture_list", new Godot.Collections.Array<Resource> { texture });
    }

    private void CreateRegions(TerrainHeightLayout layout)
    {
        var regionsX = layout.WidthCells / _regionSizeCells;
        var regionsZ = layout.HeightCells / _regionSizeCells;
        for (var z = 0; z < regionsZ; z++)
        {
            for (var x = 0; x < regionsX; x++)
            {
                var location = new Vector2I(x, z);
                var region = _data!.Call("add_region_blank", location, false).As<GodotObject>();
                _regions[location] = new RegionImage(region, region.Get("height_map").As<Image>());
            }
        }
    }

    private void WriteChunk(int chunkIndex, ReadOnlySpan<int> heights)
    {
        for (var cell = 0; cell < heights.Length; cell++)
        {
            _scratchHeights[cell] = heights[cell] / ElevationUnitsPerMetre;
        }

        MemoryMarshal.AsBytes(_scratchHeights.AsSpan()).CopyTo(_scratchBytes);
        _scratch.SetData(ChunkSideCells, ChunkSideCells, false, Image.Format.Rf, _scratchBytes);

        var firstCell = new Vector2I(chunkIndex % _chunksX, chunkIndex / _chunksX) * ChunkSideCells;
        var location = firstCell / _regionSizeCells;
        var target = _regions[location];
        target.Heights.BlitRect(_scratch, new Rect2I(0, 0, ChunkSideCells, ChunkSideCells), firstCell % _regionSizeCells);
        target.Region.Set("edited", true);
        _pending.Add(location);
    }
}
