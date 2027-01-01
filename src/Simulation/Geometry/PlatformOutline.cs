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
        var edges = Once(CutWhereTheyMeet(Edges(paths)));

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

        var whole = Int128.Abs((Int128)from - to);
        var part = Int128.Abs(from);

        return new(
            Exact.ToGrid(edge.From.X + CellOf(((Int128)edge.To.X - edge.From.X) * part, whole)),
            Exact.ToGrid(edge.From.Z + CellOf(((Int128)edge.To.Z - edge.From.Z) * part, whole)));
    }

    /// <summary>
    /// The edges cut once, each at every vertex and at every rounded crossing whose cell of the grid it goes through (snap
    /// rounding). The pieces then only meet at their ends, so cutting them again would find nothing. A piece that several
    /// edges walk comes out once for each.
    /// </summary>
    /// <remarks>
    /// Were each edge cut where it comes near the others instead, the pieces would cross anew, a millimetre further each time.
    /// </remarks>
    public static List<(Mm2 From, Mm2 To)> CutWhereTheyMeet(List<(Mm2 From, Mm2 To)> edges)
    {
        var stops = StopsOf(edges);
        var pieces = new List<(Mm2, Mm2)>();
        foreach (var edge in edges)
        {
            // An edge goes through the cells one step after another along both axes, so no two are level.
            var own = stops.FindAll(stop => GoesThrough(edge, stop));
            own.Sort((one, two) =>
                Predicates.Dot(edge.From, edge.To, one).CompareTo(Predicates.Dot(edge.From, edge.To, two)));
            for (var i = 1; i < own.Count; i++)
            {
                pieces.Add((own[i - 1], own[i]));
            }
        }

        return pieces;
    }

    // The quotient to the nearest integer, ties up whatever its sign: the cell that owns the place (GoesThrough).
    private static Int128 CellOf(Int128 dividend, Int128 divisor)
    {
        var (quotient, remainder) = Int128.DivRem((2 * dividend) + divisor, 2 * divisor);

        return remainder < 0 ? quotient - 1 : quotient;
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

    private static List<(Mm2 From, Mm2 To)> Once(List<(Mm2 From, Mm2 To)> pieces)
    {
        var once = new List<(Mm2, Mm2)>();
        var seen = new HashSet<(Mm2, Mm2)>();
        foreach (var (from, to) in pieces)
        {
            AddOnce(once, seen, from, to);
        }

        return once;
    }

    private static List<Mm2> StopsOf(List<(Mm2 From, Mm2 To)> edges)
    {
        var stops = new List<Mm2>();
        var seen = new HashSet<Mm2>();
        for (var i = 0; i < edges.Count; i++)
        {
            AddOnce(stops, seen, edges[i].From);
            AddOnce(stops, seen, edges[i].To);
            for (var j = i + 1; j < edges.Count; j++)
            {
                if (CrossingOf(edges[i], edges[j]) is { } crossing)
                {
                    AddOnce(stops, seen, crossing);
                }
            }
        }

        return stops;
    }

    private static void AddOnce(List<Mm2> stops, HashSet<Mm2> seen, Mm2 stop)
    {
        if (seen.Add(stop))
        {
            stops.Add(stop);
        }
    }

    // Whether the edge passes through the cell of the grid round the point. A cell owns its west and north borders and not
    // the other two, as the rounding of a crossing does: every place is in one cell.
    private static bool GoesThrough((Mm2 From, Mm2 To) edge, Mm2 point)
    {
        if (AreApart(edge, (point, point)))
        {
            return false;
        }

        var part = (Enter: new Bound(0, 1, IsOpen: false), Leave: new Bound(1, 1, IsOpen: false));

        return Narrow(ref part, (long)edge.To.X - edge.From.X, (long)point.X - edge.From.X)
            && Narrow(ref part, (long)edge.To.Z - edge.From.Z, (long)point.Z - edge.From.Z)
            && part.Enter.CompareTo(part.Leave) is var order
            && (order < 0 || (order == 0 && !part.Enter.IsOpen && !part.Leave.IsOpen));
    }

    // Leaves of the edge the part within half a step of the point on one axis. False when it does not run along the axis
    // and is elsewhere.
    private static bool Narrow(ref (Bound Enter, Bound Leave) part, long run, long at)
    {
        if (run == 0)
        {
            return at == 0;
        }

        var low = new Bound(Math.Sign(run) * ((2 * at) - 1), 2 * Math.Abs(run), IsOpen: false);
        var high = new Bound(Math.Sign(run) * ((2 * at) + 1), 2 * Math.Abs(run), IsOpen: true);
        var (enter, leave) = run > 0 ? (low, high) : (high, low);
        var (byEnter, byLeave) = (enter.CompareTo(part.Enter), leave.CompareTo(part.Leave));
        part = (
            byEnter > 0 || (byEnter == 0 && enter.IsOpen) ? enter : part.Enter,
            byLeave < 0 || (byLeave == 0 && leave.IsOpen) ? leave : part.Leave);

        return true;
    }

    // How far along an edge, as a fraction, and whether the place itself is left out.
    private readonly record struct Bound(long Dividend, long Divisor, bool IsOpen)
    {
        public int CompareTo(Bound other) =>
            ((Int128)Dividend * other.Divisor).CompareTo((Int128)other.Dividend * Divisor);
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
            // Each edge once each way at most. Without this a mistake in the cuts would take all the memory instead of failing.
            if (walk.Count == 2 * edges.Count)
            {
                throw new InvalidOperationException("The outline of the platform does not close.");
            }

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
