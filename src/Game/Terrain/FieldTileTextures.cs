using System;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>The tiles of a field on the graphics card: how many, how fine and in which format.</summary>
/// <param name="Field">The name of the field in the messages.</param>
/// <param name="LayersMax">Most tiles resident at once.</param>
/// <param name="ChunkSideMm">The side of a chunk of the field.</param>
/// <param name="SampleMm">The distance between two samples.</param>
/// <param name="Format">The format of a sample.</param>
/// <param name="BytesPerSample">The size of a sample in that format.</param>
public readonly record struct FieldTileFormat(
    string Field, int LayersMax, int ChunkSideMm, int SampleMm, Image.Format Format, int BytesPerSample);

/// <summary>
/// The tiles of a field drawn on the terrain (the roads, what has been dug) on the graphics card (story 023b, field
/// contract points 1 and 2): one layer of a texture array per tile and an indirection texture with one texel per view
/// chunk (0 = no tile, layer + 1). Every image and buffer is made in the constructor, so writing a tile never allocates.
/// </summary>
public abstract class FieldTileTextures : IDisposable
{
    // A universal unit conversion: the tiles are in millimetres, the shader works in metres.
    protected const float MillimetresPerMetre = 1000f;
    protected const int ChannelsPerSample = 2;
    // A technical limit: the indirection holds layer + 1 in a half float, exact only up to 2048.
    private const int LayersMaxExact = 2047;

    private readonly FieldTileFormat _format;
    private readonly FieldTileSlots _slots;
    private readonly int _chunksX;
    private readonly byte[] _scratchSamples;
    private readonly Image _scratchLayer;
    private readonly Image _indirectionImage;
    private bool _indirectionChanged;

    /// <exception cref="ArgumentException">
    /// The map is not whole chunks, the field cuts it into chunks of another side or the chunks are not whole samples, or
    /// there are more layers than the indirection can name.
    /// </exception>
    protected FieldTileTextures(TerrainHeightLayout layout, FieldTileFormat format)
    {
        if (format.LayersMax > LayersMaxExact)
        {
            throw new ArgumentException($"At most {LayersMaxExact} {format.Field} tiles can be resident, not {format.LayersMax}.", nameof(format));
        }

        if (format.ChunkSideMm % format.SampleMm != 0)
        {
            throw new ArgumentException($"A chunk of {format.ChunkSideMm} mm is not whole {format.Field} samples of {format.SampleMm} mm.", nameof(format));
        }

        _format = format;
        _slots = FieldTileSlots.ForView(layout, format.ChunkSideMm, format.LayersMax, format.Field, message => GD.PushWarning(message));
        _chunksX = layout.WidthCells / layout.ChunkSideCells;
        SamplesPerSide = (format.ChunkSideMm / format.SampleMm) + 1;
        _scratchSamples = new byte[SamplesPerSide * SamplesPerSide * format.BytesPerSample];
        _scratchLayer = Image.CreateEmpty(SamplesPerSide, SamplesPerSide, false, format.Format);
        _indirectionImage = Image.CreateEmpty(_chunksX, layout.HeightCells / layout.ChunkSideCells, false, Image.Format.Rh);

        Layers = CreateLayers();
        Indirection = ImageTexture.CreateFromImage(_indirectionImage);
    }

    /// <summary>One layer per resident tile.</summary>
    public Texture2DArray Layers { get; }

    /// <summary>One texel per view chunk: 0 without a tile, otherwise its layer + 1.</summary>
    public ImageTexture Indirection { get; }

    protected int SamplesPerSide { get; }

    /// <returns>True when the chunk had a layer, which is free now.</returns>
    public bool RemoveTile(int chunkIndex)
    {
        if (_slots.Release(chunkIndex) == FieldTileSlots.NoLayer)
        {
            return false;
        }

        SetIndirection(chunkIndex, 0);
        return true;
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

    /// <summary>
    /// Frees the textures and images on the card now: a rebuild would otherwise hold the old array (some 17 MB) until the
    /// collector finalises its wrappers (review r649, finding 1).
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Layers.Dispose();
            Indirection.Dispose();
            _scratchLayer.Dispose();
            _indirectionImage.Dispose();
        }
    }

    /// <summary>Gives the chunk a layer for a tile of so many samples a side, if one is free.</summary>
    /// <returns>The bytes of the tile, to fill before <see cref="Upload"/>; empty when no layer is free.</returns>
    protected Span<byte> Reserve(int chunkIndex, int samplesPerSide, out int layer)
    {
        if (samplesPerSide != SamplesPerSide)
        {
            throw new ArgumentException($"A {_format.Field} tile has {SamplesPerSide} samples a side, not {samplesPerSide}.", nameof(samplesPerSide));
        }

        return _slots.TryAssign(chunkIndex, out layer) ? _scratchSamples : [];
    }

    /// <summary>Takes the bytes filled since <see cref="Reserve"/> to the layer; the tile shows after the commit.</summary>
    protected void Upload(int chunkIndex, int layer)
    {
        _scratchLayer.SetData(SamplesPerSide, SamplesPerSide, false, _format.Format, _scratchSamples);
        Layers.UpdateLayer(_scratchLayer, layer);
        SetIndirection(chunkIndex, layer + 1);
    }

    private Texture2DArray CreateLayers()
    {
        // The same blank image for every layer: the array copies it, so the build does not hold a thousand of them.
        var images = new Godot.Collections.Array<Image>();
        for (var layer = 0; layer < _format.LayersMax; layer++)
        {
            images.Add(_scratchLayer);
        }

        var layers = new Texture2DArray();
        var error = layers.CreateFromImages(images);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"The {_format.Field} texture array could not be created: {error}.");
        }

        return layers;
    }

    private void SetIndirection(int chunkIndex, int value)
    {
        _indirectionImage.SetPixel(chunkIndex % _chunksX, chunkIndex / _chunksX, new Color(value, 0, 0));
        _indirectionChanged = true;
    }
}
