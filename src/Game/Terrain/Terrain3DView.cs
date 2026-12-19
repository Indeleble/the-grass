using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The Terrain3D adapter (ADR-0017 D1-D4): one height point and one colour per cell centre, written straight into the
/// images of each region and sent to the card once per commit. The ground texture is white, so the colour map is what
/// shows: a build without colours leaves the engine's blank white map. The extension is reached by name, so no engine
/// type leaks out.
/// </summary>
public sealed partial class Terrain3DView : Node3D, ITerrainView, ITerrainColourTarget
{
    private const string NodeClass = "Terrain3D";
    private const string TextureClass = "Terrain3DTextureAsset";
    private const string SurfaceShaderPath = "res://Terrain/terrain_surface.gdshader";
    // The side of a published chunk: 256 values (ChunkDeltaSet.ValuesPerChunk), checked against the layout in Build.
    private const int ChunkSideCells = 16;

    // Terrain3D's enum values: no collision, the height map and every map type (ADR-0017 D1, D3, D4).
    private const int CollisionDisabled = 0;
    private const int HeightMapType = 0;
    private const int ColourMapType = 2;
    private const int AllMapTypes = 3;

    // The alpha the engine gives a blank colour map: its roughness, 0.5 (a technical value of the extension).
    private const byte BlankRoughness = 128;
    private const int BytesPerColour = 4;

    // A universal unit conversion: the relief is in 0.1 mm (ADR-0008 D2).
    private const float ElevationUnitsPerMetre = 10_000f;

    // A technical size: the smallest texture the engine accepts for a smooth ground. Terrain3D needs one in its list,
    // but the shader multiplies the colour map by it: white is the neutral factor, so the ground shows the colours of
    // data/ untouched (story 028b-2, review r295 finding 1).
    private const int PlainTextureSide = 16;

    // Kept for the life of the game: a name or an argument list built per call allocates (96 B a name, 144 B the
    // list), which was 3.5 KB of garbage per frame of uploads (measured in render 030; now 0 B).
    private static readonly StringName EditedProperty = "edited";
    private static readonly StringName ColourMapProperty = "color_map";
    private static readonly StringName UpdateMapsMethod = "update_maps";
    // A commit sends the colour map at its full size only; its smaller levels are rebuilt apart, a few regions per frame
    // (story 037-2), or the shader, which reads them from far away (region_mip >= 4), would draw the blank white of the
    // engine (story 028b-2, seen at 288 × 162).
    private static readonly Variant[] UpdateColourMap = [ColourMapType, false, false];
    private static readonly Variant[] UpdateColourMipmaps = [ColourMapType, false, true];
    private static readonly Variant[] UpdateHeightMap = [HeightMapType, false, false];
    private static readonly Variant[] UpdateAllMaps = [AllMapTypes, false, true];

    private readonly Dictionary<Vector2I, RegionImage> _regions = [];
    private readonly HashSet<Vector2I> _pending = [];
    // Regions whose colour was written without mipmaps, each with the order in which it first waited.
    private readonly Dictionary<Vector2I, long> _staleSince = [];
    private Vector2I[] _refreshBatch = [];
    private long _staleCounter;
    private readonly int[] _scratchBlock = new int[ChunkSideCells * ChunkSideCells];
    private readonly float[] _scratchHeights = new float[ChunkSideCells * ChunkSideCells];
    private readonly byte[] _scratchBytes = new byte[ChunkSideCells * ChunkSideCells * sizeof(float)];
    private readonly Image _scratch = Image.CreateEmpty(ChunkSideCells, ChunkSideCells, false, Image.Format.Rf);

    private readonly PaintColour[] _scratchPaint = new PaintColour[ChunkSideCells * ChunkSideCells];
    private readonly byte[] _scratchColourBytes = new byte[ChunkSideCells * ChunkSideCells * BytesPerColour];
    private readonly Image _scratchColours = Image.CreateEmpty(ChunkSideCells, ChunkSideCells, false, Image.Format.Rgba8);

    private bool _coloursWritten;
    private GodotObject? _terrain;
    private GodotObject? _data;
    private TerrainRenderGrid? _grid;

    /// <summary>Wraps what the loop of one region needs: the engine object and its height image.</summary>
    private readonly record struct RegionImage(GodotObject Region, Image Heights, Image Colours);

    public void Build(TerrainBuildSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ValidateSource(source);
        if (!IsInsideTree())
        {
            throw new InvalidOperationException("The terrain view must be in the scene tree before it builds.");
        }

        _grid = new TerrainRenderGrid(source.Layout, source.RegionSizeCells);
        CreateTerrain(source.Layout, source.RegionSizeCells);
        CreateRegions(_grid);
        for (var chunk = 0; chunk < source.Relief.ChunkCount; chunk++)
        {
            WriteChunk(chunk, source.Relief.Chunk(chunk));
        }

        if (source.Colours is { } colours)
        {
            WriteWholeColours(colours);
        }

        // The build rebuilds every level of every map, so no mipmap waits after it.
        Commit(UpdateAllMaps);
        _staleSince.Clear();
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

    public void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours)
    {
        if (_data is null)
        {
            throw new InvalidOperationException("The terrain view has not been built.");
        }

        if (colours.Length != _scratchPaint.Length)
        {
            throw new ArgumentException($"A chunk has {_scratchPaint.Length} colours, not {colours.Length}.", nameof(colours));
        }

        WriteChunkColours(chunkIndex, colours);
    }

