using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>The smallest box of the map that holds an axis, to leave out what cannot meet it. Its sides are part of it.</summary>
internal readonly record struct AxisBox(int MinX, int MinZ, int MaxX, int MaxZ)
{
    public static AxisBox Of(ReadOnlySpan<Mm2> axis)
    {
        var box = Of(axis[0], axis[^1]);
        foreach (var vertex in axis)
        {
            box = new(
                Math.Min(box.MinX, vertex.X), Math.Min(box.MinZ, vertex.Z), Math.Max(box.MaxX, vertex.X), Math.Max(box.MaxZ, vertex.Z));
        }

        return box;
    }

    public static AxisBox Of(Mm2 from, Mm2 to) =>
        new(Math.Min(from.X, to.X), Math.Min(from.Z, to.Z), Math.Max(from.X, to.X), Math.Max(from.Z, to.Z));

    public bool Meets(AxisBox other) =>
        MinX <= other.MaxX && other.MinX <= MaxX && MinZ <= other.MaxZ && other.MinZ <= MaxZ;

    public bool IsWithin(Mm2 point, int distanceMm) =>
        point.X >= (long)MinX - distanceMm && point.X <= (long)MaxX + distanceMm
        && point.Z >= (long)MinZ - distanceMm && point.Z <= (long)MaxZ + distanceMm;
}

/// <summary>The sampled axis of every section of a plan and its box, made once for all its sections.</summary>
internal readonly record struct SampledPlan(Mm2[][] Axes, AxisBox[] Boxes)
{
    public static SampledPlan Of(Mm2[][] axes) => new(axes, [.. axes.Select(axis => AxisBox.Of(axis))]);
}

/// <summary>A plan section and what it is resolved against: the network, the rules and the other sections of the plan.</summary>
internal sealed class SectionContext
{
    /// <param name="sampled">Every section of the plan sampled, this one at <paramref name="index"/>.</param>
    public SectionContext(IRoadNetworkReader roads, IRoadRulesReader rules, RoadPlan plan, SampledPlan sampled, int index)
    {
        Roads = roads;
        Rules = rules;
        Plan = plan;
        PlanAxes = sampled.Axes;
        PlanBoxes = sampled.Boxes;
        Index = index;
        Section = plan.Sections[index];
        Axis = sampled.Axes[index];
        SpacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        Near = RoadPlanTopology.Near(roads, rules, Axis, Section.WidthMm);
        OnItsLevel = [.. Near.Where(near => !FootbridgePlan.AreOnTwoLevels(rules, Section.TypeId, near.Section.TypeId))];
    }

    public IRoadNetworkReader Roads { get; }

    public IRoadRulesReader Rules { get; }

    public RoadPlan Plan { get; }

    /// <summary>The sampled axes of every section of the plan.</summary>
    public Mm2[][] PlanAxes { get; }

    /// <summary>The box of each of <see cref="PlanAxes"/>.</summary>
    public AxisBox[] PlanBoxes { get; }

    /// <summary>The index of this section in the plan.</summary>
    public int Index { get; }

    public RoadPlanSection Section { get; }

    /// <summary>The sampled axis of this section.</summary>
    public Mm2[] Axis { get; }

    public long SpacingSquared { get; }

    /// <summary>The existing sections near this one.</summary>
    public List<NearSection> Near { get; }

    /// <summary>The existing sections near this one that are on its level: no footbridge over a road.</summary>
    public List<NearSection> OnItsLevel { get; }

    // A junction on a section closer than the spacing to one of its nodes is made at that node (rule 1).
    public RoadStop OnSectionOrNode(NearSection near, Mm2 at)
    {
        var start = Roads.Node(near.Section.Start);
        var end = Roads.Node(near.Section.End);
        var toStart = RoadPlanTopology.SquaredDistance(at, start.Position);
        var toEnd = RoadPlanTopology.SquaredDistance(at, end.Position);
        if (Math.Min(toStart, toEnd) < SpacingSquared)
        {
            return Existing(toEnd < toStart ? end : start, isJoinedNearby: true);
        }

        return new(RoadStopKind.OnSection, at, near.Section.Id.Value, HeightAt(near, at, start, end), false);
    }

    public static RoadStop Existing(RoadNode node, bool isJoinedNearby) =>
        new(RoadStopKind.ExistingNode, node.Position, node.Id.Value, node.HeightTenthMm, isJoinedNearby);

