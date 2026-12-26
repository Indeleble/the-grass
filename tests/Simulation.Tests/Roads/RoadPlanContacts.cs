using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// Where the surfaces of a plan touch away from a common node, worked out without the evaluator: each stroke is walked
/// whole, whatever its sections, and two of them (or one and a road of the network, or one and itself) touch at pairs of
/// places. The pairs around a common node are their junction, no further from it than two roads at the smallest angle
/// touch. Any other lays one surface on the other.
/// </summary>
internal static class RoadPlanContacts
{
    // Between two places of a line. At the width of a path, the distance between two lines is off by 4 mm at most.
    private const int StepMm = 200;

    /// <param name="strokeOf">The stroke of each section of the plan.</param>
    /// <returns>A place of each contact without a common node: the stroke and the point on it, first by its stroke.</returns>
    public static List<Contact> AwayFromANode(RoadPlan plan, IReadOnlyList<int> strokeOf, IRoadNetworkReader roads, IRoadRulesReader rules)
    {
        var graph = new RoadPlanGraph(plan, roads, rules);
        var strokes = strokeOf.Distinct().Order().Select(stroke => StrokeLine(graph, strokeOf, stroke)).ToList();
        var network = roads.SectionsNear(new(int.MinValue / 2, int.MinValue / 2), new(int.MaxValue / 2, int.MaxValue / 2))
            .Select(id => NetworkLine(graph, new(roads.Section(id), roads.Axis(id))));
        var contacts = new List<Contact>();
        var widest = strokes.Max(stroke => stroke.WidthMm);
        var reach = widest / (2 * Math.Sin(Math.Asin(SmallestAngleSine(rules)) / 2));
        var others = strokes.Concat(network).ToList();
        for (var stroke = 0; stroke < strokes.Count; stroke++)
        {
            for (var other = 0; other < others.Count; other++)
            {
                if (other >= stroke && Between(strokes[stroke], others[other], reach, isItself: other == stroke) is { } at)
                {
                    contacts.Add(new(stroke, other < strokes.Count ? other : null, at));
                }
            }
        }

        return contacts;
    }

    private static double SmallestAngleSine(IRoadRulesReader rules)
    {
        var angle = rules.JunctionLimits.Angles.NarrowRoadMinimum;

        return angle.ScaledSine / Math.Sqrt(((double)angle.ScaledSine * angle.ScaledSine) + ((double)angle.ScaledCosine * angle.ScaledCosine));
    }

    // A pair of the contact with no common node, or null.
    private static Mm2? Between(Line first, Line second, double reachMm, bool isItself)
    {
        var touches = TouchesOf(first, second);
        var joined = new bool[first.Places.Count, second.Places.Count];
        foreach (var (one, other) in CommonPlaces(first, second))
        {
            Join(touches, joined, [(one, other)], at =>
                Math.Abs(first.Places[at.I].AlongMm - first.Places[one].AlongMm) <= reachMm
                && Math.Abs(second.Places[at.J].AlongMm - second.Places[other].AlongMm) <= reachMm);
        }

        // A stroke is always beside itself: at a corner, as far as two roads that meet there.
        if (isItself)
        {
            Join(touches, joined, Enumerable.Range(0, first.Places.Count).Select(place => (place, place)), at =>
                Math.Abs(first.Places[at.I].AlongMm - first.Places[at.J].AlongMm) <= 2 * reachMm);
        }

        for (var i = 0; i < first.Places.Count; i++)
        {
            if (Enumerable.Range(0, second.Places.Count).Any(j => touches[i, j] && !joined[i, j]))
            {
                return first.Places[i].At;
            }
        }

        return null;
    }

    private static bool[,] TouchesOf(Line first, Line second)
    {
        var limit = (long)first.WidthMm + second.WidthMm;
        var touches = new bool[first.Places.Count, second.Places.Count];
        for (var i = 0; i < first.Places.Count; i++)
        {
            for (var j = 0; j < second.Places.Count; j++)
            {
                var (one, other) = (first.Places[i], second.Places[j]);
                touches[i, j] = !one.IsReused && !other.IsReused
                    && 4 * RoadPlanTopology.SquaredDistance(one.At, other.At) < limit * limit;
            }
        }

        return touches;
    }

