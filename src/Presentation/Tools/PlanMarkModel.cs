using System;
using System.Collections.Generic;
using System.Collections.Immutable;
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
/// What the drawing of the plan shows (stories 018a-2a, 040 and 062): one mark per stroke that makes a road, with its
/// class and the keys of its texts, and the pieces the simulation partitions the plan into, each with the class of its
/// part. The game only draws this. The pieces are cut in the worker of the preview, once per version of the plan, and
/// taken when the frame reads them; while a new cut comes the last one is drawn.
/// </summary>
public sealed class PlanMarkModel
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
    private readonly PieceCutter? _cutter;
    private readonly PreviewLane<Cut>? _cuts;
    private PreviewResult? _result;
    private IReadOnlyList<PlanMark> _marks = [];
    private PlanPieceSet _pieces = PlanPieceSet.Empty;
    private Cut _cut = Cut.Empty;
    private int _builtVersion = -1;
    private int _cutAsked = -1;
    private bool _stale = true;
    private PlanGhost? _ghost;
    private int _ghostCuts;

    /// <param name="rules">The rules of the roads the pieces are cut with; without them there are no pieces.</param>
    /// <param name="worker">Where the pieces are cut; the one the tools of the game share if none.</param>
    public PlanMarkModel(ToolPlan plan, IRoadRulesReader? rules = null, IPreviewWorker? worker = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        _plan = plan;
        if (rules is { Types.IsDefaultOrEmpty: false })
        {
            _cutter = new PieceCutter(rules);
            _cuts = new PreviewLane<Cut>(worker ?? PreviewWorker.Shared);
        }
    }

    /// <summary>
    /// Closing the tool or the game: the cut asked is dropped and the one that runs is cancelled; the version it was
    /// for is asked again if the model is read once more.
    /// </summary>
    public void Close()
    {
        _cuts?.Cancel();
        _cutAsked = -1;
    }

    /// <summary>
    /// Every frame (story 046): the point the click would place, with its anchor, and the network of the last
    /// publication the view took; null when the cursor resolves nothing or before the first publication.
    /// </summary>
    public void Follow(MagnetResult? resolved, PublishedRoadNetwork? network) => (_ghost, _ghostCuts) = (null, 0);

    /// <summary>The ghost up to the resolved point; null without a stroke in progress or a point the click places.</summary>
    public PlanGhost? Ghost => _ghost;

    /// <summary>How many times the ghost has been cut into pieces (CA-H046-3).</summary>
    public int GhostCuts => _ghostCuts;

    /// <summary>True while the cut of a version of the plan is asked for and has not been taken.</summary>
    public bool IsCutting => _cuts?.IsCalculating ?? false;

    /// <summary>What the preview answered; null while it calculates.</summary>
    public void Show(PreviewResult? result)
    {
        _result = result;
        _stale = true;
    }

    /// <summary>In the order of the plan; the same list while nothing changes, a new one when a cut arrives.</summary>
    public IReadOnlyList<PlanMark> Marks
    {
        get
        {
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

    // Asked once per version; the strokes go as a copy, as the plan is changed by the view while the worker cuts.
    private bool AskAndTakeTheCut()
    {
        if (_cuts is null)
        {
            return false;
        }

        if (_cutAsked != _plan.Version)
        {
            var (cutter, version, strokes) = (_cutter!, _plan.Version, PlanConfirmation.StrokesSeen(_plan).ToArray());
            _cutAsked = version;
            _cuts.Request(version, cancel => cutter.CutOf(version, strokes, cancel));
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

    // The part a piece belongs to gives its class; a piece of no part of the plan, or of one with no answer, has none.
    private static PlanMarkClass ClassOfSection(int section, PlanEvaluation? evaluation) =>
        evaluation is not null && section >= 0 && section < evaluation.Parts.Count
            ? ClassOf(evaluation.Parts[section].Class)
            : PlanMarkClass.Unknown;

    /// <summary>
    /// Cuts the plan into the pieces of the simulation (038) over the strokes rounded as the tool rounds them (039), in
    /// the worker of the preview (062): it reads only its arguments and the rules, and writes nothing the view reads.
    /// </summary>
    private sealed class PieceCutter(IRoadRulesReader rules)
    {
        // [PREGUNTA: aplicada la recomendada — the tool draws the first type of the table, as the controller does]
        private readonly RoadPlanAssembler _assembler = new(rules.Types[0].MinWidthMm, typeId: 0, rules.StrokeLimitsOf(0));

        // A failure is a state of the drawing (no pieces, the marks still drawn), told once per version, never a crash
        // of the worker nor an error every frame. A cancellation is no failure: the lane gives nothing for it.
        public Cut CutOf(int version, IReadOnlyList<PlanStroke> strokes, CancellationToken cancel)
        {
            try
            {
                return CutOrThrow(version, strokes, cancel);
            }
#pragma warning disable CA1031 // Any failure of the cut is a state of the drawing, as a failure of an evaluator is one of the preview.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                var failure = string.IsNullOrEmpty(exception.Message) ? exception.GetType().Name : exception.Message;
                return Cut.Empty with { Version = version, Failure = failure };
            }
        }

        private Cut CutOrThrow(int version, IReadOnlyList<PlanStroke> strokes, CancellationToken cancel)
        {
            var assembled = _assembler.Assemble(strokes);
            cancel.ThrowIfCancellationRequested();
            var pieces = RoadPlanPieces.Of(assembled.Plan, EmptyNetwork.Instance, rules);
            cancel.ThrowIfCancellationRequested();
            var set = new PlanPieceSet(
                [.. pieces.Vertices.Select(vertex => new PlanPointMm(vertex.X, vertex.Z))],
                [.. pieces.Pieces.Select(piece => new PlanPiece(PlanMarkClass.Unknown, piece.Contour))],
                [.. pieces.Border.Select(edge => new PlanEdge(edge.From, edge.To))]);
            return new Cut(version, set, [.. pieces.Pieces.Select(piece => piece.Kind)], PartsOf(pieces));
        }

        // A junction takes the gravest class of the parts that reach it: those of the pieces that share a vertex with
        // it. [PREGUNTA: aplicada la recomendada — rule 3 gives the junction a state of its own, but the evaluator
        // still gives classes by section; until it gives parts of junctions, the gravest of its branches]
        private static ImmutableArray<ImmutableArray<int>> PartsOf(RoadPieces pieces)
        {
            var sectionsAt = new Dictionary<int, List<int>>();
            foreach (var piece in pieces.Pieces.Where(piece => piece.Kind != RoadPieceKind.Junction))
            {
                foreach (var vertex in piece.Contour)
                {
                    if (!sectionsAt.TryGetValue(vertex, out var sections))
                    {
                        sectionsAt[vertex] = sections = [];
                    }

                    sections.Add(piece.Section);
                }
            }

            return [.. pieces.Pieces.Select(piece => PartsOf(piece, sectionsAt))];
        }

        private static ImmutableArray<int> PartsOf(RoadPiece piece, Dictionary<int, List<int>> sectionsAt)
        {
            if (piece.Kind != RoadPieceKind.Junction)
            {
                return [piece.Section];
            }

            var branches = piece.Contour.SelectMany(vertex => sectionsAt.GetValueOrDefault(vertex) ?? []);
            return [.. branches.Append(piece.Section).Distinct().Order()];
        }
    }

    /// <summary>The pieces of one version of the plan, as the worker cut them.</summary>
    /// <param name="Parts">For each piece, the sections of the plan whose class it takes.</param>
    /// <param name="Failure">Why the cut failed, or null.</param>
    private sealed record Cut(
        int Version, PlanPieceSet Set, ImmutableArray<RoadPieceKind> Kinds, ImmutableArray<ImmutableArray<int>> Parts)
    {
        public static Cut Empty { get; } = new(-1, PlanPieceSet.Empty, [], []);

        public string? Failure { get; init; }

        /// <summary>The pieces with the classes of an answer to their version, or unknown without one.</summary>
        public PlanPieceSet Classed(PlanEvaluation? evaluation)
        {
            if (Kinds.IsEmpty)
            {
                return PlanPieceSet.Empty;
            }

            var pieces = ImmutableArray.CreateBuilder<PlanPiece>(Kinds.Length);
            for (var piece = 0; piece < Kinds.Length; piece++)
            {
                var pieceClass = Parts[piece].Max(section => ClassOfSection(section, evaluation));
                pieces.Add(Set.Pieces[piece] with { Class = pieceClass });
            }

            return Set with { Pieces = pieces.MoveToImmutable() };
        }
    }

    // The plan of this story joins nothing built: story 046 gives the pieces the reader of the network.
    // [PREGUNTA: aplicada la recomendada — an empty reader here, which 046 replaces with the real one]
    private sealed class EmptyNetwork : IRoadNetworkReader
    {
        public static EmptyNetwork Instance { get; } = new();

        public RoadNode Node(RoadNodeId id) => throw new InvalidOperationException(NoRoads);

        public RoadSection Section(RoadSectionId id) => throw new InvalidOperationException(NoRoads);

        public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => throw new InvalidOperationException(NoRoads);

        public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => [];

        private const string NoRoads = "The plan is drawn with no roads of the network around it.";
    }
}
