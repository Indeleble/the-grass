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

/// <summary>
/// The ghost of the plan (story 046, rule 11): the road the click on the resolved point would make, a line or arcs
/// from the last point of the stroke in progress, with its joins to what is built and what it changes of it.
/// </summary>
/// <param name="Mark">The part the click adds, "calculating" until the query arrives.</param>
/// <param name="Pieces">The pieces of the plan with the ghost in it, as the click would make them.</param>
/// <param name="WithTheClick">The plan as the click would leave it, fitted, as the evaluator reads it (story 046b).</param>
/// <param name="Added">What the click adds, from the last point of the stroke in progress, before it is fitted.</param>
public sealed record PlanGhost(PlanMark Mark, PlanPieceSet Pieces, RoadPlan WithTheClick, PlanStroke Added);

/// <summary>
/// The pieces of a built road the plan changes, apart from the rest, so the drawing gives them the look of the class
/// "existing that changes" (ADR-0017 D9, story 046b) while they have no class of their own yet.
/// </summary>
public static class ChangingPieces
{
    /// <returns>Over the same vertices and border: the others, and those that change a built road with no class.</returns>
    /// <remarks>
    /// [PREGUNTA: aplicada la recomendada — a piece that changes a built road and has a class of the answer is drawn
    /// with its class: validity is never hidden behind "existing that changes". In the ghost they have none.]
    /// </remarks>
    public static (PlanPieceSet Others, PlanPieceSet Changing) Split(PlanPieceSet pieces)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        if (!pieces.Pieces.Any(IsChanging))
        {
            return (pieces, PlanPieceSet.Empty);
        }

        return (
            pieces with { Pieces = [.. pieces.Pieces.Where(piece => !IsChanging(piece))] },
            pieces with { Pieces = [.. pieces.Pieces.Where(IsChanging)] });
    }

    private static bool IsChanging(PlanPiece piece) => piece is { ChangesExisting: true, Class: PlanMarkClass.Unknown };
}

/// <summary>The meshes of the pieces that keep their class and of those that change a built road.</summary>
public sealed record PlanMeshPair(PlanMesh Others, PlanMesh Changing)
{
    public static PlanMeshPair Empty { get; } = new(PlanMesh.Empty, PlanMesh.Empty);

    /// <summary>Why some piece was only partly cut, from either mesh, or null.</summary>
    public string? Failure => Others.Failure ?? Changing.Failure;
}

/// <summary>
/// The two meshes of <see cref="ChangingPieces"/>, each with its own cache (story 059), so the rings of one do not
/// push out those of the other. Used by one job at a time.
/// </summary>
public sealed class PlanMeshPairCache
{
    private readonly PlanMeshCache _others = new();
    private readonly PlanMeshCache _changing = new();

    /// <inheritdoc cref="PlanMeshCache.OfCancellable"/>
    public PlanMeshPair OfCancellable(PlanPieceSet pieces, int maxEdgeMm, CancellationToken cancel)
    {
        var (others, changing) = ChangingPieces.Split(pieces);
        return new(_others.OfCancellable(others, maxEdgeMm, cancel), _changing.OfCancellable(changing, maxEdgeMm, cancel));
    }
}

/// <summary>
/// Cuts the plan with the click on the resolved point into the pieces of the simulation (038), in the frame (ADR-0016
/// D6): the same strokes the click would leave, the same assembler and the same function, over the published network,
/// so what is drawn is what is built. Cut again only when the plan, the point, the network or the curve drawn with
/// change.
/// </summary>
/// <remarks>
/// [PREGUNTA: aplicada la recomendada — the whole plan with the click is cut, not only the ghost span and the joins
/// it touches: a window cut apart would leave a seam at the bend before it and twice the junctions it shares with
/// the plan. Rebuilding only what the ghost touches is story 056, in the function of the simulation.]
/// </remarks>
internal sealed class PlanGhostCutter(IRoadRulesReader rules)
{
    private static readonly TextKey CalculatingKey = new("tools.status.calculating");

    private readonly RoadPlanAssembler _assembler = PlanCut.AssemblerOf(rules);
    private GhostInputs? _inputs;
    private (int Version, AssembledRoadPlan Plan)? _placed;

