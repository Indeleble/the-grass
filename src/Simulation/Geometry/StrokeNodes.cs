using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits that place the nodes of a stroke, taken from data/ and converted by the caller.</summary>
/// <param name="MinNodeSpacingMm">The least distance between two nodes, <c>separacion_nodos_min_m</c>.</param>
/// <param name="WidthMm">The width of the road, which tells a kink from one too sharp.</param>
/// <param name="Straight">The limits that classify a vertex between two lines.</param>
public readonly record struct StrokeNodeLimits(int MinNodeSpacingMm, int WidthMm, StraightStrokeLimits Straight)
{
    internal Int128 SpacingSquared => (Int128)MinNodeSpacingMm * MinNodeSpacingMm;
}

/// <summary>Where a canonical stroke with curves is split into sections between nodes (roads rule 11; ADR-0016 D3).</summary>
/// <remarks>
/// Every decision is taken in integers and on the set of nodes, never in the order the stroke is walked, so that a
/// stroke and its reverse give the same nodes. "Closer than the spacing" is always a straight distance, d² &lt; s².
/// </remarks>
public static class StrokeNodes
{
    /// <summary>The sections of the stroke, in order, one between each two of its nodes.</summary>
    /// <remarks>
    /// The ends and the clicks that stay on the axis are nodes (rule 5). A curve has a node where it starts and where
    /// it ends, or one in its middle when its chord is shorter than the spacing (rule 2). Two curves with a line
    /// shorter than the spacing between them have a single node at one end of it (3b). A generated node closer than
    /// the spacing to a click goes (3c), and generated nodes in a row closer than it are left as one (3d). A kink with
    /// no arc is never a point of cut, so that the evaluator still rejects it (rule 4), nor where the arc of the next kink
    /// starts at it: a node there would be a junction with no room for its corner.
    /// </remarks>
    public static IReadOnlyList<Stroke> Split(Stroke stroke, StrokeNodeLimits limits)
    {
        var spacingSquared = limits.SpacingSquared;
        var clicks = ClicksOf(stroke, limits);
        var halves = new Dictionary<int, ArcHalves>();
        var candidates = Candidates(stroke, limits, halves);
        AddFrontiers(stroke, candidates, clicks, limits);
        var generated = candidates.Values.Where(node => !IsNearAny(node, clicks, spacingSquared)).ToList();
        var nodes = WithoutCloseRuns(clicks, generated, spacingSquared);

        return nodes.Count == clicks.Count && clicks.Count == 2 ? [stroke] : Cut(stroke, nodes, halves);
    }

    // Rules 1 and 5: the ends, and every vertex between two lines that stays on the axis. A kink or a turn too sharp
    // is not one (rule 4), nor a kink that only seems aligned for the few millimetres of line that an arc left before it.
    private static List<Node> ClicksOf(Stroke stroke, StrokeNodeLimits limits)
    {
        var points = stroke.Points;
        var primitives = stroke.Primitives;
        var clicks = new List<Node> { Node.ClickAt(0, points[0].Position) };
        for (var i = 1; i < points.Length - 1; i++)
        {
            if (primitives[i - 1].SagittaMm == 0 && primitives[i].SagittaMm == 0)
            {
                var corner = new StraightCorner(points[i - 1].Position, points[i].Position, points[i + 1].Position);
                if (StraightStroke.Classify(corner, limits.WidthMm, limits.Straight) is StraightVertex.Aligned or StraightVertex.Gentle
                    && !IsKinkWithNoArc(stroke, i, limits.Straight.Curve))
                {
                    clicks.Add(Node.ClickAt(i, points[i].Position));
                }
            }
        }

        clicks.Add(Node.ClickAt(points.Length - 1, points[^1].Position));

        return clicks;
    }

