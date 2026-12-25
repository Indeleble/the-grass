using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// The spontaneous grass of every cell: its green cover, its dry biomass and the moisture it feels (vegetation, rule
/// 15). A new one is bare and dry everywhere.
/// </summary>
/// <remarks>
/// The cover and the dry biomass share one whole unit, so what withers passes from one to the other with nothing lost.
/// Every operation touches only its own cell: threads may work on different cells at once.
/// </remarks>
public sealed partial class HerbaceousLayer
{
    /// <summary>The units of a whole green cover.</summary>
    // Technical, not balance: the rounding of the cover stays under 0.0002 a day whatever the biomass in data/ is, and
    // the dry layer holds 21 whole covers.
    public const int FullCover = 3000;

    private const double FullMoisturePct = 100;

    // Technical: a whole percentage is a whole number of units, and 100 % is 60,000 of the 65,535 that fit.
    private const double MoistureUnitsPerPercent = 600;

    private readonly ushort[] _cover;
    private readonly ushort[] _dry;
    private readonly ushort[] _effectiveMoisture;

    public HerbaceousLayer(GridShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Shape = shape;
        _cover = new ushort[shape.CellCount];
        _dry = new ushort[shape.CellCount];
        _effectiveMoisture = new ushort[shape.CellCount];
    }

    public GridShape Shape { get; }

    /// <returns>The green cover, from 0 to <see cref="FullCover"/>.</returns>
    public int CoverAt(CellIndex cell) => _cover[cell.Value];

    /// <returns>The dry biomass, in the units of the cover it withered from.</returns>
    public int DryAt(CellIndex cell) => _dry[cell.Value];

    public double EffectiveMoisturePctAt(CellIndex cell) => _effectiveMoisture[cell.Value] / MoistureUnitsPerPercent;

    public void SetEffectiveMoisturePct(CellIndex cell, double percent)
    {
        // Written so that NaN is out of range too.
        if (!(percent is >= 0 and <= FullMoisturePct))
        {
            throw new ArgumentOutOfRangeException(nameof(percent), percent, "A moisture goes from 0 to 100 %.");
        }

        _effectiveMoisture[cell.Value] = (ushort)Math.Round(percent * MoistureUnitsPerPercent);
    }

    public void Grow(CellIndex cell, int units)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(units);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(units, FullCover - CoverAt(cell));

        _cover[cell.Value] += (ushort)units;
    }

    /// <summary>Turns that much of the green cover into dry biomass.</summary>
    /// <returns>The units that no longer fit in the dry biomass, which the caller has to take elsewhere.</returns>
    public int Wither(CellIndex cell, int units)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(units);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(units, CoverAt(cell));

        var kept = Math.Min(units, ushort.MaxValue - DryAt(cell));
        _cover[cell.Value] -= (ushort)units;
        _dry[cell.Value] += (ushort)kept;

        return units - kept;
    }
}
