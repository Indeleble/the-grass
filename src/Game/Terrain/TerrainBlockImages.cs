using System;
using System.Runtime.InteropServices;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// Turns the values of one block of the render grid into the image the terrain blits into a region map: heights into a
/// float image, colours into an 8-bit one. The buffers and images are made once, so an upload never allocates (render
/// 030: 0 B per frame).
/// </summary>
internal sealed class TerrainBlockImages
{
    // A universal unit conversion: the relief is in 0.1 mm (ADR-0008 D2).
    private const float ElevationUnitsPerMetre = 10_000f;

    // The alpha the engine gives a blank colour map: its roughness, 0.5 (a technical value of the extension).
    private const byte BlankRoughness = 128;
    private const int BytesPerColour = 4;

    private readonly int _side;
    private readonly float[] _heights;
    private readonly byte[] _heightBytes;
    private readonly Image _heightImage;
    private readonly byte[] _colourBytes;
    private readonly Image _colourImage;

    public TerrainBlockImages(int sideCells)
    {
        _side = sideCells;
        CellCount = sideCells * sideCells;
        Whole = new Rect2I(0, 0, sideCells, sideCells);
        _heights = new float[CellCount];
        _heightBytes = new byte[CellCount * sizeof(float)];
        _heightImage = Image.CreateEmpty(sideCells, sideCells, false, Image.Format.Rf);
        _colourBytes = new byte[CellCount * BytesPerColour];
        _colourImage = Image.CreateEmpty(sideCells, sideCells, false, Image.Format.Rgba8);
    }

    /// <summary>The cells of a block: what each conversion expects.</summary>
    public int CellCount { get; }

    /// <summary>The whole of either image, the source rectangle of a blit.</summary>
    public Rect2I Whole { get; }

    /// <summary>The heights of a block, in relief units, as the height map stores them (metres).</summary>
    /// <returns>An image owned by this object, overwritten by the next call.</returns>
    public Image HeightsOf(ReadOnlySpan<int> block)
    {
        for (var cell = 0; cell < _heights.Length; cell++)
        {
            _heights[cell] = block[cell] / ElevationUnitsPerMetre;
        }

        MemoryMarshal.AsBytes(_heights.AsSpan()).CopyTo(_heightBytes);
        _heightImage.SetData(_side, _side, false, Image.Format.Rf, _heightBytes);
        return _heightImage;
    }

    /// <summary>The colours of a block as the colour map stores them, with the engine's blank roughness.</summary>
    /// <returns>An image owned by this object, overwritten by the next call.</returns>
    public Image ColoursOf(ReadOnlySpan<PaintColour> block)
    {
        for (var cell = 0; cell < CellCount; cell++)
        {
            var colour = block[cell];
            var offset = cell * BytesPerColour;
            _colourBytes[offset] = colour.Red;
            _colourBytes[offset + 1] = colour.Green;
            _colourBytes[offset + 2] = colour.Blue;
            _colourBytes[offset + 3] = BlankRoughness;
        }

        _colourImage.SetData(_side, _side, false, Image.Format.Rgba8, _colourBytes);
        return _colourImage;
    }
}