    // Rules 1 and 2: the ends of every arc, or its middle when its chord is short. The ends of the stroke are clicks.
    // A short arc whose halves would round to lines is not cut.
    private static SortedDictionary<int, Node> Candidates(
        Stroke stroke, StrokeNodeLimits limits, Dictionary<int, ArcHalves> halves)
    {
        var curve = limits.Straight.Curve;
        var candidates = new SortedDictionary<int, Node>();
        foreach (var i in ArcsOf(stroke))
        {
            var (start, end, sagitta) = ArcAt(stroke, i);
            if (DistanceSquared(start, end) >= limits.SpacingSquared)
            {
                foreach (var node in new[] { Node.AtPoint(i, start), Node.AtPoint(i + 1, end) }
                    .Where(node => !IsKinkWithNoArc(stroke, node.Ordinal / 2, curve)))
                {
                    candidates[node.Ordinal] = node;
                }

                continue;
            }

            var halved = ArcSampling.Halve(start, end, sagitta, curve.MinRadiusMm);
            if (halved.First.SagittaMm != 0 && halved.Second.SagittaMm != 0)
            {
                halves[i] = halved;
                candidates[(2 * i) + 1] = Node.InMiddleOf(i, halved.Middle);
            }
        }

        candidates.Remove(0);
        candidates.Remove(2 * (stroke.Points.Length - 1));

        return candidates;
    }

    // Rule 3b (and 3a, a line of none): two curves in a row with a line shorter than the spacing between them lose the
    // candidates on that side, their middles included, for a single node at one end of the line, or keep them if both are
    // kinks with no arc.
    private static void AddFrontiers(Stroke stroke, SortedDictionary<int, Node> candidates, List<Node> clicks, StrokeNodeLimits limits)
    {
        var arcs = ArcsOf(stroke).ToArray();
        var frontiers = new List<Node>();
        for (var j = 1; j < arcs.Length; j++)
        {
            var (endOfFirst, startOfSecond) = (arcs[j - 1] + 1, arcs[j]);
            var (ending, starting) = (stroke.Points[endOfFirst].Position, stroke.Points[startOfSecond].Position);
            var ends = new[] { Node.AtPoint(endOfFirst, ending), Node.AtPoint(startOfSecond, starting) }
                .Where(node => !IsKinkWithNoArc(stroke, node.Ordinal / 2, limits.Straight.Curve))
                .ToArray();
            if (DistanceSquared(ending, starting) >= limits.SpacingSquared || ends.Length == 0)
            {
                continue;
            }

            foreach (var ordinal in new[] { 2 * endOfFirst, (2 * endOfFirst) - 1, 2 * startOfSecond, (2 * startOfSecond) + 1 })
            {
                candidates.Remove(ordinal);
            }

            frontiers.Add(Frontier(ends[0], ends[^1], clicks, limits.SpacingSquared));
        }

        foreach (var frontier in frontiers)
        {
            candidates[frontier.Ordinal] = frontier;
        }
    }

    // P6a: the end that rule 3c keeps; when both stay or both go, the lower in (X, Z). Neither depends on the way.
    private static Node Frontier(Node ending, Node starting, List<Node> clicks, Int128 spacingSquared)
    {
        var (endingStays, startingStays) = (!IsNearAny(ending, clicks, spacingSquared), !IsNearAny(starting, clicks, spacingSquared));
        if (endingStays != startingStays)
        {
            return endingStays ? ending : starting;
        }

        return IsLower(ending.Position, starting.Position) ? ending : starting;
    }

    // Rule 3d: every run of generated nodes in a row, each closer than the spacing to the next, keeps its lowest in
    // (X, Z), drops those of the run closer than the spacing to it and goes on with the rest. Repeated until no two
    // generated nodes in a row are that close, since a node dropped brings its neighbours together.
    private static List<Node> WithoutCloseRuns(List<Node> clicks, List<Node> generated, Int128 spacingSquared)
    {
        while (true)
        {
            var nodes = clicks.Concat(generated).OrderBy(node => node.Ordinal).ToList();
            var dropped = RunsOf(nodes, spacingSquared).SelectMany(run => Thinned(run, spacingSquared)).ToHashSet();
            if (dropped.Count == 0)
            {
                return nodes;
            }

            generated.RemoveAll(dropped.Contains);
        }
    }

    // Generated nodes in a row with no click between them, each closer than the spacing to the next.
    private static IEnumerable<List<Node>> RunsOf(List<Node> nodes, Int128 spacingSquared)
    {
        var run = new List<Node>();
        for (var i = 0; i < nodes.Count; i++)
        {
            var continues = run.Count > 0 && !nodes[i].IsClick && DistanceSquared(run[^1].Position, nodes[i].Position) < spacingSquared;
            if (!continues)
            {
                if (run.Count > 1)
                {
                    yield return run;
                }

                run = nodes[i].IsClick ? [] : [nodes[i]];
                continue;
            }

            run.Add(nodes[i]);
        }

        if (run.Count > 1)
        {
            yield return run;
        }
    }

