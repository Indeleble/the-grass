using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;
using TheGrass.Game.Valley;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The Terrain3D adapter (ADR-0017 D1-D4): one height point and one colour per cell centre, written straight into the
/// images of each region and sent to the card once per commit. The ground texture is white, so the colour map is what
/// shows: a build without colours leaves the engine's blank white map. The extension is reached by name, so no engine
/// type leaks out.
/// </summary>
public sealed partial class Terrain3DView : Node3D, ITerrainView, ITerrainColourTarget, IGreeneryTarget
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
    // Terrain3DMaterial.WorldBackground.NONE.
    private const int NoWorldBackground = 0;

    // A technical size: the smallest texture the engine accepts for a smooth ground. Terrain3D needs one in its list,
    // but the shader multiplies the colour map by it: white is the neutral factor, so the ground shows the colours of
    // data/ untouched (story 028b-2, review r295 finding 1).
    // With any other texture, PLAIN_GROUND must go from the shader, which skips the materials (story render 046).
    private const int PlainTextureSide = 16;

    // The names of the uniforms of dug_field.gdshaderinc start so.
    private const string DugUniformPrefix = "dug_";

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
    // Regions whose colour was written without mipmaps; the line decides which goes first (story 037-3).
    private StaleRegionQueue _stale = new(0);
    private int[] _refreshBatch = [];
    private readonly int[] _scratchBlock = new int[ChunkSideCells * ChunkSideCells];
    private readonly PaintColour[] _scratchPaint = new PaintColour[ChunkSideCells * ChunkSideCells];
    private readonly TerrainBlockImages _blockImages = new(ChunkSideCells);

    private bool _coloursWritten;
    private Node? _terrain;
    private GodotObject? _data;
    private TerrainRenderGrid? _grid;
    // Only with a build that brings roads (story 023b-1); the shader reads its textures (story 023b-2).
    private RoadTileTextures? _roads;
    // Only with a build that brings what has been dug (suavizado 006).
    private DugTileTextures? _dug;
    // Only with a build that brings greenery (story 032).
    private GreeneryTextures? _greenery;
    private TerrainGreeneryLook? _greeneryLook;

    /// <summary>Wraps what the writes to one region need: the engine object and its height and colour maps.</summary>
    private readonly record struct RegionImage(GodotObject Region, Image Heights, Image Colours);

    /// <summary>How the next builds paint the grass; without it the greenery textures are kept but not drawn.</summary>
    public void SetGreeneryLook(TerrainGreeneryLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        _greeneryLook = look;
    }

    public IDugFieldTarget Ditches => throw new NotImplementedException();

    public void Build(TerrainBuildSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ValidateSource(source);
        if (!IsInsideTree())
        {
            throw new InvalidOperationException("The terrain view must be in the scene tree before it builds.");
        }

        // Made first: a source the textures refuse leaves the old ground as it was.
        var roads = source.Roads is { } roadSource ? new RoadTileTextures(source.Layout, roadSource) : null;
        var greenery = GreeneryFor(source, roads);
        var dug = DugFor(source, roads, greenery);
        _grid = new TerrainRenderGrid(source.Layout, source.RegionSizeCells);
        CreateTerrain(source.Layout, source.RegionSizeCells);
        BindParts(source, roads, greenery, dug);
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
        _stale.Clear();
        _roads?.Dispose();
        _roads = roads;
        _greenery?.Dispose();
        _greenery = greenery;
        _dug?.Dispose();
        _dug = dug;
    }

    // As with the grass: what was already made is freed if this cannot be.
    private static DugTileTextures? DugFor(TerrainBuildSource source, RoadTileTextures? roads, GreeneryTextures? greenery)
    {
        try
        {
            return source.Dug is { } dug ? new DugTileTextures(source.Layout, dug) : null;
        }
        catch
        {
            roads?.Dispose();
            greenery?.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Gives the sheet of water the field of what has been dug that the ground carves, so that both are cut against the
    /// same shape (suavizado 007b): every uniform of the sheet that the field names, with the value of the ground.
    /// </summary>
    public void ShareDug(ShaderMaterial sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        _ = DugBuilt();
        var ground = _terrain!.Get("material").As<GodotObject>();
        foreach (var uniform in sheet.Shader.GetShaderUniformList())
        {
            var name = uniform.AsGodotDictionary()["name"].AsString();
            if (name.StartsWith(DugUniformPrefix, StringComparison.Ordinal))
            {
                var value = ground.Call("get_shader_param", name);
                if (value.VariantType == Variant.Type.Nil)
                {
                    // A uniform of the field the ground does not set would leave the water uncut without a word.
                    throw new InvalidOperationException($"The ground does not set the uniform '{name}' of the dug field.");
                }

                sheet.SetShaderParameter(name, value);
            }
        }
    }

#if TOOLS
    /// <summary>The material of the ground, for the GPU meter of the trial scene, which leaves parts of it out.</summary>
    internal GodotObject SurfaceMaterial => _terrain!.Get("material").As<GodotObject>();
#endif

    public bool WriteDugTile(int chunkIndex, DugFieldTile tile) => DugBuilt().WriteTile(chunkIndex, tile);

    public bool RemoveDugTile(int chunkIndex) => DugBuilt().RemoveTile(chunkIndex);

    public void CommitDugTiles() => DugBuilt().CommitTiles();

    private DugTileTextures DugBuilt() => _dug ?? throw FieldTileSlots.NotBuiltError(viewBuilt: _data is not null, nameof(TerrainBuildSource.Dug));

    // Gives the material of the new ground the textures of what the build brings.
    private void BindParts(TerrainBuildSource source, RoadTileTextures? roads, GreeneryTextures? greenery, DugTileTextures? dug)
    {
        var material = _terrain!.Get("material").As<GodotObject>();
        if (roads is not null)
        {
            TerrainRoadBinding.Bind(material, roads, source.Roads!);
        }

        if (greenery is not null && _greeneryLook is not null)
        {
            var regions = new Vector2I(_grid!.RegionsX, _grid.RegionsZ);
            TerrainGreeneryBinding.Bind(material, greenery, regions, _greeneryLook);
        }

        dug?.Bind(material);
    }

    // The road textures are already made: if the grass cannot be, nothing else would free them.
    private static GreeneryTextures? GreeneryFor(TerrainBuildSource source, RoadTileTextures? roads)
    {
        try
        {
            return source.Greenery is { } grass ? new GreeneryTextures(source.Layout, source.RegionSizeCells, grass) : null;
        }
        catch
        {
            roads?.Dispose();
            throw;
        }
    }

    public void WriteTile(int chunkIndex, RoadFieldTile tile) => RoadsBuilt().WriteTile(chunkIndex, tile);

    public void RemoveTile(int chunkIndex) => RoadsBuilt().RemoveTile(chunkIndex);

    public void CommitTiles() => RoadsBuilt().CommitTiles();

    private RoadTileTextures RoadsBuilt() => _roads ?? throw FieldTileSlots.NotBuiltError(viewBuilt: _data is not null, nameof(TerrainBuildSource.Roads));

    public void UploadGreenery(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry) =>
        GreeneryBuilt().Write(chunkIndex, green, dry);

    public void CommitGreenery() => GreeneryBuilt().Commit();

    private GreeneryTextures GreeneryBuilt() =>
        _greenery ?? throw GreeneryTextureSlots.NotBuiltError(viewBuilt: _data is not null);

    public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
    {
        EnsureBuilt();
        if (heights.Length != _scratchBlock.Length)
        {
            throw new ArgumentException($"A chunk has {_scratchBlock.Length} heights, not {heights.Length}.", nameof(heights));
        }

        WriteChunk(chunkIndex, heights);
    }

    public void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours)
    {
        EnsureBuilt();
        if (colours.Length != _scratchPaint.Length)
        {
            throw new ArgumentException($"A chunk has {_scratchPaint.Length} colours, not {colours.Length}.", nameof(colours));
        }

        WriteChunkColours(chunkIndex, colours);
    }

    public bool HasStaleColourMipmaps => _stale.Count > 0;

    public void RefreshColourMipmaps(int regionsMax)
    {
        EnsureBuilt();
        // Lowering "edited" below would drop the heights and colours written but not yet committed (review r341, finding 2).
        if (_pending.Count > 0)
        {
            throw new InvalidOperationException("Chunks were written and not committed: call CommitUploads before RefreshColourMipmaps.");
        }

        var count = _stale.PickOldest(regionsMax, _refreshBatch);
        if (count == 0)
        {
            return;
        }

        for (var n = 0; n < count; n++)
        {
            _regions[LocationOf(_refreshBatch[n])].Region.Set(EditedProperty, true);
        }

        _data.Call(UpdateMapsMethod, UpdateColourMipmaps);
        for (var n = 0; n < count; n++)
        {
            _regions[LocationOf(_refreshBatch[n])].Region.Set(EditedProperty, false);
            _stale.MarkRefreshed(_refreshBatch[n]);
        }
    }

    [MemberNotNull(nameof(_data))]
    private void EnsureBuilt()
    {
        if (_data is null)
        {
            throw new InvalidOperationException("The terrain view has not been built.");
        }
    }

    private int RegionIndex(Vector2I location) => (location.Y * _grid!.RegionsX) + location.X;

    private Vector2I LocationOf(int regionIndex) => new(regionIndex % _grid!.RegionsX, regionIndex / _grid.RegionsX);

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
        ReleaseTerrain();
        _regions.Clear();
        _pending.Clear();
        _coloursWritten = false;
        // A failed rebuild must not leave the old regions' indices waiting for a refresh.
        _stale.Clear();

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

    // Out of the tree now, freed at the end of the frame: an immediate Free could pull the node from under a frame that
    // is still drawing or processing it (review r363, minor 6).
    private void ReleaseTerrain()
    {
        if (_terrain is null)
        {
            return;
        }

        RemoveChild(_terrain);
        _terrain.QueueFree();
        _terrain = null;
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
        // The shader override does not take the property "world_background" for sure: the uniform is set by name too.
        material.Call("set_shader_param", "_background_mode", NoWorldBackground);
    }

    private static void ApplyPlainMaterial(GodotObject terrain)
    {
        var material = terrain.Get("material").As<GodotObject>();
        material.Set("show_checkered", false);
        // No flat floor at height 0 outside the regions: the skirt of the map replaces it (story 020a).
        material.Set("world_background", NoWorldBackground);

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
        _stale = new StaleRegionQueue(grid.RegionsX * grid.RegionsZ);
        _refreshBatch = new int[grid.RegionsX * grid.RegionsZ];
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
            var location = RegionOf(in block);
            BlitBlock(_regions[location].Heights, _blockImages.HeightsOf(_scratchBlock), in block, location);
        }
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
            var location = RegionOf(in block);
            BlitBlock(_regions[location].Colours, _blockImages.ColoursOf(_scratchPaint), in block, location);
            _coloursWritten = true;
            _stale.MarkWritten(RegionIndex(location));
        }
    }

    private static Vector2I RegionOf(in RenderBlock block) => new(block.RegionX, block.RegionZ);

    // Either map of a region: the block goes to its place and the region waits for the next commit.
    private void BlitBlock(Image regionMap, Image blockImage, in RenderBlock block, Vector2I location)
    {
        regionMap.BlitRect(blockImage, _blockImages.Whole, new Vector2I(block.CellX, block.CellZ));
        _regions[location].Region.Set(EditedProperty, true);
        _pending.Add(location);
    }
}
