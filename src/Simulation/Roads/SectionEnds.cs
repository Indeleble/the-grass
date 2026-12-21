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

    public bool IsCloseToAny(Mm2 point, IEnumerable<Mm2> nodes) =>
        nodes.Any(node => RoadPlanTopology.SquaredDistance(point, node) < SpacingSquared);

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

    public SectionEnds(SectionContext section)
    {
        _section = section;
        var points = section.Section.Stroke.Points;
        var (start, startJoin) = Resolve(points[0], roadOfTheStart: null);
        (bool OnThePlan, long Id)? roadOfTheStart = start.Kind == RoadStopKind.OnSection ? (false, start.EntityId)
            : startJoin is { } join ? (true, join.Touched) : null;
        var (end, endJoin) = Resolve(points[^1], roadOfTheStart);
        (Start, End) = (start, end);
        PlanJoins = [.. new[] { startJoin, endJoin }.Where(found => found is not null).Select(found => found!.Value)];
    }

    public RoadStop Start { get; }

    public RoadStop End { get; }

    /// <summary>The ends of this section moved onto other sections of the plan, which pass through them.</summary>
    public IReadOnlyList<PlanEndJoin> PlanJoins { get; }

    private (RoadStop Stop, PlanEndJoin? Join) Resolve(StrokePoint point, (bool OnThePlan, long Id)? roadOfTheStart)
    {
        switch (point.Anchor.Kind)
        {
            case AnchorKind.Node:
                return (SectionContext.Existing(_section.Roads.Node(new RoadNodeId(point.Anchor.EntityId)), isJoinedNearby: false), null);
            case AnchorKind.Segment:
                var id = new RoadSectionId(point.Anchor.EntityId);
                var anchored = new NearSection(_section.Roads.Section(id), _section.Roads.Axis(id));
                return (_section.OnSectionOrNode(anchored, RoadPlanTopology.ClosestOn(anchored.Axis, point.Position).Position), null);
        }

        // Without the magnet, an end exactly on an axis joins it too (ADR-0016 D10).
        foreach (var near in _section.Near)
        {
            if (RoadPlanTopology.ClosestOn(near.Axis, point.Position).SquaredDistanceMm2 == 0)
            {
                return (_section.OnSectionOrNode(near, point.Position), null);
            }
        }

        return Touched(point, roadOfTheStart);
    }

    // An end whose surface touches another road joins it at its foot (rule 11, «Unión de extremos»; ADR-0016 D10,
    // note of 2026-12-21). [PREGUNTA: aplicada la recomendada] The network before the plan, as the magnet.
    // A foot closer than the spacing to a node of that road is left there unjoined, where the spacing rejects it
    // (CU-21: the rule of the node).
    private (RoadStop Stop, PlanEndJoin? Join) Touched(StrokePoint point, (bool OnThePlan, long Id)? roadOfTheStart)
    {
        if (RoadPlanEndJoins.OnTheNetwork(_section.OnItsLevel, point.Position, _section.Section.WidthMm) is { } road
            && IsNotTheRoadOfTheStart((false, road.Road.Section.Id.Value), roadOfTheStart))
        {
            var (start, end) = (_section.Roads.Node(road.Road.Section.Start), _section.Roads.Node(road.Road.Section.End));
            return _section.IsCloseToAny(road.Foot, [start.Position, end.Position])
                ? (NewNode(road.Foot, point), null)
                : (_section.OnSectionOrNode(road.Road, road.Foot), null);
        }

        var axes = _section.PlanAxes;
        if (RoadPlanEndJoins.OnThePlan(_section.Plan, axes, _section.Index, _section.Rules, point.Position) is { } other
            && IsNotTheRoadOfTheStart((true, other.Section), roadOfTheStart))
        {
            var join = _section.IsCloseToAny(other.Foot, [axes[other.Section][0], axes[other.Section][^1]])
                ? (PlanEndJoin?)null
                : new PlanEndJoin(_section.Index, other.Section, other.Foot);
            return (NewNode(other.Foot, point), join);
        }

        return (NewNode(point.Position, point), null);
    }

    // [PREGUNTA: aplicada la recomendada] A single chord whose two ends touch the same road runs along it: moving
    // both onto its axis would lay the stroke on the road, reused, instead of rejecting it. Only its start joins,
    // and the junction angle rejects the grazing arrival (CU-21).
    private bool IsNotTheRoadOfTheStart((bool OnThePlan, long Id) road, (bool OnThePlan, long Id)? roadOfTheStart) =>
        _section.Axis.Length > 2 || roadOfTheStart != road;

    private static RoadStop NewNode(Mm2 at, StrokePoint point) =>
        new(RoadStopKind.NewNode, at, 0, point.HeightTenthMm, false);
}
