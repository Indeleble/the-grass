using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// Whether pieces really are a partition. Roads that leave a node apart may still run into each other further
/// out, where no corner can help: then the junction is not built.
/// </summary>
internal static class JunctionOverlap
{
    /// <summary>
    /// True when every piece goes anticlockwise round some area, no two edges cross or touch and the border
    /// is one loop: together that leaves no room for two pieces to cover the same ground.
    /// </summary>
    public static bool IsPartition(ReadOnlySpan<Mm2> vertices, IReadOnlyList<int[]> contours)
    {
        var edges = new List<(int From, int To)>();
        foreach (var contour in contours)
        {
            if (!IsAnticlockwise(vertices, contour))
            {
                return false;
            }

            for (var i = 0; i < contour.Length; i++)
            {
                edges.Add((contour[i], contour[(i + 1) % contour.Length]));
            }
        }

        return IsOneLoop(edges) && AreClear(vertices, edges);
    }

    /// <summary>Whether the contour winds round the point.</summary>
    public static bool Contains(ReadOnlySpan<Mm2> vertices, ReadOnlySpan<int> contour, Mm2 point)
    {
        var inside = false;
        for (var i = 0; i < contour.Length; i++)
        {
            var (a, b) = (vertices[contour[i]], vertices[contour[(i + 1) % contour.Length]]);
            if ((a.Z > point.Z) != (b.Z > point.Z))
            {
                // Only an edge that passes east of the point counts, whichever way it runs.
                inside ^= Math.Sign(Predicates.Cross(a, b, point)) == Math.Sign(b.Z - a.Z);
            }
        }

        return inside;
    }

    private static bool IsAnticlockwise(ReadOnlySpan<Mm2> vertices, int[] contour)
    {
        Int128 twice = 0;
        for (var i = 1; i < contour.Length - 1; i++)
        {
            twice += Predicates.Cross(vertices[contour[0]], vertices[contour[i]], vertices[contour[i + 1]]);
        }

        // South is +Z, so anticlockwise on the map is a negative cross product.
        return twice < 0;
    }

    // The edges that no other piece walks the opposite way must chain into a single loop.
    private static bool IsOneLoop(List<(int From, int To)> edges)
    {
        var present = new HashSet<(int, int)>(edges);
        if (present.Count != edges.Count)
        {
            return false;
        }

        var next = new Dictionary<int, int>();
        var start = -1;
        foreach (var (from, to) in edges)
        {
            if (present.Contains((to, from)))
            {
                continue;
            }

            if (!next.TryAdd(from, to))
            {
                return false;
            }

            start = from;
        }

        var walked = 0;
        var at = start;
        while (walked < next.Count && next.TryGetValue(at, out var following))
        {
            at = following;
            walked++;
            if (at == start)
            {
                break;
            }
        }

        return at == start && walked == next.Count;
    }

    // Whether no two edges cross or lie over each other; edges that share an end only meet there.
    internal static bool AreClear(ReadOnlySpan<Mm2> vertices, List<(int From, int To)> edges)
    {
        for (var i = 0; i < edges.Count; i++)
        {
            var (a, b) = (vertices[edges[i].From], vertices[edges[i].To]);
            for (var j = i + 1; j < edges.Count; j++)
            {
                if (Meet(a, b, vertices[edges[j].From], vertices[edges[j].To]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // Crossing, or an end of one inside the other. Sharing an end is how edges meet.
    internal static bool Meet(Mm2 a, Mm2 b, Mm2 c, Mm2 d)
    {
        // Most pairs are far apart, and this is far cheaper than the products.
        if (AreApart(a.X, b.X, c.X, d.X) || AreApart(a.Z, b.Z, c.Z, d.Z))
        {
            return false;
        }

        return Crossing(a, b, c, d) || IsInside(c, a, b) || IsInside(d, a, b) || IsInside(a, c, d) || IsInside(b, c, d);
    }

    // Each edge has the ends of the other one on both sides of it.
    internal static bool Crossing(Mm2 a, Mm2 b, Mm2 c, Mm2 d) =>
        Predicates.Orientation(a, b, c) * Predicates.Orientation(a, b, d) < 0
        && Predicates.Orientation(c, d, a) * Predicates.Orientation(c, d, b) < 0;

    private static bool AreApart(int a, int b, int c, int d) =>
        Math.Max(a, b) < Math.Min(c, d) || Math.Max(c, d) < Math.Min(a, b);

    // On the edge and at neither of its ends.
    internal static bool IsInside(Mm2 point, Mm2 a, Mm2 b) =>
        point != a && point != b
        && !AreApart(a.X, b.X, point.X, point.X) && !AreApart(a.Z, b.Z, point.Z, point.Z)
        && Predicates.Orientation(a, b, point) == 0;
}