    // [PREGUNTA: aplicada la recomendada] Along the axis, between the heights of the two nodes of the section:
    // the profile of a section that follows the terrain belongs to stories 006 and 007.
    private static int HeightAt(NearSection near, Mm2 at, RoadNode start, RoadNode end)
    {
        var along = RoadPlanTopology.ClosestOn(near.Axis, at).LengthAlongMm;
        // Walked, as the split measures it (SplitSectionHandler): its end may lie where it passed before.
        var length = AxisWalk.LengthOf(near.Axis.Span);
        var rise = Exact.Rounded((Int128)((long)end.HeightTenthMm - start.HeightTenthMm) * along, length);

        return Exact.ToGrid(start.HeightTenthMm + rise);
    }
}

/// <summary>The road an end is anchored to, as the network has it now, and the foot of the end on it.</summary>
internal readonly record struct AnchoredRoad(NearSection Road, Mm2 Foot)
{
    // Technical, not of design: the foot and the cuts of a road are rounded to the millimetre, so the axis of a part
    // is up to 1 mm off that of the road for each time it was cut. Far below the spacing between two nodes.
    private const int RoundingMm = 5;

    /// <summary>
    /// The section named by the anchor or, if it was split since, the live part of its road that holds the point:
    /// the closest one and, of two as close, the one of lower id. None if no live section holds it. The foot stays
    /// the one on the section the player saw.
    /// </summary>
    public static AnchoredRoad? Of(IRoadNetworkReader roads, StrokePoint point)
    {
        var id = new RoadSectionId(point.Anchor.EntityId);
        var named = new NearSection(roads.Section(id), roads.Axis(id));
        var foot = RoadPlanTopology.ClosestOn(named.Axis, point.Position).Position;
        var state = named.Section.Condition.State;
        if (!RoadSectionTransitions.IsFinal(state))
        {
            return new(named, foot);
        }

        return state == RoadSectionState.Split && PartWith(roads, named.Section.Road, foot) is { } part
            ? new(part, foot)
            : null;
    }

    private static NearSection? PartWith(IRoadNetworkReader roads, RoadId road, Mm2 foot)
    {
        var parts = roads
            .SectionsNear(new(foot.X - RoundingMm, foot.Z - RoundingMm), new(foot.X + RoundingMm, foot.Z + RoundingMm))
            .Where(id => roads.Section(id).Road == road)
            .Select(id => new AxisCandidate(id.Value, roads.Axis(id)))
            .ToArray();

        return AxisQueries.ClosestPointOnAxis(foot, parts, RoundingMm) is { } closest
            ? new(roads.Section(new(closest.SegmentId)), roads.Axis(new(closest.SegmentId)))
            : null;
    }
}

/// <summary>A section of the plan that an end touches, and the foot of the end on its axis.</summary>
internal readonly record struct PlanFoot(int Section, Mm2 Foot);

/// <summary>What one end of a plan section asks for, before the ends that join each other agree (PlanEndGroups).</summary>
/// <param name="Point">The point as drawn.</param>
/// <param name="Network">Where the network puts the end: its anchor, its axis or contact with it.</param>
/// <param name="JoinedEnd">The end of another section it joins (PlanEndGroups.EndIndex).</param>
/// <param name="Interior">The foot it has on another section of the plan, away from the ends of that one.</param>
/// <param name="IsPlanNode">A node of the plan (CA-H079-7b): it stays at its point, and those that join it go there.</param>
internal readonly record struct ProposedEnd(
    StrokePoint Point, RoadStop? Network = null, int? JoinedEnd = null, PlanFoot? Interior = null, bool IsPlanNode = false);

/// <summary>
/// What the two ends of a plan section join: the node or the section they are anchored to, an axis they lie on, a
/// road whose surface they touch, or another section of the plan (rule 11, «Unión de extremos»). It reads the
/// network and the drawn plan, never the other ends, so it is the same whatever the order of the sections.
/// </summary>
internal sealed class SectionEnds
{
    // Technical, not of design: a foot on an oblique road is rounded to the millimetre in x and in z, so two strokes that
    // leave it (the magnet) go on from each other up to that far off the road they cross.
    private const int OnAStreetSquaredMm2 = 2;

    // No less than the root of OnAStreetSquaredMm2.
    private const int OnAStreetMm = 2;

    private readonly SectionContext _section;

    public SectionEnds(SectionContext section)
    {
        _section = section;
        var start = ProposeEnd(isItsEnd: false, startTouch: null);
        Start = start.End;
        End = ProposeEnd(isItsEnd: true, start.Touch).End;
    }

    public int WidthMm => _section.Section.WidthMm;

    public ProposedEnd Start { get; }

    public ProposedEnd End { get; }

