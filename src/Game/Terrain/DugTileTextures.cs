using System;
using System.Buffers.Binary;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The tiles of what has been dug on the graphics card (suavizado 006; ADR-0017, note of 2026-12-28), with the scheme
/// of the road tiles: one layer of a texture array per tile, two floats per sample (signed distance and height of the
/// bottom, both in metres) and an indirection texture with one texel per view chunk (0 = nothing dug, layer + 1).
/// </summary>
public sealed class DugTileTextures : IDisposable
{
    // A technical limit: the indirection holds layer + 1 in a half float, exact only up to 2048.
    private const int LayersMaxExact = 2047;
    private const int ChannelsPerSample = 2;
    // Universal unit conversions: the tiles are in millimetres and the relief in 0.1 mm (ADR-0008 D2).
    private const float MillimetresPerMetre = 1000f;
    private const float ElevationUnitsPerMetre = 10_000f;

    private readonly RoadTileSlots _slots;
    private readonly TerrainDugSource _dug;
    private readonly int _chunksX;
    private readonly int _samplesPerSide;
    private readonly byte[] _scratchSamples;
    private readonly Image _scratchLayer;
    private readonly Image _indirectionImage;
    private readonly Texture2DArray _layers;
    private readonly ImageTexture _indirection;
    private bool _indirectionChanged;
    private int _droppedReported;

    /// <exception cref="ArgumentException">
    /// The map is not whole chunks, a chunk is not whole samples, or there are more layers than the indirection can name.
    /// </exception>
    public DugTileTextures(TerrainHeightLayout layout, TerrainDugSource dug)
    {
        ArgumentNullException.ThrowIfNull(dug);
        if (dug.TilesResidentMax > LayersMaxExact)
        {
            throw new ArgumentException($"At most {LayersMaxExact} dug tiles can be resident, not {dug.TilesResidentMax}.", nameof(dug));
        }

        var chunkSideMm = ChunkSideMm(layout);
        if (layout.WidthCells % layout.ChunkSideCells != 0 || layout.HeightCells % layout.ChunkSideCells != 0
            || chunkSideMm % dug.Field.SampleMm != 0)
        {
            throw new ArgumentException($"The map is not whole chunks, or a chunk of {chunkSideMm} mm is not whole samples.", nameof(layout));
        }

        _dug = dug;
        _chunksX = layout.WidthCells / layout.ChunkSideCells;
        var chunksZ = layout.HeightCells / layout.ChunkSideCells;
        // The dropped tiles are reported here, under the name of this field.
        _slots = new RoadTileSlots(_chunksX * chunksZ, dug.TilesResidentMax, static _ => { });
        _samplesPerSide = (chunkSideMm / dug.Field.SampleMm) + 1;
        _scratchSamples = new byte[_samplesPerSide * _samplesPerSide * ChannelsPerSample * sizeof(float)];
        _scratchLayer = Image.CreateEmpty(_samplesPerSide, _samplesPerSide, false, Image.Format.Rgf);
        _indirectionImage = Image.CreateEmpty(_chunksX, chunksZ, false, Image.Format.Rh);
        _layers = CreateLayers(dug.TilesResidentMax);
        _indirection = ImageTexture.CreateFromImage(_indirectionImage);
    }

    /// <summary>Sets on the material of the terrain the textures of the tiles, the sizes of the field and the look.</summary>
    public void Bind(GodotObject material, TerrainHeightLayout layout)
    {
        ArgumentNullException.ThrowIfNull(material);
        var colour = _dug.Colour;

        Set(material, "dug_layers", _layers);
        Set(material, "dug_indirection", _indirection);
        Set(material, "dug_chunk_side_m", ChunkSideMm(layout) / MillimetresPerMetre);
        Set(material, "dug_sample_m", _dug.Field.SampleMm / MillimetresPerMetre);
        Set(material, "dug_margin_m", _dug.Field.MarginMm / MillimetresPerMetre);
        Set(material, "dug_bank_slope", _dug.BankSlopeRatio);
        Set(material, "dug_toe_m", _dug.ToeInsetMm / MillimetresPerMetre);
        Set(material, "dug_ray_steps_max", _dug.RayStepsMax);
        Set(material, "dug_colour", Color.Color8(colour.Red, colour.Green, colour.Blue));
    }

    public void WriteTile(int chunkIndex, DugFieldTile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        if (tile.SamplesPerSide != _samplesPerSide)
        {
            throw new ArgumentException($"A dug tile has {_samplesPerSide} samples a side, not {tile.SamplesPerSide}.", nameof(tile));
        }

        if (!_slots.TryAssign(chunkIndex, out var layer))
        {
            return;
        }

        FillSamples(tile);
        _scratchLayer.SetData(_samplesPerSide, _samplesPerSide, false, Image.Format.Rgf, _scratchSamples);
        _layers.UpdateLayer(_scratchLayer, layer);
        SetIndirection(chunkIndex, layer + 1);
    }

    public void RemoveTile(int chunkIndex)
    {
        if (_slots.Release(chunkIndex) != RoadTileSlots.NoLayer)
        {
            SetIndirection(chunkIndex, 0);
        }
    }

    public void CommitTiles()
    {
        if (_indirectionChanged)
        {
            _indirection.Update(_indirectionImage);
            _indirectionChanged = false;
        }

        if (_slots.DroppedTotal > _droppedReported)
        {
            _droppedReported = _slots.DroppedTotal;
            GD.PushWarning($"dug field: {_droppedReported} tiles did not fit in the {_dug.TilesResidentMax} resident layers since the build");
        }
    }

    /// <summary>Frees the textures and images on the card now, without waiting for the collector.</summary>
    public void Dispose()
    {
        _layers.Dispose();
        _indirection.Dispose();
        _scratchLayer.Dispose();
        _indirectionImage.Dispose();
    }

    private static int ChunkSideMm(TerrainHeightLayout layout) =>
        (int)Math.Round(layout.ChunkSideCells * (double)layout.CellSideMetres * MillimetresPerMetre);

    private static void Set(GodotObject material, string parameter, Variant value) =>
        material.Call("set_shader_param", parameter, value);

    private Texture2DArray CreateLayers(int layersMax)
    {
        // The same blank image for every layer: the array copies it.
        var images = new Godot.Collections.Array<Image>();
        for (var layer = 0; layer < layersMax; layer++)
        {
            images.Add(_scratchLayer);
        }

        var layers = new Texture2DArray();
        var error = layers.CreateFromImages(images);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"The dug texture array could not be created: {error}.");
        }

        return layers;
    }

    private void FillSamples(DugFieldTile tile)
    {
        var bytes = _scratchSamples.AsSpan();
        var offset = 0;
        for (var z = 0; z < _samplesPerSide; z++)
        {
            for (var x = 0; x < _samplesPerSide; x++)
            {
                BinaryPrimitives.WriteSingleLittleEndian(bytes[offset..], tile.DistanceMm(x, z) / MillimetresPerMetre);
                BinaryPrimitives.WriteSingleLittleEndian(bytes[(offset + sizeof(float))..], tile.BottomUnits(x, z) / ElevationUnitsPerMetre);
                offset += ChannelsPerSample * sizeof(float);
            }
        }
    }

    private void SetIndirection(int chunkIndex, int value)
    {
        _indirectionImage.SetPixel(chunkIndex % _chunksX, chunkIndex / _chunksX, new Color(value, 0, 0));
        _indirectionChanged = true;
    }
}
