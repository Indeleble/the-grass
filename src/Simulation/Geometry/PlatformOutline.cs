using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// The outline of the ground that several closed paths cover together (story herramientas-de-trazado 079b-6). Every
/// crossing is rounded to the grid and becomes a vertex of both edges, and the outline is walked over whole numbers.
/// </summary>
internal static class PlatformOutline
{
    /// <summary>
    /// The border of the largest area the paths close, anticlockwise from its northernmost vertex. What they enclose
    /// without covering it is inside. Empty when they close none.
    /// </summary>
    public static List<Mm2> Around(IReadOnlyList<Mm2[]> paths)
    {
        var edges = Edges(paths);

        // Every cut leaves shorter edges between points of the grid, so the cuts end. Until it does the walk may not: two edges
        // that leave a vertex the same way are one step for it.
        while (Split(edges) is { } split)
        {
            edges = split;
        }

        return edges.Count == 0 ? [] : LargestLoop(OuterWalk(edges));
    }

    /// <summary>Where two edges cross, on the grid; null when they only touch or do not meet.</summary>
    public static Mm2? CrossingOf((Mm2 From, Mm2 To) edge, (Mm2 From, Mm2 To) other)
    {
        if (AreApart(edge, other))
        {
            return null;
        }

        var (from, to) = (Predicates.Cross(other.From, other.To, edge.From), Predicates.Cross(other.From, other.To, edge.To));
        var (otherFrom, otherTo) = (Predicates.Cross(edge.From, edge.To, other.From), Predicates.Cross(edge.From, edge.To, other.To));
        if (Math.Sign(from) * Math.Sign(to) >= 0 || Math.Sign(otherFrom) * Math.Sign(otherTo) >= 0)
        {
            return null;
        }

        var whole = (Int128)from - to;

        return new(
            Exact.ToGrid(edge.From.X + Exact.Rounded(((Int128)edge.To.X - edge.From.X) * from, whole)),
            Exact.ToGrid(edge.From.Z + Exact.Rounded(((Int128)edge.To.Z - edge.From.Z) * from, whole)));
    }

    // Each edge once, whichever way the paths walk it.
    private static List<(Mm2 From, Mm2 To)> Edges(IReadOnlyList<Mm2[]> paths)
    {
        var edges = new List<(Mm2, Mm2)>();
        var seen = new HashSet<(Mm2, Mm2)>();
        foreach (var path in paths)
        {
            for (var i = 0; i < path.Length; i++)
            {
                AddOnce(edges, seen, path[i], path[(i + 1) % path.Length]);
            }
        }

        return edges;
    }

    private static void AddOnce(List<(Mm2, Mm2)> edges, HashSet<(Mm2, Mm2)> seen, Mm2 from, Mm2 to)
    {
        if (from != to && !seen.Contains((to, from)) && seen.Add((from, to)))
        {
            edges.Add((from, to));
        }
    }

    // The edges cut at every vertex on them and at every crossing; null when nothing was cut. Their number does not
    // tell: a cut may leave edges that were already there.
    private static List<(Mm2 From, Mm2 To)>? Split(List<(Mm2 From, Mm2 To)> edges)
    {
        var split = new List<(Mm2, Mm2)>();
        var seen = new HashSet<(Mm2, Mm2)>();
        var wasCut = false;
        foreach (var edge in edges)
        {
            var stops = StopsOn(edge, edges);
            wasCut |= stops.Count > 0;
            var from = edge.From;
            foreach (var stop in stops)
            {
                // Only on what is left of the edge: the piece between two stops a step apart could be as long as the edge,
                // and the cuts would never end.
                if (IsOn((from, edge.To), stop))
                {
                    AddOnce(split, seen, from, stop);
                    from = stop;
                }
            }

            AddOnce(split, seen, from, edge.To);
        }

        return wasCut ? split : null;
    }

    private static List<Mm2> StopsOn((Mm2 From, Mm2 To) edge, List<(Mm2 From, Mm2 To)> edges)
    {
        var stops = new List<Mm2>();
        foreach (var other in edges)
        {
            if (other == edge || AreApart(edge, other))
            {
                continue;
            }

            Mm2?[] meetings = [other.From, other.To, CrossingOf(edge, other)];
            foreach (var meeting in meetings)
            {
                if (meeting is { } stop && IsOn(edge, stop) && !stops.Contains(stop))
                {
                    stops.Add(stop);
                }
            }
        }

        stops.Sort((one, two) =>
        {
            var byWay = Predicates.Dot(edge.From, edge.To, one).CompareTo(Predicates.Dot(edge.From, edge.To, two));

            return byWay != 0 ? byWay : (one.X, one.Z).CompareTo((two.X, two.Z));
        });

        return stops;
    }