    private Proposal ProposeEnd(bool isItsEnd, Touch? startTouch)
    {
        var point = PointAt(_section.Section.Stroke, isItsEnd);

        return point.Anchor.Kind == AnchorKind.None && EndThatGoesOnFrom(point.Position, isItsEnd) is { } next
            ? AtANodeOfThePlan(point, next)
            : Propose(point, startTouch);
    }

    private static StrokePoint PointAt(Stroke stroke, bool isItsEnd) => isItsEnd ? stroke.Points[^1] : stroke.Points[0];

    // Where a stroke is split, at its curves or at a click with no turn, one section goes on smoothly from the other: it
    // is a node of the plan and not the end of a stroke, which «Unión de extremos» would move onto the road it touches.
    // [PREGUNTA: aplicada la recomendada] A stroke that starts exactly where another ends, with no turn, is the same drawing.
    private int? EndThatGoesOnFrom(Mm2 point, bool isItsEnd)
    {
        var sections = _section.Plan.Sections;
        for (var end = 0; end < 2 * sections.Length; end++)
        {
            var (other, isTheOthersEnd) = (sections[end / 2], end == PlanEndGroups.EndIndex(end / 2, isItsEnd: true));
            if (end / 2 != _section.Index
                && PointAt(other.Stroke, isTheOthersEnd).Position == point
                && !FootbridgePlan.AreOnTwoLevels(_section.Rules, _section.Section.TypeId, other.TypeId)
                && SmoothJoin.IsOne(
                    point,
                    (HeadingOf(_section.Section, isItsEnd), HeadingOf(other, isTheOthersEnd)),
                    _section.Rules,
                    _section.Section.TypeId,
                    other.TypeId))
            {
                return end;
            }
        }

        return null;
    }

    private static Mm2 HeadingOf(RoadPlanSection section, bool isItsEnd) => new BranchAxis(
        PointAt(section.Stroke, isItsEnd).Position,
        SmoothJoin.Along(new JunctionBranch(0, default, section.WidthMm), section.Stroke, isItsEnd)).Heading;

    // Exactly on the axis of a road it is their crossing, unless that would move it to a node of the road close by: then
    // it stays, and the spacing rejects it (decision of the user, P3). On another section of the plan, that one passes
    // through it.
    private Proposal AtANodeOfThePlan(StrokePoint point, int next)
    {
        foreach (var near in _section.Near)
        {
            if (RoadPlanTopology.ClosestOn(near.Axis, point.Position).SquaredDistanceMm2 == 0
                && OnTheNetwork(point, near, point.Position) is var on && on.End.Network?.Position == point.Position)
            {
                return on with { End = on.End with { JoinedEnd = next, IsPlanNode = true } };
            }
        }

        return new(new(
            point, JoinedEnd: next, Interior: StreetAt(point.Position, next) is { } street ? new(street, point.Position) : null, IsPlanNode: true));
    }

    // The other section of the plan that passes through a node of it. Most nodes are in the box of none but the two that
    // meet there, whose ends are no street.
    private int? StreetAt(Mm2 node, int next)
    {
        var boxes = _section.PlanBoxes;
        if (!Enumerable.Range(0, boxes.Length).Any(other =>
            other != _section.Index && other != next / 2 && boxes[other].IsWithin(node, OnAStreetMm)))
        {
            return null;
        }

        return RoadPlanEndJoins.OnThePlan(
            _section,
            node,
            (other, foot) => RoadPlanTopology.SquaredDistance(node, foot) <= OnAStreetSquaredMm2 && JoinedEndAt(other, foot) is null)?.Section;
    }

    private Proposal Propose(StrokePoint point, Touch? startTouch)
    {
        switch (point.Anchor.Kind)
        {
            case AnchorKind.Node:
                var node = _section.Roads.Node(new RoadNodeId(point.Anchor.EntityId));
                return new(new(point, SectionContext.Existing(node, isJoinedNearby: false)));
            case AnchorKind.Segment when AnchoredRoad.Of(_section.Roads, point) is { } anchored:
                return OnTheNetwork(point, anchored.Road, anchored.Foot);
        }

        // Without the magnet, or anchored to a road that is gone (the order is then rejected),
        // an end exactly on an axis joins it too (ADR-0016 D10).
        foreach (var near in _section.Near)
        {
            if (RoadPlanTopology.ClosestOn(near.Axis, point.Position).SquaredDistanceMm2 == 0)
            {
                return OnTheNetwork(point, near, point.Position);
            }
        }

        return Touched(point, startTouch);
    }

