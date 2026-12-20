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

/// <summary>One part of the plan as it is drawn: its class, the keys of its texts, and the stroke it covers in metres.</summary>
public sealed record PlanMark(PlanMarkClass Class, IReadOnlyList<TextKey> Texts, IReadOnlyList<Vector2> Metres);

/// <summary>
/// What the drawing of the plan shows (stories 018a-2a and 040): one mark per stroke that makes a road, with its class
/// and the keys of its texts, and the pieces the simulation partitions the plan into, each with the class of its part.
/// The game only draws this. Both are rebuilt only when the plan or the result changes.
/// </summary>
/// <param name="rules">The rules of the roads the pieces are cut with; without them there are no pieces.</param>
public sealed class PlanMarkModel(ToolPlan plan, IRoadRulesReader? rules = null, IPreviewWorker? worker = null)
{
    private readonly IPreviewWorker? _worker = worker;

    /// <summary>True while a cut of the plan is asked for and has not arrived.</summary>
    public bool IsCutting => _worker is null && _builtVersion < -1;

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
    private readonly PieceCutter? _cutter = rules is { Types.IsDefaultOrEmpty: false } ? new PieceCutter(rules) : null;
    private PreviewResult? _result;
    private IReadOnlyList<PlanMark> _marks = [];
    private PlanPieceSet _pieces = PlanPieceSet.Empty;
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
            Refresh();
            return _marks;
        }
    }

    /// <summary>
    /// The pieces of the plan with the class of their part (CA-H040-1), in the order the simulation gives them; none
    /// without rules. The same set while nothing changes.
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
    /// Why the plan could not be cut into pieces in its version, or null. The same text while the version does not
    /// change, so it is told once.
    /// </summary>
    public string? PiecesFailure => _cutter?.Failure;

    private void Refresh()
    {
        if (!_stale && _builtVersion == _plan.Version)
        {
            return;
        }

        var evaluation = CurrentEvaluation();
        _marks = Build();
        _pieces = _cutter?.Classed(_plan, evaluation) ?? PlanPieceSet.Empty;
        (_builtVersion, _stale) = (_plan.Version, false);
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

    // The part a piece belongs to gives its class; a piece of no part of the plan, or of one with no answer, has none.
    private static PlanMarkClass ClassOfSection(int section, PlanEvaluation? evaluation) =>
        evaluation is not null && section >= 0 && section < evaluation.Parts.Count
            ? ClassOf(evaluation.Parts[section].Class)
            : PlanMarkClass.Unknown;

    /// <summary>
    /// Cuts the plan into the pieces of the simulation (038) over the strokes rounded as the tool rounds them (039),
    /// once per version of the plan, and gives them the classes of a result.
    /// </summary>
    private sealed class PieceCutter(IRoadRulesReader rules)
    {
        // [PREGUNTA: aplicada la recomendada — the tool draws the first type of the table, as the controller does]
        private readonly RoadPlanAssembler _assembler = new(
            rules.Types[0].MinWidthMm,
            typeId: 0,
            new StraightStrokeLimits(
                new CurveLimits(rules.Types[0].MinCurveRadiusMm, rules.JunctionShape.ToleranceMm), rules.JunctionLimits));

        private int _cutVersion = -1;
        private Cut _cut = Cut.Empty;

        /// <summary>Why the last cut failed, or null.</summary>
        public string? Failure { get; private set; }

        public PlanPieceSet Classed(ToolPlan plan, PlanEvaluation? evaluation)
        {
            if (_cutVersion != plan.Version)
            {
                (_cut, _cutVersion) = (CutOf(plan), plan.Version);
            }

            if (_cut.Kinds.IsEmpty)
            {
                return PlanPieceSet.Empty;
            }

            var pieces = ImmutableArray.CreateBuilder<PlanPiece>(_cut.Kinds.Length);
            for (var piece = 0; piece < _cut.Kinds.Length; piece++)
            {
                var parts = _cut.Parts[piece];
                var pieceClass = parts.Max(section => ClassOfSection(section, evaluation));
                pieces.Add(_cut.Set.Pieces[piece] with { Class = pieceClass });
            }

            return _cut.Set with { Pieces = pieces.MoveToImmutable() };
        }

        // Cut on the main thread, while the preview runs the same graph and junctions on its own: a failure is a
        // state of the drawing (no pieces, the marks still drawn), told once per version, never a crash every frame.
        private Cut CutOf(ToolPlan plan)
        {
            Failure = null;
            try
            {
                return CutOrThrow(plan);
            }
#pragma warning disable CA1031 // Any failure of the cut is a state of the drawing, as a failure of an evaluator is one of the preview.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                Failure = string.IsNullOrEmpty(exception.Message) ? exception.GetType().Name : exception.Message;
                return Cut.Empty;
            }
        }

        private Cut CutOrThrow(ToolPlan plan)
        {
            var assembled = _assembler.Assemble(PlanConfirmation.StrokesSeen(plan));
            var pieces = RoadPlanPieces.Of(assembled.Plan, EmptyNetwork.Instance, rules);
            var set = new PlanPieceSet(
                [.. pieces.Vertices.Select(vertex => new PlanPointMm(vertex.X, vertex.Z))],
                [.. pieces.Pieces.Select(piece => new PlanPiece(PlanMarkClass.Unknown, piece.Contour))],
                [.. pieces.Border.Select(edge => new PlanEdge(edge.From, edge.To))]);
            return new Cut(set, [.. pieces.Pieces.Select(piece => piece.Kind)], PartsOf(pieces));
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

    /// <param name="Parts">For each piece, the sections of the plan whose class it takes.</param>
    private sealed record Cut(PlanPieceSet Set, ImmutableArray<RoadPieceKind> Kinds, ImmutableArray<ImmutableArray<int>> Parts)
    {
        public static Cut Empty { get; } = new(PlanPieceSet.Empty, [], []);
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
