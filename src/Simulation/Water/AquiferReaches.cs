using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The reaches of the aquifer: stretches of a fixed length along the channel, and the cells of each, which are
/// those whose nearest point of the channel falls in it (hydrology rule 10). Derived, not state.
/// </summary>
public sealed class AquiferReaches
{
    private const double MillimetresPerMetre = 1_000;

    private readonly int[] _reachOfCell;
    private readonly int[] _cellCounts;
    private readonly IReadOnlyList<CellIndex>[] _channelCells;

    /// <param name="shape">The grid of the map.</param>
    /// <param name="centreLine">The centre line of the river, upstream first, without repeated points.</param>
    /// <param name="channelCells">The cells the static water map marks as channel or initial pond, in any order.</param>
    /// <param name="zoneLengthM">"longitud_zona_acuifero_m".</param>
    public AquiferReaches(
        GridShape shape, IReadOnlyList<Mm2> centreLine, IReadOnlyList<CellIndex> channelCells, double zoneLengthM)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(centreLine);
        ArgumentNullException.ThrowIfNull(channelCells);
        ArgumentOutOfRangeException.ThrowIfLessThan(centreLine.Count, 2, nameof(centreLine));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(zoneLengthM);

        var segments = SegmentsOf(centreLine);
        var zoneLengthMm = zoneLengthM * MillimetresPerMetre;
        var last = segments[^1];
        Count = (int)Math.Ceiling((last.StartsAtMm + last.LengthMm) / zoneLengthMm);

        _reachOfCell = new int[shape.CellCount];
        _cellCounts = new int[Count];
        for (var index = 0; index < _reachOfCell.Length; index++)
        {
            var alongMm = DistanceAlongToNearest(segments, shape.CellAt(new CellIndex(index)));

            // The very end of the channel closes the last reach instead of opening another.
            var reach = Math.Min((int)(alongMm / zoneLengthMm), Count - 1);
            _reachOfCell[index] = reach;
            _cellCounts[reach]++;
        }

        var byReach = channelCells.OrderBy(cell => cell.Value).ToLookup(ReachOf);
        _channelCells = [.. Enumerable.Range(0, Count).Select(reach => Array.AsReadOnly(byReach[reach].ToArray()))];
    }

    public int Count { get; }

    public int ReachOf(CellIndex cell) => _reachOfCell[cell.Value];

    public int CellCountOf(int reach) => _cellCounts[reach];

    /// <summary>Where the reach discharges, in cell order, with water or without it.</summary>
    public IReadOnlyList<CellIndex> ChannelCellsOf(int reach) => _channelCells[reach];

    private static Segment[] SegmentsOf(IReadOnlyList<Mm2> centreLine)
    {
        var segments = new Segment[centreLine.Count - 1];
        var startsAtMm = 0.0;
        for (var i = 0; i < segments.Length; i++)
        {
            var (from, to) = (centreLine[i], centreLine[i + 1]);
            double x = (double)to.X - from.X, z = (double)to.Z - from.Z;
            ArgumentOutOfRangeException.ThrowIfZero((x * x) + (z * z), nameof(centreLine));

            segments[i] = new Segment(from, x, z, startsAtMm, DetMath.Sqrt((x * x) + (z * z)));
            startsAtMm += segments[i].LengthMm;
        }

        return segments;
    }

    // Only IEEE basic operations and DetMath, so every machine assigns the same reach. A tie goes upstream.
    private static double DistanceAlongToNearest(Segment[] segments, GridCell cell)
    {
        double x = (cell.X + 0.5) * GridResolve.CellSizeMm, z = (cell.Z + 0.5) * GridResolve.CellSizeMm;
        var nearest = double.PositiveInfinity;
        var alongMm = 0.0;
        foreach (var segment in segments)
        {
            var (squaredDistance, fraction) = segment.Project(x, z);
            if (squaredDistance < nearest)
            {
                nearest = squaredDistance;
                alongMm = segment.StartsAtMm + (fraction * segment.LengthMm);
            }
        }

        return alongMm;
    }

    private readonly record struct Segment(Mm2 From, double X, double Z, double StartsAtMm, double LengthMm)
    {
        public (double SquaredDistance, double Fraction) Project(double x, double z)
        {
            double fromX = x - From.X, fromZ = z - From.Z;
            var fraction = Math.Clamp(((fromX * X) + (fromZ * Z)) / ((X * X) + (Z * Z)), 0, 1);
            double offX = fromX - (fraction * X), offZ = fromZ - (fraction * Z);

            return ((offX * offX) + (offZ * offZ), fraction);
        }
    }
}
