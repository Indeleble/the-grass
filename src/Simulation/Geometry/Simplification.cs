using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>Douglas-Peucker in exact integers (ADR-0016 D3).</summary>
internal static class Simplification
{
    /// <summary>
    /// The samples that stay: the first, the last and those without which the polyline would pass further
    /// than the tolerance from one of those left out. Of two as far, the earlier one stays.
    /// </summary>
    public static List<Mm2> Simplify(ReadOnlySpan<Mm2> samples, int toleranceMm)
    {
        var keep = new bool[samples.Length];
        keep[0] = true;
        keep[^1] = true;

        // A stack of its own: a long stroke must not depend on the depth of the call stack.
        var pending = new Stack<(int First, int Last)>();
        pending.Push((0, samples.Length - 1));
        while (pending.TryPop(out var span))
        {
            var furthest = FurthestOutside(samples[span.First..(span.Last + 1)], toleranceMm);
            if (furthest > 0)
            {
                var split = span.First + furthest;
                keep[split] = true;
                pending.Push((span.First, split));
                pending.Push((split, span.Last));
            }
        }

        var kept = new List<Mm2>();
        for (var i = 0; i < samples.Length; i++)
        {
            if (keep[i])
            {
                kept.Add(samples[i]);
            }
        }

        return kept;
    }

    // The index of the sample furthest from the segment between the ends, if further than the tolerance; or 0.
    private static int FurthestOutside(ReadOnlySpan<Mm2> span, int toleranceMm)
    {
        var (start, end) = (span[0], span[^1]);
        var lengthSquared = Int128.Max(SquaredDistance(start, end), 1);

        // Every distance is squared and times the squared length, so that none needs a root or a division.
        var worst = (Int128)toleranceMm * toleranceMm * lengthSquared;
        var index = 0;
        for (var i = 1; i < span.Length - 1; i++)
        {
            var distance = ScaledDistance(start, end, span[i], lengthSquared);
            if (distance > worst)
            {
                worst = distance;
                index = i;
            }
        }

        return index;
    }

    // To the segment and not to its line: a stroke that goes past an end and comes back keeps its far point.
    private static Int128 ScaledDistance(Mm2 start, Mm2 end, Mm2 point, Int128 lengthSquared)
    {
        Int128 dx = (long)end.X - start.X;
        Int128 dz = (long)end.Z - start.Z;
        Int128 px = (long)point.X - start.X;
        Int128 pz = (long)point.Z - start.Z;
        var along = (px * dx) + (pz * dz);
        if (along <= 0)
        {
            return SquaredDistance(start, point) * lengthSquared;
        }

        if (along >= (dx * dx) + (dz * dz))
        {
            return SquaredDistance(end, point) * lengthSquared;
        }

        var across = (px * dz) - (pz * dx);

        return across * across;
    }

    private static Int128 SquaredDistance(Mm2 first, Mm2 second)
    {
        Int128 dx = (long)second.X - first.X;
        Int128 dz = (long)second.Z - first.Z;

        return (dx * dx) + (dz * dz);
    }
}
