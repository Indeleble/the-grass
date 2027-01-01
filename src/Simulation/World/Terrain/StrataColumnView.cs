using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The column of a cell from top to bottom (ADR-0008 D3): the fills, what is left of the top layer with
/// soil and the bottom layer, which has no floor. Valid only until the terrain changes.
/// </summary>
public readonly ref struct StrataColumnView
{
    private readonly ReadOnlySpan<FillStratumRow> _fills;

    internal StrataColumnView(ReadOnlySpan<FillStratumRow> fillsBottomToTop) => _fills = fillsBottomToTop;

    public int FillCount => _fills.Length;

    public byte TopLayerSubstrate { get; internal init; }

    /// <summary>In units of <see cref="Elevation"/>; zero when nothing is left.</summary>
    public int TopLayerThickness { get; internal init; }

    public byte BottomSubstrate { get; internal init; }

    public Elevation BottomTop { get; internal init; }

    /// <summary>The substrate that shows at the surface.</summary>
    public byte SubstrateInSight =>
        FillCount > 0 ? FillFromTop(0).Substrate : TopLayerThickness > 0 ? TopLayerSubstrate : BottomSubstrate;

    /// <summary>The fill at a depth, where zero is the one on top.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A depth outside the pile.</exception>
    public FillStratumRow FillFromTop(int depth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(depth);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(depth, _fills.Length);

        return _fills[_fills.Length - 1 - depth];
    }
}
