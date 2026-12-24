using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>One part of the plan as it is drawn: its class, the keys of its texts, and the stroke it covers in metres.</summary>
public sealed record PlanMark(PlanMarkClass Class, IReadOnlyList<TextKey> Texts, IReadOnlyList<Vector2> Metres);

/// <summary>
/// What the drawing of the plan shows (stories 018a-2a, 040, 062 and 046): one mark per stroke that makes a road, with
/// its class and the keys of its texts, the pieces the simulation partitions the plan into, each with the class of its
/// part, and the ghost up to the resolved point. The game only draws this. The pieces of the plan as placed are cut in
/// the worker of the preview, once per version of the plan and network, and taken when the frame reads them; while a
/// new cut comes the last one is drawn. The ghost is cut in the frame (ADR-0016 D6).
/// </summary>
public sealed class PlanMarkModel
{
    /// <summary>A stroke with fewer points draws no road and is no part; the assembler has the same rule (a test crosses them).</summary>
    public const int MinPointsOfAPart = 2;

    // The same empty list every time, so that nothing is drawn again while nothing changes.
    private static readonly IReadOnlyList<PlanMark> NoMarks = [];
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

    private readonly ToolPlan _plan;
    private readonly ToolSelector? _selector;
    private readonly PieceCutter? _cutter;
    private readonly PreviewLane<PlanCut>? _cuts;
    private readonly PlanGhostCutter? _ghostCutter;
    private PreviewResult? _result;
    private IReadOnlyList<PlanMark> _marks = [];
    private PlanPieceSet _pieces = PlanPieceSet.Empty;
    private PlanCut _cut = PlanCut.Empty;
    private PublishedRoadNetwork? _network;
    private (int Version, PublishedRoadNetwork? Network)? _cutAsked;
    private int _builtVersion = -1;
    private bool _stale = true;
    private PlanGhost? _ghost;
    private bool _ghostStale = true;

    /// <param name="rules">The rules of the roads the pieces are cut with; without them there are no pieces.</param>
    /// <param name="worker">Where the pieces are cut; the one the tools of the game share if none.</param>
    /// <param name="selector">Says whether a tool is open; without it the plan is always shown.</param>
    public PlanMarkModel(
        ToolPlan plan, IRoadRulesReader? rules = null, IPreviewWorker? worker = null, ToolSelector? selector = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        _plan = plan;
        _selector = selector;
        if (rules is { Types.IsDefaultOrEmpty: false })
        {
            _cutter = new PieceCutter(rules);
            _cuts = new PreviewLane<PlanCut>(worker ?? PreviewWorker.Shared);
            _ghostCutter = new PlanGhostCutter(rules);
        }
    }

    /// <summary>
    /// Closing the tool or the game: the cut asked is dropped and the one that runs is cancelled; the version it was
    /// for is asked again if the model is read once more.
    /// </summary>
    public void Close()
    {
        _cuts?.Cancel();
        _cutAsked = null;
    }

    /// <summary>
    /// Every frame (story 046): the point the click would place, with its anchor, and the network of the last
    /// publication the view took; null when the cursor resolves nothing or before the first publication. The ghost
    /// is cut again only when the plan, the point or the network change (CA-H046-3).
    /// </summary>
    public void Follow(MagnetResult? resolved, PublishedRoadNetwork? network)
    {
        _network = network;
        if (_ghostCutter?.Follow(_plan, resolved, network) == true)
        {
            _ghostStale = true;
        }
    }

    /// <summary>
    /// The ghost up to the point of the last <see cref="Follow"/>; null without a stroke in progress or a point the
    /// click places. The same ghost while nothing changes.
    /// </summary>
    public PlanGhost? Ghost
    {
        get
        {
            if (Hidden || _ghostCutter?.Cut is not { } cut || cut.Cut.Version != _plan.Version)
            {
                return null;
            }

            if (_ghostStale)
            {
                (_ghost, _ghostStale) = (cut.Classed(CurrentEvaluation()), false);
            }

            return _ghost;
        }
    }

    /// <summary>How many times the ghost has been cut into pieces (CA-H046-3).</summary>
    public int GhostCuts => _ghostCutter?.Cuts ?? 0;

    /// <summary>Why the last ghost could not be cut, or null; the same text until another ghost is cut.</summary>
    public string? GhostFailure => _ghostCutter?.Failure;

