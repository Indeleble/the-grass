using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>One part of the plan as it is drawn: its class, the keys of its texts, and the stroke it covers in metres.</summary>
public sealed record PlanMark(PlanMarkClass Class, IReadOnlyList<TextKey> Texts, IReadOnlyList<Vector2> Metres);

/// <summary>
/// What the drawing of the plan shows (story 018a-2a): one mark per stroke that makes a road, with its class and the
/// keys of its texts. The game only draws this. The marks are rebuilt only when the plan or the result changes.
/// </summary>
public sealed class PlanMarkModel(ToolPlan plan, IRoadRulesReader? rules = null)
{
    /// <summary>A stroke with fewer points draws no road and is no part; the assembler has the same rule (a test crosses them).</summary>
    public const int MinPointsOfAPart = 2;

    private const double MillimetresPerMetre = 1000;

    private static readonly TextKey CalculatingKey = new("tools.status.calculating");
    private static readonly TextKey QueryFailedKey = new("tools.status.query_failed");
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
        [RoadPlanReasons.JunctionAngle] = new("tools.reason.junction_angle"),
        [RoadPlanReasons.JunctionBranches] = new("tools.reason.junction_branches"),
        [RoadPlanReasons.SlopeTooSteep] = new("tools.reason.slope_too_steep"),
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

    private readonly ToolPlan _plan = plan;
    private readonly IRoadRulesReader? _rules = rules;
    private PreviewResult? _result;
    private IReadOnlyList<PlanMark> _marks = [];
    private int _builtVersion = -1;
    private bool _stale = true;

    /// <summary>What the preview answered; null while it calculates.</summary>
    public void Show(PreviewResult? result)
    {
        _result = result;
        _stale = true;
    }

    /// <summary>In the order of the plan; the same list while nothing changes.</summary>
    public IReadOnlyList<PlanMark> Marks
    {
        get
        {
            if (_stale || _builtVersion != _plan.Version)
            {
                (_marks, _builtVersion, _stale) = (Build(), _plan.Version, false);
            }

            return _marks;
        }
    }

    /// <summary>The pieces of the plan with the class of their part; none without rules.</summary>
    public PlanPieceSet Pieces => _rules is null ? PlanPieceSet.Empty : PlanPieceSet.Empty;

    private List<PlanMark> Build()
    {
        var evaluation = CurrentEvaluation();
        var status = _result is { Succeeded: false } && _result.Version == _plan.Version ? QueryFailedKey : CalculatingKey;
        var marks = new List<PlanMark>();
        foreach (var stroke in _plan.Strokes)
        {
            AddMark(marks, stroke.Points, evaluation, status);
        }

        AddMark(marks, _plan.CurrentStroke, evaluation, status);
        return marks;
    }

    // An answer for another version of the plan counts as none.
    private PlanEvaluation? CurrentEvaluation() =>
        _result is { Evaluation: { } evaluation } && _result.Version == _plan.Version ? evaluation : null;

    // A stroke with fewer than two points draws no road and is no part of the plan.
    private static void AddMark(List<PlanMark> marks, IReadOnlyList<Mm2> points, PlanEvaluation? evaluation, TextKey status)
    {
        if (points.Count < MinPointsOfAPart)
        {
            return;
        }

        var metres = new List<Vector2>(points.Count);
        foreach (var point in points)
        {
            metres.Add(new Vector2((float)(point.X / MillimetresPerMetre), (float)(point.Z / MillimetresPerMetre)));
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

        return new PlanMark(ClassOf(planPart.Class), texts, metres);
    }

    private static PlanMarkClass ClassOf(PlanPartClass partClass) => partClass switch
    {
        PlanPartClass.Buildable => PlanMarkClass.Buildable,
        PlanPartClass.Adjusted => PlanMarkClass.Adjusted,
        _ => PlanMarkClass.NotBuildable,
    };
}
