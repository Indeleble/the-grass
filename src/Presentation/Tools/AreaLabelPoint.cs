using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>A point inside what an area covers, where its text is written.</summary>
internal static class AreaLabelPoint
{
    /// <summary>A point inside the largest of the simple rings of an area (<see cref="SimplePieces"/>): the middle of
    /// its widest stretch along a line across its middle. Null when the area covers nothing.</summary>
    public static Vector2? Of(Mm2[][] rings)
    {
        if (rings.Length == 0)
        {
            return null;
        }

        var ring = rings.MaxBy(AreaOf)!.Select(PlanCut.MetresOf).ToArray();
        var across = HeightAcrossTheMiddle(ring);
        var crossings = CrossingsAt(ring, across);
        var widest = 0;
        for (var at = 2; at + 1 < crossings.Count; at += 2)
        {
            if (crossings[at + 1] - crossings[at] > crossings[widest + 1] - crossings[widest])
            {
                widest = at;
            }
        }

        return new Vector2((crossings[widest] + crossings[widest + 1]) / 2f, across);
    }

    private static double AreaOf(Mm2[] ring) => Math.Abs(Enumerable.Range(0, ring.Length).Sum(at =>
    {
        var (from, to) = (ring[at], ring[(at + 1) % ring.Length]);
        return ((double)from.X * to.Z) - ((double)to.X * from.Z);
    }));

    // Halfway between the two heights of vertices around the middle, so that the line passes through no vertex.
    private static float HeightAcrossTheMiddle(Vector2[] ring)
    {
        var middle = (ring.Min(point => point.Y) + ring.Max(point => point.Y)) / 2f;
        var below = ring.Where(point => point.Y <= middle).Max(point => point.Y);
        var above = ring.Where(point => point.Y > middle).Min(point => point.Y);
        return (below + above) / 2f;
    }

    // Where the sides cross the line, in order: the inside goes from each odd crossing to the next one.
    private static List<float> CrossingsAt(Vector2[] ring, float height)
    {
        var crossings = new List<float>();
        for (var at = 0; at < ring.Length; at++)
        {
            var (from, to) = (ring[at], ring[(at + 1) % ring.Length]);
            if ((from.Y > height) != (to.Y > height))
            {
                crossings.Add(from.X + ((height - from.Y) / (to.Y - from.Y) * (to.X - from.X)));
            }
        }

        crossings.Sort();
        return crossings;
    }
}