    private static List<(int One, int Other)> CommonPlaces(Line first, Line second) =>
        [.. from one in Enumerable.Range(0, first.Places.Count)
            where first.Places[one].Node is not null
            from other in Enumerable.Range(0, second.Places.Count)
            where first.Places[one].Node == second.Places[other].Node
            select (one, other)];

    // The pairs next to each other from these on, as far as they are wanted.
    private static void Join(bool[,] touches, bool[,] joined, IEnumerable<(int I, int J)> from, Func<(int I, int J), bool> isWanted)
    {
        // Only looked up, never walked.
        var seen = new HashSet<(int, int)>();
        var pending = new Stack<(int I, int J)>(from);
        while (pending.TryPop(out var at))
        {
            var isInside = at.I >= 0 && at.J >= 0 && at.I < touches.GetLength(0) && at.J < touches.GetLength(1);
            if (!isInside || !touches[at.I, at.J] || !isWanted(at) || !seen.Add(at))
            {
                continue;
            }

            joined[at.I, at.J] = true;
            for (var beside = 0; beside < 9; beside++)
            {
                pending.Push((at.I + (beside / 3) - 1, at.J + (beside % 3) - 1));
            }
        }
    }

    private static Line StrokeLine(RoadPlanGraph graph, IReadOnlyList<int> strokeOf, int stroke)
    {
        var sections = Enumerable.Range(0, strokeOf.Count).Where(section => strokeOf[section] == stroke).ToList();
        var places = new List<Place>();
        foreach (var section in sections)
        {
            var topology = graph.Topology[section];
            for (var stop = 0; stop + 1 < topology.Stops.Length; stop++)
            {
                var start = places.Count;
                Walk(places, graph.Piece(section, stop).Span, graph.Reused[section][stop] is not null);
                places[start] = places[start] with { Node = RoadPlanJunctions.Normal(topology.Stops[stop]) };
                places[^1] = places[^1] with { Node = RoadPlanJunctions.Normal(topology.Stops[stop + 1]) };
            }
        }

        return new(places, graph.Plan.Sections[sections[0]].WidthMm);
    }

    private static Line NetworkLine(RoadPlanGraph graph, NearSection road)
    {
        var places = new List<Place>();
        Walk(places, road.Axis.Span, isReused: false);
        var nodes = RoadPlanJunctions.NodesAlong(road, graph.NewStops);
        places[0] = places[0] with { Node = nodes[0] };
        places[^1] = places[^1] with { Node = nodes[^1] };
        foreach (var node in nodes.Skip(1).SkipLast(1))
        {
            var closest = Enumerable.Range(0, places.Count).MinBy(place => RoadPlanTopology.SquaredDistance(places[place].At, node.Position));
            places[closest] = places[closest] with { Node = node };
        }

        return new(places, road.Section.WidthMm);
    }

    private static void Walk(List<Place> places, ReadOnlySpan<Mm2> axis, bool isReused)
    {
        var along = places.Count == 0 ? 0 : places[^1].AlongMm;
        places.Add(new(axis[0], along, isReused));
        for (var i = 1; i < axis.Length; i++)
        {
            var (from, to) = (axis[i - 1], axis[i]);
            var length = Math.Sqrt(RoadPlanTopology.SquaredDistance(from, to));
            var steps = 1 + (int)(length / StepMm);
            for (var step = 1; step <= steps; step++)
            {
                places.Add(new(
                    new(from.X + (int)(((long)to.X - from.X) * step / steps), from.Z + (int)(((long)to.Z - from.Z) * step / steps)),
                    along + (length * step / steps),
                    isReused));
            }

            along += length;
        }
    }

    /// <param name="Other">The other stroke, the same one when it lies on itself, or null for a road of the network.</param>
    internal readonly record struct Contact(int Stroke, int? Other, Mm2 At);

    private readonly record struct Place(Mm2 At, double AlongMm, bool IsReused, RoadStop? Node = null);

    private readonly record struct Line(List<Place> Places, int WidthMm);
}