    // An end whose surface touches another road joins it at its foot (rule 11, «Unión de extremos»; ADR-0016 D10,
    // note of 2026-12-21). [PREGUNTA: aplicada la recomendada] The network before the plan, as the magnet.
    private Proposal Touched(StrokePoint point, Touch? startTouch)
    {
        if (RoadPlanEndJoins.OnTheNetwork(_section.OnItsLevel, point.Position, _section.Section.WidthMm) is { } road
            && !IsAlongTheStart(new(false, road.Road.Section.Id.Value, road.Foot, road.Road.Axis), startTouch))
        {
            return OnTheNetwork(point, road.Road, road.Foot);
        }

        return OnThePlan(point, startTouch);
    }

    // A foot closer than the spacing to a node of the road is made at that node, as an end exactly on its axis
    // (rule 1; CU-21, decision of the user of 2026-12-21).
    private Proposal OnTheNetwork(StrokePoint point, NearSection road, Mm2 foot)
    {
        var stop = _section.OnSectionOrNode(road, foot);

        return new(new(point, stop), new(false, road.Section.Id.Value, foot, road.Axis));
    }

    // The closest section of the plan it touches. At the end of that one, both join, and the end may still lie on
    // the inside of a third one, which the group of joined ends then takes (story 074).
    private Proposal OnThePlan(StrokePoint point, Touch? startTouch)
    {
        if (ClosestOnThePlan(point, startTouch, (_, _) => true) is not { } closest)
        {
            return new(new(point));
        }

        var touch = new Touch(true, closest.Section, closest.Foot, _section.PlanAxes[closest.Section]);
        if (JoinedEndAt(closest.Section, closest.Foot) is not { } joined)
        {
            return new(new(point, Interior: closest), touch);
        }

        var interior = ClosestOnThePlan(point, startTouch, (other, foot) => JoinedEndAt(other, foot) is null);

        return new(new(point, JoinedEnd: joined, Interior: interior), touch);
    }

    private PlanFoot? ClosestOnThePlan(StrokePoint point, Touch? startTouch, Func<int, Mm2, bool> isWanted)
    {
        var axes = _section.PlanAxes;
        return RoadPlanEndJoins.OnThePlan(_section, point.Position, isWanted) is { } other
            && !IsAlongTheStart(new(true, other.Section, other.Foot, axes[other.Section]), startTouch)
                ? new(other.Section, other.Foot)
                : null;
    }

    // The end of the other section that a foot closer than the spacing to it is made at (rule 1).
    private int? JoinedEndAt(int other, Mm2 foot)
    {
        var points = _section.Plan.Sections[other].Stroke.Points;
        var (toStart, toEnd) = (
            RoadPlanTopology.SquaredDistance(foot, points[0].Position), RoadPlanTopology.SquaredDistance(foot, points[^1].Position));

        return Math.Min(toStart, toEnd) < _section.SpacingSquared
            ? PlanEndGroups.EndIndex(other, isItsEnd: toEnd < toStart)
            : null;
    }

    // [PREGUNTA: aplicada la recomendada] A single chord whose two feet lie on one straight chord of the same road
    // runs along it: moving both onto its axis would lay the stroke on the road, reused, instead of rejecting it.
    // Only its start joins, and the junction angle rejects the grazing arrival (CU-21). Across the arc of a curved
    // road, both join (previa r567 M1).
    private bool IsAlongTheStart(Touch touch, Touch? startTouch) =>
        _section.Axis.Length == 2 && startTouch is { } start && (start.OnThePlan, start.Id) == (touch.OnThePlan, touch.Id)
        && AreOnOneChord(touch.Axis, start.Foot, touch.Foot);

    private static bool AreOnOneChord(ReadOnlyMemory<Mm2> axis, Mm2 first, Mm2 second)
    {
        var (ofFirst, ofSecond) = (ClosestChords(axis, first), ClosestChords(axis, second));

        return ofFirst.Intersect(ofSecond).Any();
    }

    // The chords of an axis closest to a point on it: two when it is their shared vertex.
    private static List<int> ClosestChords(ReadOnlyMemory<Mm2> axis, Mm2 point)
    {
        var distances = new long[axis.Length - 1];
        for (var i = 0; i < distances.Length; i++)
        {
            distances[i] = RoadPlanTopology.ClosestOn(axis.Slice(i, 2), point).SquaredDistanceMm2;
        }

        var closest = distances.Min();

        return [.. Enumerable.Range(0, distances.Length).Where(i => distances[i] == closest)];
    }

    /// <summary>A road an end touches or lies on, with the foot of the end on its axis.</summary>
    private readonly record struct Touch(bool OnThePlan, long Id, Mm2 Foot, ReadOnlyMemory<Mm2> Axis);

    private readonly record struct Proposal(ProposedEnd End, Touch? Touch = null);
}