    /// <summary>The last ghost cut, with no classes; null when the click places no road.</summary>
    public GhostCut? Cut { get; private set; }

    /// <summary>How many times a ghost has been cut (CA-H046-3).</summary>
    public int Cuts { get; private set; }

    /// <summary>Why the last ghost could not be cut, or null: a state of the drawing, as a failed cut of the plan.</summary>
    public string? Failure { get; private set; }

    /// <returns>True when <see cref="Cut"/> changed.</returns>
    public bool Follow(
        ToolPlan plan, MagnetResult? resolved, PublishedRoadNetwork? network, CurveDrawing? curves)
    {
        var inputs = new GhostInputs(
            plan.Version, resolved, network, plan.ArmedControl, curves?.Options.Shape, curves?.Options.Gesture);
        if (_inputs == inputs)
        {
            return false;
        }

        _inputs = inputs;
        try
        {
            var click = PlacesARoad(plan, resolved, curves);
            (Cut, Failure) = (click is { } placed ? CutWith(plan, placed, network) : null, null);
        }
#pragma warning disable CA1031 // A failure of the cut is a state of the drawing, never a crash of the frame (as PieceCutter).
        catch (Exception exception)
#pragma warning restore CA1031
        {
            (Cut, Failure) = (null, PlanCut.FailureOf(exception));
        }

        return true;
    }

    // What the click would add to the stroke in progress; null where it places no road: on the last point, where it
    // confirms unless a gesture is armed (as RoadToolInput), with no curve to the point, too close to the last one once
    // fitted, or too far to join (story 044). The spacing is the one the plan of the tool is made with (ValleyTools),
    // that of the rules of the roads.
    private PlanStroke? PlacesARoad(ToolPlan plan, MagnetResult? resolved, CurveDrawing? curves)
    {
        if (resolved is not { MustComeCloser: false } click || plan.CurrentStroke.Count == 0
            || (click.OnLastPoint && plan.ArmedControl is null))
        {
            return null;
        }

        var last = plan.CurrentStroke[^1];
        var added = curves?.FitTo(plan, click.Point) is { } fit
            ? fit.HasSolution ? ArcsFrom(last, fit, click) : null
            : new PlanStroke([last, click.Point], [default, click.Anchor], [default]);
        if (added is null)
        {
            return null;
        }

        long x = added.Points[^1].X - last.X;
        long z = added.Points[^1].Z - last.Z;
        long spacing = rules.MinNodeSpacingMm;
        return (x * x) + (z * z) < spacing * spacing ? null : added;
    }

    // The one or two arcs of a fit as a stroke from where it starts.
    private static PlanStroke ArcsFrom(Mm2 start, CurveFit fit, MagnetResult click)
    {
        var parts = Enumerable.Range(0, fit.Count).Select(part => fit[part]).ToArray();
        var anchors = new Anchor[parts.Length + 1];
        anchors[^1] = CurveDrawing.EndAnchor(fit, click.Point, click.Anchor);
        return new PlanStroke(
            [start, .. parts.Select(part => part.End)],
            anchors,
            parts.Select((part, i) => PlanSpan.Of(
                part, parts.Length == 1 ? CurveJoin.None : i == 0 ? CurveJoin.AtEnd : CurveJoin.AtStart)));
    }

    private GhostCut CutWith(ToolPlan plan, PlanStroke added, PublishedRoadNetwork? network)
    {
        Cuts++;
        var current = plan.CurrentPlanStroke!;
        var withTheClick = new PlanStroke(
            [.. current.Points, .. added.Points.Skip(1)],
            [.. current.Anchors, .. added.Anchors.Skip(1)],
            [.. current.Spans, .. added.Spans])
        {
            Footbridge = current.Footbridge,
        };
        var assembled = _assembler.Assemble([.. plan.Strokes, withTheClick]);
        var cut = PlanCut.Of(plan.Version, RoadPlanPieces.Of(assembled.Plan, PlanCut.ReaderOf(network), rules)) with
        {
            Sections = SectionSource.Of(assembled),
        };
        var axis = SpanCrosses.AxisOf(added).Select(PlanCut.MetresOf).ToArray();
        var mark = new PlanMark(PlanMarkClass.Unknown, [CalculatingKey], axis);
        return new GhostCut(cut, mark, SectionsKept(plan, assembled.Plan), assembled.Plan, added);
    }

