using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>What the click on the point the magnet resolved will join (rule 11, "announcement before the click").</summary>
public enum MagnetJoin
{
    TJunction,
    Crossing,
    NodeJoin,
    Extend,
    CloseRing,
    CannotJoin,
    ZoomInToJoin,
}

/// <summary>The limits of a junction and the width of the road being drawn, as the evaluator takes them.</summary>
public sealed record MagnetJoinRules(JunctionLimits Limits, int WidthMm);

/// <summary>
/// The announcement next to the point the magnet stuck to (story 044): the join the click makes, the key of its text and,
/// when it cannot join, the key of why. The kind is also the icon: the view gives each kind its own (story 045).
/// </summary>
/// <remarks>
/// The causes are those of <see cref="JunctionLimits"/>, the function the evaluator checks a junction with; the evaluator
/// still decides the class of the plan (its answer comes with the preview). The new branch is the straight line from the
/// last point of the stroke in progress to the resolved point.
/// </remarks>
/// <param name="BranchesBefore">The branches the joined point has before the click; a section counts as two.</param>
/// <param name="BranchesAfter">The branches it has after the click.</param>
public sealed record MagnetAnnouncement(MagnetJoin Join, TextKey Text, TextKey? Reason, int BranchesBefore, int BranchesAfter)
{
    private static readonly Dictionary<MagnetJoin, TextKey> Texts = new()
    {
        [MagnetJoin.TJunction] = new("tools.snap.t_junction"),
        [MagnetJoin.Crossing] = new("tools.snap.crossing"),
        [MagnetJoin.NodeJoin] = new("tools.snap.node_join"),
        [MagnetJoin.Extend] = new("tools.snap.extend"),
        [MagnetJoin.CloseRing] = new("tools.snap.close_ring"),
        [MagnetJoin.CannotJoin] = new("tools.snap.cannot_join"),
        [MagnetJoin.ZoomInToJoin] = new("tools.snap.zoom_in_to_join"),
    };

    /// <summary>The values of <see cref="Text"/>: the branches before and after for a join to a node.</summary>
    public TextArguments Arguments => Join == MagnetJoin.NodeJoin
        ? TextArguments.Of(("before", BranchesBefore), ("after", BranchesAfter))
        : default;

    /// <summary>The announcement for the resolved point and the stroke in progress; null when it joins nothing.</summary>
    /// <param name="network">The network of the last publication the view took; null before the first.</param>
    /// <param name="withTheClick">
    /// The plan as the click on <paramref name="result"/> would leave it, fitted as the evaluator reads it (the plan of
    /// the ghost, story 046b); null when there is none.
    /// </param>
    /// <param name="added">
    /// What the click adds, whose axis is the one that may cross (story 051c); null for the straight line from the last
    /// point of the stroke in progress.
    /// </param>
    public static MagnetAnnouncement? Of(
        MagnetResult result, ToolPlan plan, PublishedRoadNetwork? network, MagnetJoinRules rules,
        RoadPlan? withTheClick = null, PlanStroke? added = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(rules);
        if (result.MustComeCloser)
        {
            return Plain(MagnetJoin.ZoomInToJoin, 0, 0);
        }

        if (JoinSite.Of(result, plan, network, rules.WidthMm) is not { } drawn)
        {
            return null;
        }

        var from = plan.CurrentPlanStroke is { } current && current.Points[^1] != result.Point ? current.Points[^1] : (Mm2?)null;
        var fitted = FittedPlan.Of(withTheClick, plan, result.Point);
        var site = fitted?.Site(drawn, result) ?? drawn;
        var (before, after) = (site.Branches.Length, site.Branches.Length + 1);
        if (CauseOf(site, result.Point, AddedBranch(from, site, fitted, rules.WidthMm), rules) is { } reason)
        {
            return new(MagnetJoin.CannotJoin, Texts[MagnetJoin.CannotJoin], ReasonKey(reason), before, after);
        }

        var crosses = from is { } start && Crosses(start, result.Point, added, plan, network);
        return Plain(crosses ? MagnetJoin.Crossing : site.Join, before, after);
    }

    private static bool Crosses(Mm2 start, Mm2 end, PlanStroke? added, ToolPlan plan, PublishedRoadNetwork? network) =>
        SpanCrosses.AnyOf(added is null ? [start, end] : SpanCrosses.AxisOf(added), plan, network);

    private static MagnetAnnouncement Plain(MagnetJoin join, int before, int after) => new(join, Texts[join], null, before, after);

