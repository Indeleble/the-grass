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
/// for and kept; it is derived, never saved. The points are sorted into square zones as wide as the tolerance, and a
/// cell looks at the zones around its own in rings: first until the nearest point is certain, then until every point
/// within the reach is seen, each distance worked out once. Neither the nearest distance nor the highest bank depend
/// on the order of the points nor on the size of the zones, so the result is that of comparing every point.
/// </remarks>
public sealed class BankElevation
{
    // Universal.
    private const double MmPerMetre = 1000;

    private const int CentreOffsetMm = GridResolve.CellSizeMm / 2;

    private readonly CentreLineZones? _zones;
    private readonly double _toleranceMm;
    private readonly int[] _banks;
    private readonly bool[] _known;
    private readonly List<(double DistanceMm, int Bank)> _seen = [];
    private readonly List<ChannelBankPoint> _ring = [];

    /// <param name="shape">The grid of the terrain.</param>
    /// <param name="points">The centre line of the river channel, in any order.</param>
    /// <param name="toleranceM"><c>bank_tolerance_m</c>.</param>
    public BankElevation(GridShape shape, IReadOnlyList<ChannelBankPoint> points, double toleranceM)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(points);
        ArgumentOutOfRangeException.ThrowIfNegative(toleranceM);

        Shape = shape;
        _toleranceMm = toleranceM * MmPerMetre;
        _zones = points.Count == 0 ? null : new CentreLineZones(points, _toleranceMm);
        _banks = new int[shape.CellCount];
        _known = new bool[shape.CellCount];
    }

    public GridShape Shape { get; }

    /// <summary>The distances from a cell to a point of the centre line worked out so far, to bound the cost.</summary>
    internal long DistancesMeasured { get; private set; }

    /// <returns>False if the channel has no point.</returns>
    public bool TryGetAt(CellIndex cell, out Elevation bank)
    {
        if (_zones is null)
        {
            bank = default;
            return false;
        }

        if (!_known[cell.Value])
        {
            _banks[cell.Value] = HighestNear(_zones, CentreOf(cell));
            _known[cell.Value] = true;
        }

        bank = new Elevation(_banks[cell.Value]);
        return true;
    }

    // A point in a zone beyond the rings looked at is farther than rings × side, so the nearest is certain once it is
    // no farther than that, and every point within the reach has been seen once that bound passes the reach.
    private int HighestNear(CentreLineZones zones, Mm2 centre)
    {
        _seen.Clear();
        var nearest = double.MaxValue;
        var ring = 0;
        for (; ; ring++)
        {
            nearest = Math.Min(nearest, Measure(zones, centre, ring));
            if (nearest <= ring * zones.SideMm)
            {
                break;
            }
        }

        var reach = nearest + _toleranceMm;
        while (ring * zones.SideMm < reach)
        {
            Measure(zones, centre, ++ring);
        }

        return HighestWithin(reach);
    }

    // The nearest of the points of the ring, which are added to those seen.
    private double Measure(CentreLineZones zones, Mm2 centre, int ring)
    {
        var nearest = double.MaxValue;
        _ring.Clear();
        zones.AddRing(centre, ring, _ring);
        foreach (var point in _ring)
        {
            var distance = DistanceMm(centre, point.Position);
            _seen.Add((distance, point.Bank.Units));
            nearest = Math.Min(nearest, distance);
        }

        return nearest;
    }

    private int HighestWithin(double reach)
    {
        var highest = int.MinValue;
        foreach (var (distance, bank) in _seen)
        {
            if (distance <= reach)
            {
                highest = Math.Max(highest, bank);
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

    /// <summary>The points of the centre line sorted into a uniform grid of square zones over their extent.</summary>
    private sealed class CentreLineZones
    {
        // Technical: at least a cell wide, so a tolerance of 0 does not make a zone by millimetre, and no more zones
        // than this many by point, so the memory follows the points and not the extent. Neither changes the result.
        private const long MostZonesPerPoint = 4;

        private readonly ChannelBankPoint[] _sorted;
        private readonly int[] _firstOfZone;
        private readonly int _originX;
        private readonly int _originZ;
        private readonly long _columns;
        private readonly long _rows;

        public CentreLineZones(IReadOnlyList<ChannelBankPoint> points, double toleranceMm)
        {
            var (maxX, maxZ) = (int.MinValue, int.MinValue);
            (_originX, _originZ) = (int.MaxValue, int.MaxValue);
            foreach (var point in points)
            {
                (_originX, _originZ) = (Math.Min(_originX, point.Position.X), Math.Min(_originZ, point.Position.Z));
                (maxX, maxZ) = (Math.Max(maxX, point.Position.X), Math.Max(maxZ, point.Position.Z));
            }

            SideMm = Math.Max((long)Math.Ceiling(toleranceMm), GridResolve.CellSizeMm);
            while (ZonesAcross(maxX - (long)_originX) * ZonesAcross(maxZ - (long)_originZ)
                > MostZonesPerPoint * points.Count)
            {
                SideMm *= 2;
            }

            (_columns, _rows) = (ZonesAcross(maxX - (long)_originX), ZonesAcross(maxZ - (long)_originZ));
            (_sorted, _firstOfZone) = SortIntoZones(points);
        }

        public long SideMm { get; }

        /// <summary>The points of the zones whose column or row is <paramref name="ring"/> away from the centre's.</summary>
        public void AddRing(Mm2 centre, int ring, List<ChannelBankPoint> into)
        {
            var (column, row) = (ZoneAlong(centre.X, _originX), ZoneAlong(centre.Z, _originZ));
            for (var z = Math.Max(row - ring, 0); z <= Math.Min(row + ring, _rows - 1); z++)
            {
                var edge = z == row - ring || z == row + ring;
                var step = edge || ring == 0 ? 1 : 2 * ring;
                for (var x = column - ring; x <= column + ring; x += step)
                {
                    if (x < 0 || x >= _columns)
                    {
                        continue;
                    }

                    // A span, not an ArraySegment: the latter would take AddRange(IEnumerable) and be boxed by zone.
                    var zone = (int)((z * _columns) + x);
                    into.AddRange(new ReadOnlySpan<ChannelBankPoint>(
                        _sorted, _firstOfZone[zone], _firstOfZone[zone + 1] - _firstOfZone[zone]));
                }
            }
        }

        private long ZonesAcross(long extentMm) => (extentMm / SideMm) + 1;

        // Rounded down, also for a centre before the origin.
        private long ZoneAlong(int coordinate, int origin)
        {
            var offset = (long)coordinate - origin;

            return offset >= 0 ? offset / SideMm : -((SideMm - 1 - offset) / SideMm);
        }

        private (ChannelBankPoint[] Sorted, int[] FirstOfZone) SortIntoZones(IReadOnlyList<ChannelBankPoint> points)
        {
            var first = new int[(_columns * _rows) + 1];
            foreach (var point in points)
            {
                first[ZoneOf(point) + 1]++;
            }

            for (var zone = 1; zone < first.Length; zone++)
            {
                first[zone] += first[zone - 1];
            }

            var sorted = new ChannelBankPoint[points.Count];
            var next = (int[])first.Clone();
            foreach (var point in points)
            {
                sorted[next[ZoneOf(point)]++] = point;
            }

            return (sorted, first);
        }

        private int ZoneOf(ChannelBankPoint point) =>
            (int)((ZoneAlong(point.Position.Z, _originZ) * _columns) + ZoneAlong(point.Position.X, _originX));
    }
}