    // Between both ends and less than a millimetre, the step of the grid, to a side.
    private static bool IsOn((Mm2 From, Mm2 To) edge, Mm2 point)
    {
        Int128 squared = Predicates.Dot(edge.From, edge.To, edge.To);
        Int128 along = Predicates.Dot(edge.From, edge.To, point);
        Int128 across = Predicates.Cross(edge.From, edge.To, point);

        return point != edge.From && point != edge.To && along > 0 && along < squared && across * across < squared;
    }

    // Farther than the step of the grid on either axis.
    private static bool AreApart((Mm2 From, Mm2 To) edge, (Mm2 From, Mm2 To) other) =>
        AreApart(edge.From.X, edge.To.X, other.From.X, other.To.X) || AreApart(edge.From.Z, edge.To.Z, other.From.Z, other.To.Z);

    private static bool AreApart(int a, int b, int c, int d) =>
        Math.Max(a, b) + 1 < Math.Min(c, d) || Math.Max(c, d) + 1 < Math.Min(a, b);

    // Round the outside, with the ground on the left: at each vertex it takes the first edge anticlockwise from the one it
    // came along. It may pass a vertex, or an edge that closes nothing, more than once.
    private static List<Mm2> OuterWalk(List<(Mm2 From, Mm2 To)> edges)
    {
        var start = edges[0].From;
        var neighbours = new Dictionary<Mm2, List<Mm2>>();
        foreach (var (from, to) in edges)
        {
            foreach (var (vertex, other) in new[] { (from, to), (to, from) })
            {
                if (!neighbours.TryGetValue(vertex, out var known))
                {
                    neighbours.Add(vertex, known = []);
                }

                known.Add(other);
                start = (vertex.Z, vertex.X).CompareTo((start.Z, start.X)) < 0 ? vertex : start;
            }
        }

        // Nothing lies north of the start, so the walk comes from there.
        var first = FirstAnticlockwise(start, new(start.X, start.Z - 1), neighbours[start]);
        var walk = new List<Mm2>();
        var (at, next) = (start, first);
        do
        {
            walk.Add(at);
            (at, next) = (next, FirstAnticlockwise(next, at, neighbours[next]));
        }
        while ((at, next) != (start, first));

        return walk;
    }

    // The next one round the vertex after that way, which itself comes last.
    private static Mm2 FirstAnticlockwise(Mm2 vertex, Mm2 way, List<Mm2> others)
    {
        Mm2? after = null;
        Mm2? lowest = null;
        foreach (var other in others)
        {
            if (lowest is not { } low || Predicates.CompareAngularOrder(vertex, other, low) < 0)
            {
                lowest = other;
            }

            if (Predicates.CompareAngularOrder(vertex, way, other) < 0
                && (after is not { } best || Predicates.CompareAngularOrder(vertex, other, best) < 0))
            {
                after = other;
            }
        }

        return after ?? lowest!.Value;
    }

    // A walk that passes a vertex twice closes a loop there: a sliver left by the rounding, or an edge there and back.
    private static List<Mm2> LargestLoop(List<Mm2> walk)
    {
        List<Mm2> largest = [];
        Int128 area = 0;
        var open = new List<Mm2>();
        foreach (var vertex in (Mm2[])[.. walk, walk[0]])
        {
            var closes = open.IndexOf(vertex);
            if (closes >= 0)
            {
                var loop = open.GetRange(closes, open.Count - closes);
                open.RemoveRange(closes, open.Count - closes);
                if (TwiceAreaOf(loop) > area)
                {
                    (largest, area) = (loop, TwiceAreaOf(loop));
                }
            }

            open.Add(vertex);
        }

        return largest;
    }

    // South is +Z, so anticlockwise on the map is a negative cross product.
    private static Int128 TwiceAreaOf(List<Mm2> loop)
    {
        Int128 twice = 0;
        for (var i = 1; i < loop.Count - 1; i++)
        {
            twice -= Predicates.Cross(loop[0], loop[i], loop[i + 1]);
        }

        return twice;
    }
}