    // The new road from the point: over the fitted side the click ends, or the straight line back to the last point
    // of the stroke in progress without the plan of the ghost; none without a stroke in progress.
    private static JunctionBranch? AddedBranch(Mm2? from, JoinSite site, FittedPlan? fitted, int widthMm) =>
        from is { } start
            ? fitted?.NewBranch(site.Branches.Length) ?? new JunctionBranch(site.Branches.Length, start, widthMm)
            : null;

    // The texts of the reasons are those of the evaluator's codes (story 018a-4).
    private static TextKey ReasonKey(string code) => new($"tools.reason.{code}");

    private static string? CauseOf(JoinSite site, Mm2 point, JunctionBranch? added, MagnetJoinRules rules)
    {
        if (site.RepeatsTheFirstSpan)
        {
            return RoadPlanReasons.MinRing;
        }

        if (rules.Limits.CheckBranchCount(site.Branches.Length + 1) is { } branches)
        {
            return branches.Reason;
        }

        if (added is not { } branch)
        {
            return null;
        }

        JunctionBranch[] all = [.. site.Branches, branch];
        return rules.Limits.CheckAngles(point, all)?.Reason;
    }
}

/// <summary>Where the resolved point joins and the branches it has there before the click.</summary>
/// <param name="RepeatsTheFirstSpan">Closing the ring would walk back the first span: a ring of two nodes.</param>
internal sealed record JoinSite(MagnetJoin Join, JunctionBranch[] Branches, bool RepeatsTheFirstSpan = false)
{
    public static JoinSite? Of(MagnetResult result, ToolPlan plan, PublishedRoadNetwork? network, int widthMm) =>
        result.Target switch
        {
            MagnetTarget.Node when network is not null => AtANode(network, result.Anchor.EntityId),
            MagnetTarget.Section when network is not null => new(
                MagnetJoin.TJunction, AlongTheNetwork(network, result.Anchor.EntityId, result.Point)),
            MagnetTarget.PlanPoint => AtAPointOfThePlan(result, plan, widthMm),
            MagnetTarget.PlanSpan when (result.Stroke ?? plan.CurrentPlanStroke) is { } stroke => new(
                MagnetJoin.TJunction, Along(SpanCrosses.AxisOf(stroke), result.Point, widthMm, NoStops)),
            _ => null,
        };

    private static JoinSite AtANode(PublishedRoadNetwork network, long node)
    {
        var at = network.Node(node).Position;
        var branches = new List<JunctionBranch>();
        foreach (var section in network.SectionsNear(at, at).Select(network.Section))
        {
            var (axis, stops) = (network.Axis(section.Id).ToArray(), network.Stops(section.Id));
            if (section.Start == node)
            {
                branches.Add(AxisBranch.Of(branches.Count, axis, section.WidthMm, stops));
            }

            if (section.End == node)
            {
                branches.Add(AxisBranch.Of(branches.Count, [.. axis.Reverse()], section.WidthMm, stops));
            }
        }

        return new(branches.Count == 1 ? MagnetJoin.Extend : MagnetJoin.NodeJoin, [.. branches]);
    }

    private static JoinSite? AtAPointOfThePlan(MagnetResult result, ToolPlan plan, int widthMm)
    {
        if ((result.Stroke ?? plan.CurrentPlanStroke) is not { } stroke)
        {
            return null;
        }

        var (i, points) = (result.PointIndex, stroke.Points);
        var branches = new List<JunctionBranch>();
        if (i > 0)
        {
            branches.Add(new(branches.Count, points[i - 1], widthMm, -stroke.Spans[i - 1].Primitive.SagittaMm));
        }

        if (i + 1 < points.Count)
        {
            branches.Add(new(branches.Count, points[i + 1], widthMm, stroke.Spans[i].Primitive.SagittaMm));
        }

        if (result.Stroke is null && i == 0)
        {
            return new(MagnetJoin.CloseRing, [.. branches], RepeatsTheFirstSpan: points[^1] == points[1]);
        }

        return new(branches.Count == 1 ? MagnetJoin.Extend : MagnetJoin.NodeJoin, [.. branches]);
    }

    private static JunctionBranch[] AlongTheNetwork(PublishedRoadNetwork network, long section, Mm2 foot) =>
        Along(network.Axis(section), foot, network.Section(section).WidthMm, network.Stops(section));

