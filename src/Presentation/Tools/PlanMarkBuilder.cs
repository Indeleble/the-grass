using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>The mark of one stroke of the plan: its class and the keys of its texts, from the evaluation.</summary>
internal static class PlanMarkBuilder
{
    private static readonly TextKey UnknownReasonKey = new("tools.reason.unknown");

    private static readonly Dictionary<PlanPartClass, TextKey> ClassKeys = new()
    {
        [PlanPartClass.Buildable] = new("tools.class.buildable"),
        [PlanPartClass.Adjusted] = new("tools.class.adjusted"),
        [PlanPartClass.NotBuildable] = new("tools.class.not_buildable"),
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
    };

    // A stroke with fewer than two points draws no road and is no part of the plan.
    public static void Add(List<PlanMark> marks, IReadOnlyList<Mm2> points, PlanEvaluation? evaluation, TextKey status)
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

        marks.Add(MarkOf(marks.Count, metres, evaluation, status));
    }

    private static PlanMark MarkOf(int part, List<Vector2> metres, PlanEvaluation? evaluation, TextKey status)
    {
        if (evaluation is null)
        {
            return new PlanMark(PlanMarkClass.Unknown, [status], metres);
        }

        if (part >= evaluation.Parts.Count)
        {
            return new PlanMark(PlanMarkClass.Unknown, [], metres);
        }

        var planPart = evaluation.Parts[part];
        var texts = new List<TextKey> { ClassKeys[planPart.Class] };
        foreach (var reason in planPart.Reasons)
        {
            texts.Add(ReasonKeys.GetValueOrDefault(reason.Code, UnknownReasonKey));
        }

        return new PlanMark(PlanCut.ClassOf(planPart.Class), texts, metres);
    }
}
