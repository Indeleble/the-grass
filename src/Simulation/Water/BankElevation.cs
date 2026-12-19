using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>A point of the centre line of the river channel and its bank: bed plus depth (hydrology rule 14).</summary>
public readonly record struct ChannelBankPoint(Mm2 Position, Elevation Bank);

/// <summary>
/// The bank of the channel beside each cell (hydrology rule 14; W7): the highest among the points of the centre line
/// no farther from the cell than the nearest one plus <c>bank_tolerance_m</c>. Between two loops of a meander the
/// higher bank upstream rules, so a cell is not flooded only for being nearer the loop downstream.
/// </summary>
/// <remarks>
/// The centre line does not change during a game, so the bank of a cell is worked out the first time it is asked
/// for and kept; it is derived, never saved. Neither the nearest distance nor the highest bank depend on the order
/// of the points.
/// </remarks>
public sealed class BankElevation
{
    // Universal.
    private const double MmPerMetre = 1000;

    private const int CentreOffsetMm = GridResolve.CellSizeMm / 2;

    private readonly ChannelBankPoint[] _points;
    private readonly double _toleranceMm;
    private readonly int[] _banks;
    private readonly bool[] _known;

    /// <param name="shape">The grid of the terrain.</param>
    /// <param name="points">The centre line of the river channel, in any order.</param>
    /// <param name="toleranceM"><c>bank_tolerance_m</c>.</param>
    public BankElevation(GridShape shape, IReadOnlyList<ChannelBankPoint> points, double toleranceM)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(points);
        ArgumentOutOfRangeException.ThrowIfNegative(toleranceM);

        Shape = shape;
        _points = [.. points];
        _toleranceMm = toleranceM * MmPerMetre;
        _banks = new int[shape.CellCount];
        _known = new bool[shape.CellCount];
    }

    public GridShape Shape { get; }

    /// <returns>False if the channel has no point.</returns>
    public bool TryGetAt(CellIndex cell, out Elevation bank)
    {
        if (_points.Length == 0)
        {
            bank = default;
            return false;
        }

        if (!_known[cell.Value])
        {
            _banks[cell.Value] = HighestNear(CentreOf(cell));
            _known[cell.Value] = true;
        }

        bank = new Elevation(_banks[cell.Value]);
        return true;
    }

    /// <summary>The distances from a cell to a point of the centre line worked out so far, to bound the cost.</summary>
    internal long DistancesMeasured { get; private set; }

    private int HighestNear(Mm2 centre)
    {
        var nearest = double.MaxValue;
        foreach (var point in _points)
        {
            nearest = Math.Min(nearest, DistanceMm(centre, point.Position));
        }

        var reach = nearest + _toleranceMm;
        var highest = int.MinValue;
        foreach (var point in _points)
        {
            if (DistanceMm(centre, point.Position) <= reach)
            {
                highest = Math.Max(highest, point.Bank.Units);
            }
        }

        return highest;
    }

    private double DistanceMm(Mm2 from, Mm2 to)
    {
        DistancesMeasured++;
        var dx = (long)to.X - from.X;
        var dz = (long)to.Z - from.Z;

        return DetMath.Sqrt((double)((dx * dx) + (dz * dz)));
    }

    private Mm2 CentreOf(CellIndex cell)
    {
        var at = Shape.CellAt(cell);

        return new Mm2(
            (at.X * GridResolve.CellSizeMm) + CentreOffsetMm, (at.Z * GridResolve.CellSizeMm) + CentreOffsetMm);
    }
}
