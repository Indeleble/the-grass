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
    private const int MoistureUnitsPerPercent = 600;

    /// <summary>The units of a moisture of 100 %.</summary>
    internal const int FullMoisture = (int)FullMoisturePct * MoistureUnitsPerPercent;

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

    public double EffectiveMoisturePctAt(CellIndex cell) => MoisturePct(_effectiveMoisture[cell.Value]);

    // For whoever reads the whole map: one question per cell costs too much there.
    internal ReadOnlySpan<ushort> CoversFrom(CellIndex first, int count) => _cover.AsSpan(first.Value, count);

    internal ReadOnlySpan<ushort> DriesFrom(CellIndex first, int count) => _dry.AsSpan(first.Value, count);

    public void SetEffectiveMoisturePct(CellIndex cell, double percent)
    {
        ThrowIfNotAMoisture(percent);

        _effectiveMoisture[cell.Value] = (ushort)Math.Round(percent * MoistureUnitsPerPercent);
    }

    internal static double MoisturePct(int units) => (double)units / MoistureUnitsPerPercent;

    /// <summary>Takes the moisture that the grass feels to that of a day later, on ground with that moisture.</summary>
    /// <param name="catchUp">As in <see cref="EffectiveMoisture.Next"/>.</param>
    /// <returns>The one it ends with, from 0 to <see cref="FullMoisture"/>.</returns>
    internal int FollowMoisture(CellIndex cell, double groundPct, double catchUp)
    {
        ThrowIfNotAMoisture(groundPct);

        var goal = groundPct * MoistureUnitsPerPercent;
        var felt = _effectiveMoisture[cell.Value];
        var next = Rounded(felt, EffectiveMoisture.Next(felt, goal, catchUp), goal);
        _effectiveMoisture[cell.Value] = (ushort)next;

        return next;
    }

    /// <summary>Leaves the cell without grass, green or dry.</summary>
    /// <returns>The units there were of both.</returns>
    internal int Clear(CellIndex cell)
    {
        var units = CoverAt(cell) + DryAt(cell);
        _cover[cell.Value] = 0;
        _dry[cell.Value] = 0;

        return units;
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

    /// <summary>The whole units of a day on the way from some to others: the nearest to the exact ones, but never
    /// still before the goal.</summary>
    /// <remarks>Near the goal a day is worth less than half a unit: to the nearest alone, the slowest rates of the
    /// schema would leave the grass 82 units short for ever.</remarks>
    internal static int Rounded(int from, double next, double goal)
    {
        var to = (int)Math.Round(next);

        return to != from ? to : from + Math.Sign((int)Math.Round(goal) - from);
    }

    // Written so that NaN is out of range too.
    private static void ThrowIfNotAMoisture(double percent)
    {
        if (!(percent is >= 0 and <= FullMoisturePct))
        {
            throw new ArgumentOutOfRangeException(nameof(percent), percent, "A moisture goes from 0 to 100 %.");
        }
    }
}