    // The two halves of the axis at the foot, each from the foot on: towards the start and towards the end. Each
    // leaves the foot along its tangent and stops at the points of the stroke, as the evaluator reads a branch
    // (AxisBranch, previa r572 M1 and M2).
    public static JunctionBranch[] Along(ReadOnlyMemory<Mm2> polyline, Mm2 foot, int widthMm, IReadOnlySet<Mm2> stops)
    {
        var segment = ClosestSegment(polyline, foot);
        Mm2[][] halves = [FromThe(foot, polyline[..(segment + 1)].ToArray().Reverse()), FromThe(foot, polyline[(segment + 1)..].ToArray())];
        return [.. halves.Where(half => half.Length > 1).Select((half, i) => AxisBranch.Of(i, half, widthMm, stops))];
    }

    private static Mm2[] FromThe(Mm2 foot, IEnumerable<Mm2> onwards) => [foot, .. onwards.SkipWhile(vertex => vertex == foot)];

    // The stroke of the plan before it is fitted has no points of its own to stop at: its branch ends only where
    // the vertices leave its arc, until the ghost gives the announcement the fitted stroke (story 046).
    private static readonly HashSet<Mm2> NoStops = [];

    // Each chord on its own, sliced without a copy, so the one that holds the foot is known.
    private static int ClosestSegment(ReadOnlyMemory<Mm2> axis, Mm2 foot)
    {
        var (best, bestSquared) = (0, long.MaxValue);
        for (var i = 0; i + 1 < axis.Length; i++)
        {
            var candidate = new AxisCandidate(i, axis.Slice(i, 2));
            if (AxisQueries.ClosestPointOnAxis(foot, [candidate], int.MaxValue) is { } point && point.SquaredDistanceMm2 < bestSquared)
            {
                (best, bestSquared) = (i, point.SquaredDistanceMm2);
            }
        }

        return best;
    }
}

/// <summary>Whether the new road crosses a section of the network or a span of the plan away from their ends.</summary>
internal static class SpanCrosses
{
    /// <param name="added">The axis of the new road: its two ends for a line.</param>
    public static bool AnyOf(Mm2[] added, ToolPlan plan, PublishedRoadNetwork? network)
    {
        var strokes = plan.CurrentPlanStroke is { } current ? plan.Strokes.Append(current) : plan.Strokes;
        if (strokes.Any(stroke => Crosses(added, AxisOf(stroke))))
        {
            return true;
        }

        var min = new Mm2(added.Min(vertex => vertex.X), added.Min(vertex => vertex.Z));
        var max = new Mm2(added.Max(vertex => vertex.X), added.Max(vertex => vertex.Z));
        return network is not null && network.SectionsNear(min, max).Any(id => Crosses(added, network.Axis(id).Span));
    }

    /// <summary>The axis of a stroke of the plan sampled as the evaluator samples its arcs.</summary>
    public static Mm2[] AxisOf(PlanStroke stroke)
    {
        var axis = new List<Mm2> { stroke.Points[0] };
        for (var i = 0; i < stroke.Spans.Count; i++)
        {
            var (start, end, sagitta) = (stroke.Points[i], stroke.Points[i + 1], stroke.Spans[i].Primitive.SagittaMm);
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
            ArcSampling.WriteVertices(start, end, sagitta, vertices);
            axis.AddRange(vertices.Skip(1));
        }

        return [.. axis];
    }

    private static bool Crosses(Mm2[] added, ReadOnlySpan<Mm2> axis)
    {
        for (var i = 0; i + 1 < added.Length; i++)
        {
            var (from, to) = (added[i], added[i + 1]);
            var (first, last) = (i == 0, i + 2 == added.Length);
            for (var j = 0; j + 1 < axis.Length; j++)
            {
                var (a, b) = (axis[j], axis[j + 1]);
                if (Crosses(from, to, a, b) && !(first && Touches(from, a, b)) && !(last && Touches(to, a, b)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Each strictly on the two sides of the other.
    private static bool Crosses(Mm2 from, Mm2 to, Mm2 a, Mm2 b) =>
        Predicates.Orientation(from, to, a) * Predicates.Orientation(from, to, b) < 0
        && Predicates.Orientation(a, b, from) * Predicates.Orientation(a, b, to) < 0;

    // An end of the new road on the chord, as a span that leaves a point or a junction in T: touching, not crossing.
    // A foot is rounded to the millimetre and may fall just past the axis, up to a diagonal of the grid once the
    // distance to it is rounded again.
    private static bool Touches(Mm2 end, Mm2 a, Mm2 b) =>
        AxisQueries.ClosestPointOnAxis(end, [new AxisCandidate(0, new[] { a, b })], int.MaxValue) is { } foot
        && foot.SquaredDistanceMm2 <= GridDiagonalSquaredMm2;

    // A technical value of the millimetre grid, not of the design.
    private const long GridDiagonalSquaredMm2 = 2;
}