    public bool HasStaleColourMipmaps => _staleSince.Count > 0;

    public void RefreshColourMipmaps(int regionsMax)
    {
        if (_data is null)
        {
            throw new InvalidOperationException("The terrain view has not been built.");
        }

        var count = PickOldestStale(regionsMax);
        if (count == 0)
        {
            return;
        }

        for (var n = 0; n < count; n++)
        {
            _regions[_refreshBatch[n]].Region.Set(EditedProperty, true);
        }

        _data.Call(UpdateMapsMethod, UpdateColourMipmaps);
        for (var n = 0; n < count; n++)
        {
            var location = _refreshBatch[n];
            _regions[location].Region.Set(EditedProperty, false);
            _staleSince.Remove(location);
        }
    }

    // The regions that have waited longest, the lower index first among equals; no allocation: the batch is a fixed array.
    private int PickOldestStale(int regionsMax)
    {
        var count = 0;
        while (count < regionsMax && count < _staleSince.Count)
        {
            var found = false;
            var oldest = default(Vector2I);
            var oldestSince = 0L;
            foreach (var (location, since) in _staleSince)
            {
                if (IsInBatch(location, count) || (found && !IsOlder(location, since, oldest, oldestSince)))
                {
                    continue;
                }

                (found, oldest, oldestSince) = (true, location, since);
            }

            _refreshBatch[count++] = oldest;
        }

        return count;
    }