    // The nodes of a run that rule 3d drops.
    private static List<Node> Thinned(List<Node> run, Int128 spacingSquared)
    {
        var left = run.ToList();
        var dropped = new List<Node>();
        while (left.Count > 0)
        {
            var lowest = left.Aggregate((best, node) => IsLower(node.Position, best.Position) ? node : best);
            left.Remove(lowest);
            dropped.AddRange(left.Where(node => DistanceSquared(node.Position, lowest.Position) < spacingSquared));
            left.RemoveAll(node => DistanceSquared(node.Position, lowest.Position) < spacingSquared);
        }

        return dropped;
    }

    private static List<Stroke> Cut(Stroke stroke, List<Node> nodes, Dictionary<int, ArcHalves> halves)
    {
        var cuts = nodes.Select(node => node.Ordinal).ToHashSet();
        var sections = new Sections(stroke.Points[0]);
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            if (cuts.Contains((2 * i) + 1))
            {
                var halved = halves[i];
                sections.Add(halved.First, new StrokePoint(halved.Middle));
                sections.Close();
                sections.Add(halved.Second, stroke.Points[i + 1]);
            }
            else
            {
                sections.Add(stroke.Primitives[i], stroke.Points[i + 1]);
            }

            if (cuts.Contains(2 * (i + 1)))
            {
                sections.Close();
            }
        }

        return sections.All;
    }

    // Rule 4: a point inside the stroke where a kink was left with no arc. Only the arcs of kinks in a row with no room go
    // under the minimum radius (rule 11 of the tool): a corner beside any other arc is drawn on purpose, and it is a node.
    private static bool IsKinkWithNoArc(Stroke stroke, int point, CurveLimits curve)
    {
        var last = stroke.Primitives.Length - 1;

        return point > 0 && point <= last
            && Enumerable.Range(point - 2, 4).Any(i => i >= 0 && i <= last && IsTight(stroke, i, curve.MinRadiusMm))
            && StraightStroke.TurnsAt(stroke, point, curve);
    }

    private static bool IsTight(Stroke stroke, int primitive, int minRadiusMm)
    {
        var (start, end, sagitta) = ArcAt(stroke, primitive);

        return !ArcRadius.IsAtLeast(start, end, sagitta, minRadiusMm);
    }

    private static IEnumerable<int> ArcsOf(Stroke stroke) =>
        Enumerable.Range(0, stroke.Primitives.Length).Where(i => stroke.Primitives[i].SagittaMm != 0);

    private static (Mm2 Start, Mm2 End, int SagittaMm) ArcAt(Stroke stroke, int i) =>
        (stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm);

    // Rule 3c, against every click of the stroke.
    private static bool IsNearAny(Node node, List<Node> clicks, Int128 spacingSquared) =>
        clicks.Exists(click => DistanceSquared(click.Position, node.Position) < spacingSquared);

    private static bool IsLower(Mm2 position, Mm2 other) => (position.X, position.Z).CompareTo((other.X, other.Z)) < 0;

    private static Int128 DistanceSquared(Mm2 a, Mm2 b)
    {
        Int128 dx = (long)b.X - a.X;
        Int128 dz = (long)b.Z - a.Z;

        return (dx * dx) + (dz * dz);
    }

    // A place on the stroke: its point i is the ordinal 2i, the middle of its primitive i the ordinal 2i + 1, so that
    // ordinals follow the way.
    private readonly record struct Node(int Ordinal, Mm2 Position, bool IsClick)
    {
        public static Node AtPoint(int index, Mm2 position) => new(2 * index, position, false);

        public static Node ClickAt(int index, Mm2 position) => new(2 * index, position, true);

        public static Node InMiddleOf(int primitive, Mm2 middle) => new((2 * primitive) + 1, middle, false);
    }

    // The sections being cut, each starting where the one before ends.
    private sealed class Sections(StrokePoint start)
    {
        private readonly List<StrokePoint> _points = [start];
        private readonly List<Primitive> _primitives = [];

        public List<Stroke> All { get; } = [];

        public void Add(Primitive primitive, StrokePoint end)
        {
            _primitives.Add(primitive);
            _points.Add(end);
        }

        public void Close()
        {
            if (_primitives.Count == 0)
            {
                return;
            }

            All.Add(new Stroke(_points.ToArray(), _primitives.ToArray()));
            var last = _points[^1];
            _points.Clear();
            _points.Add(last);
            _primitives.Clear();
        }
    }
}