    /// <summary>True while the cut of a version of the plan is asked for and has not been taken.</summary>
    public bool IsCutting => _cuts?.IsCalculating ?? false;

    /// <summary>What the preview answered; null while it calculates.</summary>
    public void Show(PreviewResult? result)
    {
        _result = result;
        (_stale, _ghostStale) = (true, true);
    }

    // With no tool open nothing of a plan that is not confirmed is shown (drawing tools, rule 7); it is all kept, so
    // that opening a tool again shows it as it was.
    private bool Hidden => _selector is { Active: null };

    /// <summary>In the order of the plan; the same list while nothing changes, a new one when a cut arrives.</summary>
    public IReadOnlyList<PlanMark> Marks
    {
        get
        {
            if (Hidden)
            {
                return NoMarks;
            }

            Refresh();
            return _marks;
        }
    }

    /// <summary>
    /// The pieces of the last cut that arrived, with the class of their part (CA-H040-1), in the order the simulation
    /// gives them; none without rules. The same set while nothing changes.
    /// </summary>
    public PlanPieceSet Pieces
    {
        get
        {
            if (Hidden)
            {
                return PlanPieceSet.Empty;
            }

            Refresh();
            return _pieces;
        }
    }

    /// <summary>
    /// Why the last cut that arrived failed, or null. The same text while no other cut arrives, so it is told once
    /// per version.
    /// </summary>
    public string? PiecesFailure
    {
        get
        {
            Refresh();
            return _cut.Failure;
        }
    }

    private void Refresh()
    {
        var arrived = AskAndTakeTheCut();
        if (!_stale && !arrived && _builtVersion == _plan.Version)
        {
            return;
        }

        _marks = Build();

        // An answer for another version than the cut leaves the pieces drawn as they are, so they do not flicker.
        if (arrived || (_stale && (_result is null || _result.Version == _cut.Version)))
        {
            _pieces = _cut.Classed(EvaluationOf(_cut.Version));
        }

        (_builtVersion, _stale) = (_plan.Version, false);
    }

    // Asked once per version and network; the strokes go as a copy, as the plan is changed by the view while the
    // worker cuts. The published network is immutable, so the worker reads it as it is.
    private bool AskAndTakeTheCut()
    {
        if (_cuts is null)
        {
            return false;
        }

        if (_cutAsked != (_plan.Version, _network))
        {
            var (cutter, version, strokes, network) =
                (_cutter!, _plan.Version, PlanConfirmation.StrokesSeen(_plan).ToArray(), _network);
            _cutAsked = (version, network);
            _cuts.Request(version, cancel => cutter.CutOf(version, strokes, network, cancel));
        }

        if (!_cuts.TryCollect(out var cut))
        {
            return false;
        }

        _cut = cut;
        return true;
    }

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
    private PlanEvaluation? CurrentEvaluation() => EvaluationOf(_plan.Version);

    private PlanEvaluation? EvaluationOf(int version) =>
        _result is { Evaluation: { } evaluation } && _result.Version == version ? evaluation : null;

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

    /// <summary>
    /// Cuts the plan into the pieces of the simulation (038) over the strokes rounded as the tool rounds them (039)
    /// and the published network (046), in the worker of the preview (062): it reads only its arguments and the
    /// rules, and writes nothing the view reads.
    /// </summary>
    private sealed class PieceCutter(IRoadRulesReader rules)
    {
        private readonly RoadPlanAssembler _assembler = PlanCut.AssemblerOf(rules);

        // A failure is a state of the drawing (no pieces, the marks still drawn), told once per version, never a crash
        // of the worker nor an error every frame. A cancellation is no failure: the lane gives nothing for it.
        public PlanCut CutOf(
            int version, IReadOnlyList<PlanStroke> strokes, PublishedRoadNetwork? network, CancellationToken cancel)
        {
            try
            {
                var assembled = _assembler.Assemble(strokes);
                cancel.ThrowIfCancellationRequested();
                var pieces = RoadPlanPieces.Of(assembled.Plan, PlanCut.ReaderOf(network), rules);
                cancel.ThrowIfCancellationRequested();
                return PlanCut.Of(version, pieces);
            }
#pragma warning disable CA1031 // Any failure of the cut is a state of the drawing, as a failure of an evaluator is one of the preview.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                return PlanCut.Empty with { Version = version, Failure = PlanCut.FailureOf(exception) };
            }
        }
    }
}