    private bool IsInBatch(Vector2I location, int count)
    {
        for (var n = 0; n < count; n++)
        {
            if (_refreshBatch[n] == location)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsOlder(Vector2I location, long since, Vector2I other, long otherSince) =>
        since != otherSince ? since < otherSince : RegionIndex(location) < RegionIndex(other);

    private int RegionIndex(Vector2I location) => (location.Y * _grid!.RegionsX) + location.X;

    // The colour map goes to the card only in the frames that wrote colour.
    public void CommitUploads() => Commit(UpdateHeightMap, _coloursWritten ? UpdateColourMap : null);

    private void Commit(Variant[] updateArguments, Variant[]? alsoUpdate = null)
    {
        if (_pending.Count == 0 || _data is null)
        {
            return;
        }

        _data.Call(UpdateMapsMethod, updateArguments);
        if (alsoUpdate is not null)
        {
            _data.Call(UpdateMapsMethod, alsoUpdate);
        }

        // The engine sends every region flagged as edited and never lowers the flag: left up, each commit would send
        // again every region touched since the build.
        foreach (var location in _pending)
        {
            _regions[location].Region.Set(EditedProperty, false);
        }

        _pending.Clear();
        _coloursWritten = false;
    }

    private static void ValidateSource(TerrainBuildSource source)
    {
        if (source.Layout.ChunkSideCells != ChunkSideCells)
        {
            throw new ArgumentException($"The publication's chunks are {ChunkSideCells} cells wide, not {source.Layout.ChunkSideCells}.", nameof(source));
        }
    }

    private void CreateTerrain(TerrainHeightLayout layout, int regionSizeCells)
    {
        _terrain?.Free();
        _regions.Clear();
        _pending.Clear();
        _staleSince.Clear();
        _coloursWritten = false;

        var terrain = ClassDB.Instantiate(NodeClass).As<Node>();
        // The assets live in memory, never in a file: the engine warns on exit unless it is told so.
        terrain.Set("free_editor_textures", false);
        AddChild(terrain);
        // The size must be set once the node is in the tree (ADR-0017 D1).
        terrain.Set("region_size", regionSizeCells);
        terrain.Set("vertex_spacing", layout.CellSideMetres);
        terrain.Set("collision_mode", CollisionDisabled);
        ApplyPlainMaterial(terrain);
        ApplySurfaceShader(terrain, _grid!.DrawOffsetMetres);

        _terrain = terrain;
        _data = terrain.Get("data").As<GodotObject>();
    }

    private static void ApplySurfaceShader(GodotObject terrain, float drawOffsetMetres)
    {
        // Without it the ground would be drawn half a cell off, silently.
        var shader = GD.Load<Shader>(SurfaceShaderPath)
            ?? throw new InvalidOperationException($"The terrain shader {SurfaceShaderPath} could not be loaded.");
        // The engine builds the bounds of its meshes without the offset.
        terrain.Set("cull_margin", drawOffsetMetres);
        var material = terrain.Get("material").As<GodotObject>();
        material.Set("shader_override", shader);
        material.Set("shader_override_enabled", true);
        material.Call("update");
        material.Call("set_shader_param", "draw_offset_m", drawOffsetMetres);
    }

    private static void ApplyPlainMaterial(GodotObject terrain)
    {
        terrain.Get("material").As<GodotObject>().Set("show_checkered", false);

        var plain = Image.CreateEmpty(PlainTextureSide, PlainTextureSide, true, Image.Format.Rgba8);
        plain.Fill(Colors.White);
        plain.GenerateMipmaps();

        var texture = ClassDB.Instantiate(TextureClass).As<Resource>();
        texture.Set("albedo_texture", ImageTexture.CreateFromImage(plain));
        terrain.Get("assets").As<GodotObject>().Set("texture_list", new Godot.Collections.Array<Resource> { texture });
    }

    private void CreateRegions(TerrainRenderGrid grid)
    {
        // Sized once, so the frames of mipmaps never allocate.
        _refreshBatch = new Vector2I[grid.RegionsX * grid.RegionsZ];
        _staleSince.EnsureCapacity(_refreshBatch.Length);
        for (var z = 0; z < grid.RegionsZ; z++)
        {
            for (var x = 0; x < grid.RegionsX; x++)
            {
                var location = new Vector2I(x, z);
                var region = _data!.Call("add_region_blank", location, false).As<GodotObject>();
                _regions[location] = new RegionImage(region, region.Get("height_map").As<Image>(), region.Get(ColourMapProperty).As<Image>());
            }
        }
    }

    private void WriteChunk(int chunkIndex, ReadOnlySpan<int> heights)
    {
        var grid = _grid!;
        for (var ordinal = 0; ordinal < grid.BlockCountOf(chunkIndex); ordinal++)
        {
            var block = grid.BlockOf(chunkIndex, ordinal);
            grid.FillBlock(chunkIndex, in block, heights, _scratchBlock);
            WriteBlock(in block);
        }
    }

    private void WriteBlock(in RenderBlock block)
    {
        for (var cell = 0; cell < _scratchBlock.Length; cell++)
        {
            _scratchHeights[cell] = _scratchBlock[cell] / ElevationUnitsPerMetre;
        }

        MemoryMarshal.AsBytes(_scratchHeights.AsSpan()).CopyTo(_scratchBytes);
        _scratch.SetData(ChunkSideCells, ChunkSideCells, false, Image.Format.Rf, _scratchBytes);

        var location = new Vector2I(block.RegionX, block.RegionZ);
        var target = _regions[location];
        target.Heights.BlitRect(_scratch, new Rect2I(0, 0, ChunkSideCells, ChunkSideCells), new Vector2I(block.CellX, block.CellZ));
        target.Region.Set(EditedProperty, true);
        _pending.Add(location);
    }

    private void WriteWholeColours(TerrainColourFeed feed)
    {
        var colours = new PaintColour[_scratchPaint.Length];
        for (var chunk = 0; chunk < feed.Substrate.ChunkCount; chunk++)
        {
            var substrates = feed.Substrate.Chunk(chunk);
            for (var cell = 0; cell < colours.Length; cell++)
            {
                colours[cell] = feed.Palette.ColourOf(substrates[cell]);
            }

            WriteChunkColours(chunk, colours);
        }
    }

    private void WriteChunkColours(int chunkIndex, ReadOnlySpan<PaintColour> colours)
    {
        var grid = _grid!;
        for (var ordinal = 0; ordinal < grid.BlockCountOf(chunkIndex); ordinal++)
        {
            var block = grid.BlockOf(chunkIndex, ordinal);
            grid.FillColourBlock(chunkIndex, in block, colours, _scratchPaint);
            WriteColourBlock(in block);
        }
    }

    private void WriteColourBlock(in RenderBlock block)
    {
        for (var cell = 0; cell < _scratchPaint.Length; cell++)
        {
            var colour = _scratchPaint[cell];
            var offset = cell * BytesPerColour;
            _scratchColourBytes[offset] = colour.Red;
            _scratchColourBytes[offset + 1] = colour.Green;
            _scratchColourBytes[offset + 2] = colour.Blue;
            _scratchColourBytes[offset + 3] = BlankRoughness;
        }

        _scratchColours.SetData(ChunkSideCells, ChunkSideCells, false, Image.Format.Rgba8, _scratchColourBytes);

        var location = new Vector2I(block.RegionX, block.RegionZ);
        var target = _regions[location];
        target.Colours.BlitRect(_scratchColours, new Rect2I(0, 0, ChunkSideCells, ChunkSideCells), new Vector2I(block.CellX, block.CellZ));
        target.Region.Set(EditedProperty, true);
        _pending.Add(location);
        _coloursWritten = true;
        if (_staleSince.TryAdd(location, _staleCounter))
        {
            _staleCounter++;
        }
    }
}