    // The sections the click leaves as they are placed: those before the first it changes. The click changes the
    // last side of the stroke in progress, whose last bend it rounds, and adds what follows.
    private int SectionsKept(ToolPlan plan, RoadPlan withTheClick)
    {
        if (_placed is not { } placed || placed.Version != plan.Version)
        {
            _placed = placed = (plan.Version, _assembler.Assemble(PlanConfirmation.StrokesSeen(plan)));
        }

        var (before, after) = (placed.Plan.Plan.Sections, withTheClick.Sections);
        var kept = 0;
        while (kept < before.Length && kept < after.Length && IsTheSame(before[kept], after[kept]))
        {
            kept++;
        }

        return kept;
    }

    private static bool IsTheSame(RoadPlanSection placed, RoadPlanSection ghost) =>
        placed with { Stroke = ghost.Stroke } == ghost
        && placed.Stroke.Points.SequenceEqual(ghost.Stroke.Points)
        && placed.Stroke.Primitives.SequenceEqual(ghost.Stroke.Primitives);

    // What the ghost depends on; the network by reference, as each publication brings a new one.
    private readonly record struct GhostInputs(
        int PlanVersion, MagnetResult? Resolved, PublishedRoadNetwork? Network,
        Mm2? ArmedControl, PlanShape? Shape, CurveGesture? Gesture);
}

/// <summary>A ghost as it was cut, before the classes of an answer are given to it.</summary>
/// <param name="SectionsKept">The first sections of the plan, which the click leaves as they are placed.</param>
/// <param name="WithTheClick">The plan the pieces were cut from, as the assembler fitted it.</param>
internal sealed record GhostCut(PlanCut Cut, PlanMark Mark, int SectionsKept, RoadPlan WithTheClick, PlanStroke Added)
{
    /// <summary>The ghost with the classes of the answer to the plan as placed: the new geometry has none.</summary>
    public PlanGhost Classed(PlanEvaluation? evaluation) =>
        new(Mark, Cut.Classed(evaluation, SectionsKept), WithTheClick, Added);
}

