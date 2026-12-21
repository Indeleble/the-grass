using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>A plan section and what it is resolved against: the network, the rules and the other sections of the plan.</summary>
internal sealed class SectionContext
{
    /// <param name="planAxes">The sampled axes of every section of the plan, this one at <paramref name="index"/>.</param>
    public SectionContext(IRoadNetworkReader roads, IRoadRulesReader rules, RoadPlan plan, Mm2[][] planAxes, int index)
    {
        Roads = roads;
        Rules = rules;
        Plan = plan;
        PlanAxes = planAxes;
        Index = index;
        Section = plan.Sections[index];
        Axis = planAxes[index];
        SpacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
        Near = RoadPlanTopology.Near(roads, rules, Axis, Section.WidthMm);
        OnItsLevel = [.. Near.Where(near => !FootbridgePlan.AreOnTwoLevels(rules, Section.TypeId, near.Section.TypeId))];
    }

    public IRoadNetworkReader Roads { get; }

    public IRoadRulesReader Rules { get; }

    public RoadPlan Plan { get; }

    /// <summary>The sampled axes of every section of the plan.</summary>
    public Mm2[][] PlanAxes { get; }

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

/// <summary>
/// Where the two ends of a plan section go: onto the node or the section it is anchored to, onto an axis it lies
/// on, or onto a road whose surface it touches (rule 11, «Unión de extremos»).
/// </summary>
internal sealed class SectionEnds
{
    private readonly SectionContext _section;
    private readonly bool _withThePlan;

    public SectionEnds(SectionContext section)
        : this(section, withThePlan: true)
    {
    }

    // Without the plan, an end is resolved only by the rules that do not depend on the other sections: anchor,
    // axis of the network and contact with it. They are the same whatever the order of the sections.
    private SectionEnds(SectionContext section, bool withThePlan)
    {
        _section = section;
        _withThePlan = withThePlan;
        var points = section.Section.Stroke.Points;
        var start = Resolve(points[0], startTouch: null);
        var end = Resolve(points[^1], start.Touch);
        (Start, End) = (start.Stop, end.Stop);
        PlanJoins = [.. new[] { start.Join, end.Join }.Where(join => join is not null).Select(join => join!.Value)];
    }

    public RoadStop Start { get; }

    public RoadStop End { get; }

    /// <summary>The ends of this section moved onto other sections of the plan, which pass through them.</summary>
    public IReadOnlyList<PlanEndJoin> PlanJoins { get; }

    private ResolvedEnd Resolve(StrokePoint point, Touch? startTouch)
    {
        switch (point.Anchor.Kind)
        {
            case AnchorKind.Node:
                return new(SectionContext.Existing(_section.Roads.Node(new RoadNodeId(point.Anchor.EntityId)), isJoinedNearby: false));
            case AnchorKind.Segment:
                var id = new RoadSectionId(point.Anchor.EntityId);
                var anchored = new NearSection(_section.Roads.Section(id), _section.Roads.Axis(id));
                return OnTheNetwork(anchored, RoadPlanTopology.ClosestOn(anchored.Axis, point.Position).Position);
        }

        // Without the magnet, an end exactly on an axis joins it too (ADR-0016 D10).
        foreach (var near in _section.Near)
        {
            if (RoadPlanTopology.ClosestOn(near.Axis, point.Position).SquaredDistanceMm2 == 0)
            {
                return OnTheNetwork(near, point.Position);
            }
        }

        return Touched(point, startTouch);
    }

    // An end whose surface touches another road joins it at its foot (rule 11, «Unión de extremos»; ADR-0016 D10,
    // note of 2026-12-21). [PREGUNTA: aplicada la recomendada] The network before the plan, as the magnet.
    private ResolvedEnd Touched(StrokePoint point, Touch? startTouch)
    {
        if (RoadPlanEndJoins.OnTheNetwork(_section.OnItsLevel, point.Position, _section.Section.WidthMm) is { } road
            && !IsAlongTheStart(new(false, road.Road.Section.Id.Value, road.Foot, road.Road.Axis), startTouch))
        {
            return OnTheNetwork(road.Road, road.Foot);
        }

        var axes = _section.PlanAxes;
        if (_withThePlan && RoadPlanEndJoins.OnThePlan(_section.Plan, axes, _section.Index, _section.Rules, point.Position) is { } other
            && !IsAlongTheStart(new(true, other.Section, other.Foot, axes[other.Section]), startTouch))
        {
            return OnThePlan(other.Section, other.Foot, point);
        }

        return new(NewNode(point.Position, point));
    }

    // A foot closer than the spacing to a node of the road is made at that node, as an end exactly on its axis
    // (rule 1; CU-21, decision of the user of 2026-12-21).
    private ResolvedEnd OnTheNetwork(NearSection road, Mm2 foot)
    {
        var stop = _section.OnSectionOrNode(road, foot);

        return new(stop, Touch: new(false, road.Section.Id.Value, foot, road.Axis));
    }

    // The same on a section of the plan: at its end, the node both share; elsewhere a new node it passes through.
    private ResolvedEnd OnThePlan(int other, Mm2 foot, StrokePoint point)
    {
        var points = _section.Plan.Sections[other].Stroke.Points;
        var (toStart, toEnd) = (
            RoadPlanTopology.SquaredDistance(foot, points[0].Position), RoadPlanTopology.SquaredDistance(foot, points[^1].Position));
        var touch = new Touch(true, other, foot, _section.PlanAxes[other]);
        if (Math.Min(toStart, toEnd) < _section.SpacingSquared)
        {
            return new(EndOf(other, isItsEnd: toEnd < toStart), Touch: touch);
        }

        return new(NewNode(foot, point), new PlanEndJoin(_section.Index, other, foot), touch);
    }

    // [PREGUNTA: aplicada la recomendada] An end of another section of the plan is where that section puts it on
    // the network (anchor, axis or contact: previa r567 m4); any other is a new node where it was drawn.
    private RoadStop EndOf(int other, bool isItsEnd)
    {
        var context = new SectionContext(_section.Roads, _section.Rules, _section.Plan, _section.PlanAxes, other);
        var ends = new SectionEnds(context, withThePlan: false);

        return isItsEnd ? ends.End : ends.Start;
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

    private static RoadStop NewNode(Mm2 at, StrokePoint point) =>
        new(RoadStopKind.NewNode, at, 0, point.HeightTenthMm, false);

    /// <summary>A road an end touches or lies on, with the foot of the end on its axis.</summary>
    private readonly record struct Touch(bool OnThePlan, long Id, Mm2 Foot, ReadOnlyMemory<Mm2> Axis);

    private readonly record struct ResolvedEnd(RoadStop Stop, PlanEndJoin? Join = null, Touch? Touch = null);
}
