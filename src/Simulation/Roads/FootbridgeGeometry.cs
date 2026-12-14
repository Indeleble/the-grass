using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>The deck of a footbridge over the ground: all its length and all its width (roads rule 9). Pure.
/// </summary>
internal static class FootbridgeGeometry
{
    private static readonly int[] Contour = [0, 1, 2, 3];

    /// <summary>How far the ground stands above the deck at worst, in the fine units of the ground; zero or less
    /// when the deck cuts it nowhere.</summary>
    /// <param name="axis">Points of the axis, close enough that the deck is straight between two of them.</param>
    /// <param name="deckFineAt">The height of the deck, level across, at a distance along the axis.</param>
    public static long Intrusion(
        IReadOnlyList<(long DistanceMm, Mm2 Point)> axis, int widthMm, Func<long, long> deckFineAt,
        GroundSurface ground)
    {
        var worst = long.MinValue;
        foreach (var (from, to) in axis.Zip(axis.Skip(1)).Where(pair => pair.First.Point != pair.Second.Point))
        {
            foreach (var point in Probes(Slab(from.Point, to.Point, widthMm / 2)))
            {
                var distance = from.DistanceMm + Along(from.Point, to.Point, point, to.DistanceMm - from.DistanceMm);
                worst = Math.Max(worst, ground.FineAt(point) - deckFineAt(distance));
            }
        }

        return worst;
    }

    // The part of the deck between two points of its axis.
    private static Mm2[] Slab(Mm2 from, Mm2 to, int halfWidthMm)
    {
        var (dx, dz) = ((long)to.X - from.X, (long)to.Z - from.Z);
        var length = (long)Exact.Root((UInt128)RoadPlanTopology.SquaredDistance(from, to));
        var x = (int)Exact.Rounded((Int128)(-dz) * halfWidthMm, length);
        var z = (int)Exact.Rounded((Int128)dx * halfWidthMm, length);

        return
        [
            new(from.X - x, from.Z - z), new(to.X - x, to.Z - z),
            new(to.X + x, to.Z + z), new(from.X + x, from.Z + z),
        ];
    }

    // Over a slab along the grid the ground is highest at its corners, at the cell centres inside it or where its
    // edges cross a line of centres. On a slanted one the slabs are short enough for these points too.
    private static IEnumerable<Mm2> Probes(Mm2[] slab) => GroundSurface.Extremes(slab, Contour)
        .Concat(Contour.SelectMany(i => CrossingsOfCentreLines(slab[i], slab[(i + 1) % slab.Length])));

    private static IEnumerable<Mm2> CrossingsOfCentreLines(Mm2 from, Mm2 to) =>
        CentresBetween(from.X, to.X)
            .Select(x => new Mm2(x, Between(from.Z, to.Z, x - (long)from.X, (long)to.X - from.X)))
            .Concat(CentresBetween(from.Z, to.Z)
                .Select(z => new Mm2(Between(from.X, to.X, z - (long)from.Z, (long)to.Z - from.Z), z)));

    // None for an edge that runs along the lines: its ends are probes already.
    private static IEnumerable<int> CentresBetween(int one, int other)
    {
        if (one == other)
        {
            yield break;
        }

        var high = Math.Max(one, other);
        for (var centre = GroundSurface.CentreFrom(Math.Min(one, other)); centre <= high; centre += GridResolve.CellSizeMm)
        {
            yield return centre;
        }
    }

    private static int Between(int from, int to, long part, long whole) =>
        from + (int)Exact.Rounded((Int128)((long)to - from) * part * Math.Sign(whole), Math.Abs(whole));

    // How far along a piece of the axis the foot of a point is.
    private static long Along(Mm2 from, Mm2 to, Mm2 point, long runMm)
    {
        var (dx, dz) = ((long)to.X - from.X, (long)to.Z - from.Z);
        var projected = ((Int128)((long)point.X - from.X) * dx) + ((Int128)((long)point.Z - from.Z) * dz);
        var squared = (Int128)RoadPlanTopology.SquaredDistance(from, to);
        var clamped = Int128.Clamp(projected, 0, squared);

        return (long)Exact.Rounded(clamped * runMm, squared);
    }
}
