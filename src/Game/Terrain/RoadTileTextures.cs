using System;
using System.Buffers.Binary;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The road tiles on the graphics card (story 023b, field contract points 1 and 2): one layer of a texture array per
/// tile, two half floats per sample (distance in metres, kind), and an indirection texture with one texel per view chunk
/// (0 = no road, layer + 1). Every image and buffer is made in the constructor, so writing a tile never allocates.
/// </summary>
public sealed class RoadTileTextures : IDisposable
{
    // A technical limit: the indirection holds layer + 1 in a half float, exact only up to 2048.
    private const int LayersMaxExact = 2047;
    private const int BytesPerHalf = 2;
    private const int ChannelsPerSample = 2;
    // A universal unit conversion: the tiles are in millimetres, the shader works in metres.
    private const float MillimetresPerMetre = 1000f;

    private readonly RoadTileSlots _slots;
    private readonly int _chunksX;
    private readonly int _samplesPerSide;
    private readonly byte[] _scratchSamples;
    private readonly Image _scratchLayer;
    private readonly Image _indirectionImage;
    private bool _indirectionChanged;

    /// <exception cref="ArgumentException">
    /// The map is not whole chunks, the road field cuts it into chunks of another side, or there are more layers than the
    /// indirection can name.
    /// </exception>
    public RoadTileTextures(TerrainHeightLayout layout, TerrainRoadSource roads)
    {
        ArgumentNullException.ThrowIfNull(roads);
        if (roads.TilesResidentMax > LayersMaxExact)
        {
            throw new ArgumentException($"At most {LayersMaxExact} road tiles can be resident, not {roads.TilesResidentMax}.", nameof(roads));
        }

        _slots = RoadTileSlots.ForView(layout, roads.Field, roads.TilesResidentMax, message => GD.PushWarning(message));
        _chunksX = layout.WidthCells / layout.ChunkSideCells;
        var chunksZ = layout.HeightCells / layout.ChunkSideCells;
        _samplesPerSide = (roads.Field.ChunkSideMm / roads.Field.CellMm) + 1;
        _scratchSamples = new byte[_samplesPerSide * _samplesPerSide * ChannelsPerSample * BytesPerHalf];
        _scratchLayer = Image.CreateEmpty(_samplesPerSide, _samplesPerSide, false, Image.Format.Rgh);
        _indirectionImage = Image.CreateEmpty(_chunksX, chunksZ, false, Image.Format.Rh);

        Layers = CreateLayers(roads.TilesResidentMax);
        Indirection = ImageTexture.CreateFromImage(_indirectionImage);
    }

    /// <summary>One layer per resident tile; the shader of story 023b-2 reads it.</summary>
    public Texture2DArray Layers { get; }

    /// <summary>One texel per view chunk: 0 without a road, otherwise its layer + 1.</summary>
    public ImageTexture Indirection { get; }

    public void WriteTile(int chunkIndex, RoadFieldTile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        if (tile.SamplesPerSide != _samplesPerSide)
        {
            throw new ArgumentException($"A road tile has {_samplesPerSide} samples a side, not {tile.SamplesPerSide}.", nameof(tile));
        }

        if (!_slots.TryAssign(chunkIndex, out var layer))
        {
            return;
        }

        FillSamples(tile);
        _scratchLayer.SetData(_samplesPerSide, _samplesPerSide, false, Image.Format.Rgh, _scratchSamples);
        Layers.UpdateLayer(_scratchLayer, layer);
        SetIndirection(chunkIndex, layer + 1);
    }

    public void RemoveTile(int chunkIndex)
    {
        if (_slots.Release(chunkIndex) != RoadTileSlots.NoLayer)
        {
            SetIndirection(chunkIndex, 0);
        }
    }

    /// <summary>
    /// Frees the textures and images on the card now: a rebuild would otherwise hold the old array (some 17 MB with a
    /// thousand layers) until the collector finalises its wrappers (review r649, finding 1).
    /// </summary>
    public void Dispose()
    {
        Layers.Dispose();
        Indirection.Dispose();
        _scratchLayer.Dispose();
        _indirectionImage.Dispose();
    }

    public void CommitTiles()
    {
        if (_indirectionChanged)
        {
            Indirection.Update(_indirectionImage);
            _indirectionChanged = false;
        }

        _slots.EndCommit();
    }

    private Texture2DArray CreateLayers(int layersMax)
    {
        // The same blank image for every layer: the array copies it, so the build does not hold a thousand of them.
        var images = new Godot.Collections.Array<Image>();
        for (var layer = 0; layer < layersMax; layer++)
        {
            images.Add(_scratchLayer);
        }

        var layers = new Texture2DArray();
        var error = layers.CreateFromImages(images);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"The road texture array could not be created: {error}.");
        }

        return layers;
    }

    private void FillSamples(RoadFieldTile tile)
    {
        var bytes = _scratchSamples.AsSpan();
        var offset = 0;
        for (var z = 0; z < _samplesPerSide; z++)
        {
            for (var x = 0; x < _samplesPerSide; x++)
            {
                BinaryPrimitives.WriteHalfLittleEndian(bytes[offset..], (Half)(tile.DistanceMm(x, z) / MillimetresPerMetre));
                BinaryPrimitives.WriteHalfLittleEndian(bytes[(offset + BytesPerHalf)..], (Half)(int)tile.KindAt(x, z));
                offset += ChannelsPerSample * BytesPerHalf;
            }
        }
    }

    private void SetIndirection(int chunkIndex, int value)
    {
        _indirectionImage.SetPixel(chunkIndex % _chunksX, chunkIndex / _chunksX, new Color(value, 0, 0));
        _indirectionChanged = true;
    }
}
