using System;
using System.Collections.Generic;
using System.Collections.Immutable;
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
    public static MagnetAnnouncement? Of(
        MagnetResult result, ToolPlan plan, PublishedRoadNetwork? network, MagnetJoinRules rules, RoadPlan? withTheClick = null)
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

        var crosses = from is { } start && SpanCrosses.AnyOf(start, result.Point, plan, network);
        return Plain(crosses ? MagnetJoin.Crossing : site.Join, before, after);
    }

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

/// <summary>
/// The plan as the click leaves it, fitted by the assembler of the tool (the plan of the ghost, story 046b): the
/// strokes of the plan with their bends rounded, as the evaluator reads them, and the section the click ends.
/// </summary>
/// <remarks>
/// The branches of a point of the plan and the new one are read off it with <see cref="AxisBranch"/> and the stops of
/// each stroke, as the evaluator reads a junction (P3 of the previa r570): the stroke as it was drawn has its corners
/// where the fitted one has arcs.
/// </remarks>
internal sealed class FittedPlan(ImmutableArray<RoadPlanSection> placed, RoadPlanSection click, Mm2 point)
{
    /// <summary>Null when the last section is not the one the click on the point ends.</summary>
    public static FittedPlan? Of(RoadPlan? withTheClick, ToolPlan plan, Mm2 point)
    {
        if (withTheClick is null || plan.CurrentPlanStroke is not { } current || withTheClick.Sections.IsEmpty)
        {
            return null;
        }

        // The assembler keeps the points it does not round, so the click ends a side from a point of the stroke.
        var click = withTheClick.Sections[^1];
        var points = click.Stroke.Points;
        return points[^1].Position == point && current.Points.Contains(points[0].Position)
            ? new FittedPlan(withTheClick.Sections[..^1], click, point)
            : null;
    }

    /// <summary>The new road, from the point back along the side the click ends.</summary>
    public JunctionBranch NewBranch(int id)
    {
        var axis = SpanCrosses.AxisOf(click.Stroke);
        Array.Reverse(axis);
        return AxisBranch.Of(id, axis, click.WidthMm, AxisBranch.StopsOf(click.Stroke));
    }

    /// <summary>
    /// The site with its branches read off the fitted plan, for a point or a span of the plan; the site as drawn
    /// otherwise, or where the fitted plan does not have as many branches there (a ring the click closes is one
    /// section with the click).
    /// </summary>
    public JoinSite Site(JoinSite drawn, MagnetResult result)
    {
        var branches = result.Target switch
        {
            MagnetTarget.PlanSpan => AlongTheClosest(result.Stroke),
            MagnetTarget.PlanPoint => AtThePoint(),
            _ => null,
        };
        return branches is not null && branches.Length == drawn.Branches.Length ? drawn with { Branches = branches } : drawn;
    }

    // The two halves of the fitted section of the stroke the magnet stuck to that is nearest the foot, within half
    // its width: a foot further off its fitted axis is not on that road. The stroke in progress (no stroke) is one
    // section with the click when it has no anchors on its way, so it is read as drawn (previa r590 M1).
    private JunctionBranch[]? AlongTheClosest(PlanStroke? stroke)
    {
        var (closest, axis, bestSquared) = (-1, Array.Empty<Mm2>(), long.MaxValue);
        for (var i = 0; stroke is not null && i < placed.Length; i++)
        {
            if (!IsASideOf(placed[i].Stroke, stroke))
            {
                continue;
            }

            var candidate = SpanCrosses.AxisOf(placed[i].Stroke);
            if (AxisQueries.ClosestPointOnAxis(point, [new AxisCandidate(i, candidate)], placed[i].WidthMm / 2) is { } near
                && near.SquaredDistanceMm2 < bestSquared)
            {
                (closest, axis, bestSquared) = (i, candidate, near.SquaredDistanceMm2);
            }
        }

        return closest < 0
            ? null
            : JoinSite.Along(axis, point, placed[closest].WidthMm, AxisBranch.StopsOf(placed[closest].Stroke));
    }

    // Each fitted section that ends at the point gives a branch, and one that passes through a point of its stroke
    // there gives its two halves.
    private JunctionBranch[] AtThePoint()
    {
        var branches = new List<JunctionBranch>();
        foreach (var section in placed)
        {
            var (axis, stops, width) = (SpanCrosses.AxisOf(section.Stroke), AxisBranch.StopsOf(section.Stroke), section.WidthMm);
            if (axis[0] == point)
            {
                branches.Add(AxisBranch.Of(branches.Count, axis, width, stops));
            }
            else if (axis[^1] == point)
            {
                branches.Add(AxisBranch.Of(branches.Count, [.. axis.Reverse()], width, stops));
            }
            else if (IsAPointOf(section.Stroke))
            {
                branches.AddRange(JoinSite.Along(axis, point, width, stops).Select(half => half with { SegmentId = branches.Count }));
            }
        }

        return [.. branches];
    }

    // The assembler keeps the points it does not round and ends each side at a point of the stroke.
    private static bool IsASideOf(Stroke section, PlanStroke stroke) =>
        stroke.Points.Contains(section.Points[0].Position) && stroke.Points.Contains(section.Points[^1].Position);

    private bool IsAPointOf(Stroke stroke)
    {
        foreach (var strokePoint in stroke.Points)
        {
            if (strokePoint.Position == point)
            {
                return true;
            }
        }

        return false;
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

/// <summary>Whether the new span crosses a section of the network or a span of the plan away from their ends.</summary>
internal static class SpanCrosses
{
    public static bool AnyOf(Mm2 from, Mm2 to, ToolPlan plan, PublishedRoadNetwork? network)
    {
        var strokes = plan.CurrentPlanStroke is { } current ? plan.Strokes.Append(current) : plan.Strokes;
        if (strokes.Any(stroke => Crosses(from, to, AxisOf(stroke))))
        {
            return true;
        }

        var (min, max) = (new Mm2(Math.Min(from.X, to.X), Math.Min(from.Z, to.Z)), new Mm2(Math.Max(from.X, to.X), Math.Max(from.Z, to.Z)));
        return network is not null && network.SectionsNear(min, max).Any(id => Crosses(from, to, network.Axis(id).Span));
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

    /// <summary>The axis of a fitted stroke as the network samples it (ADR-0016 D3), as the evaluator reads it.</summary>
    public static Mm2[] AxisOf(Stroke stroke)
    {
        var points = stroke.Points;
        var primitives = stroke.Primitives;
        var axis = new List<Mm2> { points[0].Position };
        for (var i = 0; i < primitives.Length; i++)
        {
            var (start, end, sagitta) = (points[i].Position, points[i + 1].Position, primitives[i].SagittaMm);
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
            ArcSampling.WriteVertices(start, end, sagitta, vertices);
            axis.AddRange(vertices.Skip(1));
        }

        return [.. axis];
    }

    // Each strictly on the two sides of the other: touching at an end, as a span that leaves a point, is no crossing.
    private static bool Crosses(Mm2 from, Mm2 to, ReadOnlySpan<Mm2> axis)
    {
        for (var i = 0; i + 1 < axis.Length; i++)
        {
            var (a, b) = (axis[i], axis[i + 1]);
            if (Predicates.Orientation(from, to, a) * Predicates.Orientation(from, to, b) < 0
                && Predicates.Orientation(a, b, from) * Predicates.Orientation(a, b, to) < 0)
            {
                return true;
            }
        }

        return false;
    }
}