/// <summary>The pieces of one version of the plan, as they were cut.</summary>
/// <param name="Parts">For each piece, the sections of the plan whose class it takes.</param>
/// <param name="Failure">Why the cut failed, or null.</param>
internal sealed record PlanCut(
    int Version, PlanPieceSet Set, ImmutableArray<RoadPieceKind> Kinds, ImmutableArray<ImmutableArray<int>> Parts)
{
    // Universal: the plan is in the millimetres of ADR-0016 D2, and the drawing in metres.
    private const double MillimetresPerMetre = 1000;

    public static PlanCut Empty { get; } = new(-1, PlanPieceSet.Empty, [], []);

    public string? Failure { get; init; }

    /// <summary>
    /// Where each section of the plan comes from, for the marks of its strokes; default when the plan of this version
    /// was not assembled.
    /// </summary>
    public ImmutableArray<SectionSource> Sections { get; init; }

    // [PREGUNTA: aplicada la recomendada — the tool draws its roads with the first type of the table,
    // at its minimum width, until the tools offer the types]
    public static RoadPlanAssembler AssemblerOf(IRoadRulesReader rules, bool setsHeights = true) =>
        new(rules.Types[0].MinWidthMm, typeId: 0, rules.StrokeLimitsOf(0))
        {
            SetsHeights = setsHeights,
            Footbridge = rules.Footbridge is { } footbridge
                ? new FootbridgeSections(footbridge.TypeId, rules.Types[footbridge.TypeId].MinWidthMm)
                : null,
        };

    public static Vector2 MetresOf(Mm2 point) =>
        new((float)(point.X / MillimetresPerMetre), (float)(point.Z / MillimetresPerMetre));

    /// <summary>The published network as the pieces read it; before the first publication, no roads.</summary>
    public static IRoadNetworkReader ReaderOf(PublishedRoadNetwork? network) =>
        network is null ? NoRoadsAround.Instance : new CaptureRoadReader(network);

    public static string FailureOf(Exception exception) =>
        string.IsNullOrEmpty(exception.Message) ? exception.GetType().Name : exception.Message;

    /// <summary>The pieces of the simulation as the drawing takes them, with no class yet.</summary>
    public static PlanCut Of(int version, RoadPieces pieces)
    {
        var set = new PlanPieceSet(
            [.. pieces.Vertices.Select(vertex => new PlanPointMm(vertex.X, vertex.Z))],
            [.. pieces.Pieces.Select(piece => new PlanPiece(PlanMarkClass.Unknown, piece.Contour, piece.ChangesExisting))],
            [.. pieces.Border.Select(edge => new PlanEdge(edge.From, edge.To))]);
        return new PlanCut(version, set, [.. pieces.Pieces.Select(piece => piece.Kind)], PartsOf(pieces));
    }

    /// <summary>The pieces with the classes of an answer to their version, or unknown without one.</summary>
    /// <param name="sectionsKnown">The sections the answer is about; a piece of a later one has no class yet.</param>
    public PlanPieceSet Classed(PlanEvaluation? evaluation, int sectionsKnown = int.MaxValue)
    {
        if (Kinds.IsEmpty)
        {
            return PlanPieceSet.Empty;
        }

        var pieces = ImmutableArray.CreateBuilder<PlanPiece>(Kinds.Length);
        for (var piece = 0; piece < Kinds.Length; piece++)
        {
            var pieceClass = Parts[piece].Any(section => section >= sectionsKnown)
                ? PlanMarkClass.Unknown
                : Parts[piece].Max(section => ClassOfSection(section, evaluation));
            pieces.Add(Set.Pieces[piece] with { Class = pieceClass });
        }

        return Set with { Pieces = pieces.MoveToImmutable() };
    }

    public static PlanMarkClass ClassOf(PlanPartClass partClass) => partClass switch
    {
        PlanPartClass.Buildable => PlanMarkClass.Buildable,
        PlanPartClass.Adjusted => PlanMarkClass.Adjusted,
        _ => PlanMarkClass.NotBuildable,
    };

    // The part a piece belongs to gives its class; a piece of no part of the plan, or of one with no answer, has none.
    // What the tool opened is adjusted even if the evaluator gives it as built, as its mark says (story 041).
    private PlanMarkClass ClassOfSection(int section, PlanEvaluation? evaluation)
    {
        if (evaluation is null || section < 0 || section >= evaluation.Parts.Count)
        {
            return PlanMarkClass.Unknown;
        }

        var evaluated = ClassOf(evaluation.Parts[section].Class);
        var isAdjusted = !Sections.IsDefault && section < Sections.Length && Sections[section].IsAdjusted;
        return isAdjusted && evaluated < PlanMarkClass.Adjusted ? PlanMarkClass.Adjusted : evaluated;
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

/// <summary>The stroke a section of the assembled plan comes from, and whether the tool adjusted any part of it.</summary>
/// <param name="IsLimitedByRadius">Some adjusted part keeps the minimum radius, so it is what limits it.</param>
internal readonly record struct SectionSource(int Stroke, bool IsAdjusted, bool IsLimitedByRadius = false)
{
    public static ImmutableArray<SectionSource> Of(AssembledRoadPlan assembled) =>
        [.. assembled.SectionStrokes.Select(
            (stroke, section) => new SectionSource(
                stroke, assembled.AdjustedParts[section].Contains(true), assembled.SectionsAtMinRadius[section]))];
}

/// <summary>The network before the first publication: the plan joins nothing built.</summary>
internal sealed class NoRoadsAround : IRoadNetworkReader
{
    private const string NoRoads = "The plan is drawn with no roads of the network around it.";

    public static NoRoadsAround Instance { get; } = new();

    public RoadNode Node(RoadNodeId id) => throw new InvalidOperationException(NoRoads);

    public RoadSection Section(RoadSectionId id) => throw new InvalidOperationException(NoRoads);

    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => throw new InvalidOperationException(NoRoads);

    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => [];
}
