using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>The mark of one stroke of the plan: its class and the keys of its texts, from all its sections.</summary>
internal static class PlanMarkBuilder
{
    private static readonly TextKey UnknownReasonKey = new("tools.reason.unknown");
    private static readonly TextKey AccessOffGroundKey = new("tools.reason.access_off_ground");

    private static readonly Dictionary<PlanMarkClass, TextKey> ClassKeys = new()
    {
        [PlanMarkClass.Buildable] = new("tools.class.buildable"),
        [PlanMarkClass.Adjusted] = new("tools.class.adjusted"),
        [PlanMarkClass.NotBuildable] = new("tools.class.not_buildable"),
    };

    private static readonly Dictionary<string, TextKey> ReasonKeys = new()
    {
        [RoadPlanReasons.NodeSpacing] = new("tools.reason.node_spacing"),
        [RoadPlanReasons.MinRing] = new("tools.reason.min_ring"),
        [RoadPlanReasons.Overlap] = new("tools.reason.overlap"),
        [RoadPlanReasons.SelfOverlap] = new("tools.reason.self_overlap"),
        [RoadPlanReasons.JunctionAngle] = new("tools.reason.junction_angle"),
        [RoadPlanReasons.JunctionBranches] = new("tools.reason.junction_branches"),
        [RoadPlanReasons.SlopeTooSteep] = new("tools.reason.slope_too_steep"),
        [RoadPlanReasons.RampTooSteep] = new("tools.reason.ramp_too_steep"),
        [RoadPlanReasons.AccessTooShort] = new("tools.reason.access_too_short"),
        [RoadPlanReasons.TerrainAdjustment] = new("tools.reason.terrain_adjustment"),
        [RoadPlanReasons.MinRadius] = new("tools.reason.min_radius"),
        [RoadPlanReasons.EarthworksRejected] = new("tools.reason.earthworks_rejected"),
        [RoadPlanReasons.AdjustedWidth] = new("tools.reason.adjusted_width"),
        [RoadPlanReasons.AdjustedHeight] = new("tools.reason.adjusted_height"),
        [RoadPlanReasons.JoinedNode] = new("tools.reason.joined_node"),
        [RoadPlanReasons.ReusedRoad] = new("tools.reason.reused_road"),
        [RoadPlanReasons.UnfinishedRoad] = new("tools.reason.unfinished_road"),
        [RoadPlanReasons.RoadBeingReplaced] = new("tools.reason.road_being_replaced"),
        [RoadPlanReasons.OffMap] = new("tools.reason.off_map"),
        [RoadPlanReasons.OnDitch] = new("tools.reason.on_ditch"),
        [FootbridgePlan.DeckClearance] = new("tools.reason.deck_clearance"),
        [FootbridgePlan.SpanOverRoad] = new("tools.reason.span_over_road"),
        [FootbridgePlan.PierOnRoad] = new("tools.reason.pier_on_road"),
        [FootbridgePlan.CrossesPier] = new("tools.reason.crosses_pier"),
        [FootbridgePlan.DeckOverBuilding] = new("tools.reason.deck_over_building"),
        [FootbridgePlan.DeckOverStockpile] = new("tools.reason.deck_over_stockpile"),
        [FootbridgePlan.JunctionOnDeck] = new("tools.reason.junction_on_crossing"),
        [FootbridgePlan.PillarTooTall] = new("tools.reason.pillar_height"),
        [FootbridgePlan.DeckCutsTerrain] = new("tools.reason.deck_cuts_terrain"),
    };

    // A stroke with fewer than two points draws no road and is no part of the plan.
    public static void Add(List<PlanMark> marks, IReadOnlyList<Mm2> points, MarkAnswer answer)
    {
        if (points.Count < PlanMarkModel.MinPointsOfAPart)
        {
            return;
        }

        var metres = new List<Vector2>(points.Count);
        foreach (var point in points)
        {
            metres.Add(PlanCut.MetresOf(point));
        }

        marks.Add(MarkOf(marks.Count, metres, answer));
    }

    private static PlanMark MarkOf(int stroke, List<Vector2> metres, MarkAnswer answer)
    {
        if (answer.Evaluation is not { } evaluation || answer.Sections.IsDefault)
        {
            return new PlanMark(PlanMarkClass.Unknown, [answer.Status], metres);
        }

        var sections = Enumerable.Range(0, answer.Sections.Length)
            .Where(section => answer.Sections[section].Stroke == stroke)
            .ToList();
        if (sections.Count == 0 || sections[^1] >= evaluation.Parts.Count)
        {
            return new PlanMark(PlanMarkClass.Unknown, [], metres);
        }

        var parts = sections.Select(section => evaluation.Parts[section]).ToList();
        return MarkOfParts(parts, [.. sections.Select(section => answer.Sections[section])], metres);
    }

    // The worst class of the sections and all their reasons, each said once. What the tool adjusted is adjusted even if
    // the evaluator, which does not know, gives it as built (CA-H041-1). The radius is named only where it limits: the
    // arcs of two kinks with no room go under it (rule 11).
    private static PlanMark MarkOfParts(List<PlanPart> parts, List<SectionSource> sources, List<Vector2> metres)
    {
        var worst = parts.Max(part => PlanCut.ClassOf(part.Class));
        var reasons = parts.SelectMany(part => part.Reasons).Select(KeyOf);
        if (sources.Any(source => source.IsAdjusted))
        {
            worst = (PlanMarkClass)Math.Max((int)worst, (int)PlanMarkClass.Adjusted);
        }

        if (sources.Any(source => source.IsLimitedByRadius))
        {
            reasons = reasons.Append(ReasonKeys[RoadPlanReasons.MinRadius]);
        }

        return new PlanMark(worst, [ClassKeys[worst], .. reasons.Distinct()], metres);
    }

    // The second parameter of a short access is the length it needs, and zero when none would do: asking for a
    // longer road would then be false advice.
    private static TextKey KeyOf(PlanReason reason) =>
        reason.Code == RoadPlanReasons.AccessTooShort && reason.Parameters is [_, 0]
            ? AccessOffGroundKey
            : ReasonKeys.GetValueOrDefault(reason.Code, UnknownReasonKey);
}

/// <summary>What the marks are made from.</summary>
/// <param name="Evaluation">The answer to the version of the plan drawn, or null.</param>
/// <param name="Sections">Which stroke each part of the answer is of; default when it is not known.</param>
/// <param name="Status">What a mark says without them.</param>
internal readonly record struct MarkAnswer(
    PlanEvaluation? Evaluation, ImmutableArray<SectionSource> Sections, TextKey Status);
