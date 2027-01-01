using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the game gives the ditch tool to evaluate a plan.</summary>
/// <param name="Shape">The map, to know which chunks a plan touches.</param>
public sealed record DitchToolWorld(DitchPlanEvaluator Evaluator, GridShape Shape)
{
    /// <summary>Where a query runs; each of the two queries of the tool asks for its own. The controller needs it.
    /// </summary>
    public Func<IPreviewExecutor>? NewExecutor { get; init; }
}

/// <summary>What the ditch tool holds of the player: its own plan, the options and the type it traces.</summary>
public sealed record DitchTool(ToolPlan Plan, DitchOptions Options, int TypeId);

/// <summary>The command of a plan of ditches and the strokes it comes from, one trace of the plan each.</summary>
internal sealed record AssembledDitchPlan(ImmutableArray<PlanStroke> Strokes, DitchPlan Plan);

/// <summary>
/// Joins what the ditch tool needs to show and confirm its ditches (story obras-hidraulicas 015): it turns the strokes
/// of the plan into a <see cref="DitchPlan"/>, evaluates it against the capture of the latest publication, keeps only
/// the answer of the plan it has now, and confirms revalidating it (tools rules 4 and 8). It belongs to the view
/// thread.
/// </summary>
public sealed class DitchPlanController
{
    public const string ToolId = "ditches";

    private const int MillimetresPerCentimetre = 10;
    private const double CentimetresPerMetre = 100;

    private readonly DitchTool _tool;
    private readonly CaptureBuilder _capture;
    private readonly OrderTracker _orders;
    private readonly GridShape _shape;
    private readonly DitchPreview _preview;
    private readonly PreviewQuery<DitchPlan> _seen;
    private readonly DitchConfirmation _confirmation;

    private long _askedVersion = -1;
    private long _askedQueuedVersion;
    private CaptureSignature _askedSignature;
    private bool _stale;

    // The region declared for the plan and the one the last publication taken was built for.
    private ImmutableArray<int> _region = [];
    private ImmutableArray<int> _servedRegion = [];

    // The strokes of the plan and their chunks, kept for the version they were worked out for.
    private int _strokesVersion = -1;
    private ImmutableArray<PlanStroke> _strokes = [];
    private ImmutableArray<int> _chunks = [];

    // The intake of the joint of the stroke in progress, and the plan and answer it was last looked up for.
    private int _jointVersion = -1;
    private PreviewResult? _jointAnswer;
    private int? _jointIntake;

    public DitchPlanController(DitchTool tool, CaptureBuilder capture, OrderTracker orders, DitchToolWorld world)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(world);
        var newExecutor = world.NewExecutor
            ?? throw new ArgumentException("The ditch world needs an executor.", nameof(world));
        (_tool, _capture, _orders, _shape) = (tool, capture, orders, world.Shape);
        _preview = new DitchPreview(world.Evaluator);
        _seen = new PreviewQuery<DitchPlan>(_preview, newExecutor());
        _confirmation = new DitchConfirmation(this, new PreviewQuery<DitchPlan>(_preview, newExecutor()), orders);
        Ghost = new DitchGhost(this, new PreviewQuery<DitchPlan>(_preview, newExecutor()));
        tool.Options.TakeJointIntakeFrom(JointIntake);
        tool.Plan.FarCorner = new(
            _shape.WidthCells * GridResolve.CellSizeMm, _shape.HeightCells * GridResolve.CellSizeMm);
    }

    public ToolPlan Plan => _tool.Plan;

    /// <summary>What the click at the cursor would dig.</summary>
    public DitchGhost Ghost { get; }

    /// <summary>The answer to the plan as it is now; null while it is not here.</summary>
    public PreviewResult? View =>
        !Strokes().IsEmpty && _seen.Current is { } answer && answer.Version == Plan.Version ? answer : null;

    /// <summary>What the view draws of each ditch; null with no <see cref="View"/> or if the query failed.</summary>
    public DitchPlanPreview? Detail => View is { } answer ? _preview.DetailOf(answer) : null;

    /// <summary>What the last confirmation gave, until the player confirms again or changes the plan. Its part index
    /// is that of the stroke at fault in the plan.</summary>
    public ConfirmationOutcome? Outcome => _confirmation.Outcome;

    /// <summary>The strokes of each order of the tool still queued, in the order they were given.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _confirmation.Queued;

    /// <summary>Changes only when an order joins the queue or leaves it.</summary>
    public long QueuedVersion => _confirmation.QueuedVersion;

    /// <summary>The limits of the options of a ditch of that type, in metres.</summary>
    public static DitchLimits LimitsOf(DitchType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return new(
            type.MinWidthCm / CentimetresPerMetre, type.MaxWidthCm / CentimetresPerMetre,
            type.WidthCm / CentimetresPerMetre, MetresOf(type.MinDepthUnits), MetresOf(type.MaxChosenDepthUnits),
            MetresOf(type.DepthUnits), MetresOf(type.MinIntakeDepthUnits), MetresOf(type.MaxDepthUnits),
            type.DefaultSlope);
    }

    /// <summary>Whether the stroke in progress is at one height, as its button shows it; null while there is none or it
    /// is not told yet.</summary>
    public bool? IsLevel =>
        _tool.Plan.CurrentPlanStroke is { SubTool: SubTool.Ditch, Bed: { } bed }
            ? bed.LevelChoice ?? LevelInProgress()
            : null;

    /// <summary>The button of "at one height"; it does nothing while <see cref="IsLevel"/> is null.</summary>
    public void ToggleLevel()
    {
        if (IsLevel is { } shown)
        {
            _tool.Options.SetLevel(!shown);
        }
    }

    /// <summary>Called every frame, after <see cref="DeclareRegion"/>. While the declared region has not arrived it
    /// asks nothing.</summary>
    public void Frame()
    {
        PollConfirmation();
        if (Strokes().IsEmpty)
        {
            return;
        }

        if (HasArrived(_region) && (IsAnotherPlan() || (_stale && WhatItReadsChanged())))
        {
            Ask();
        }

        _stale = false;
        _seen.Collect();
    }

    /// <summary>Takes the revalidation of a confirmed plan, the orders that came back and an answer on its way when the
    /// tool was left: what the frame of a closed tool still does.</summary>
    public void PollConfirmation()
    {
        _seen.Collect();
        _confirmation.Poll();
    }

    /// <summary>The view took a publication: what the plan is evaluated against may have changed.</summary>
    /// <param name="builtFor">The region of the tool the publication was built for.</param>
    public void PublicationApplied(ImmutableArray<int> builtFor)
    {
        _servedRegion = builtFor.IsDefault ? [] : builtFor;
        _stale = true;
        Ghost.PublicationApplied();
    }

    /// <summary>What the orders of the player became; every publication, also with the tool closed.</summary>
    public void ReadOrders(StepPublication publication) => _orders.Read(publication);

    public void Confirm() => _confirmation.Confirm();

    /// <returns>The region of the plan, so that the replica receives it: the chunks along its strokes, and the margin
    /// of the capture around them. It also leaves it in the capture builder.</returns>
    public ImmutableArray<int> DeclareRegion()
    {
        _ = Strokes();
        _region = Declare(_chunks);
        return _region;
    }

    /// <summary>The plan of the strokes as they are now, the one in progress included; null with nothing to do.
    /// </summary>
    internal AssembledDitchPlan? Assemble()
    {
        var strokes = Strokes();

        return strokes.IsEmpty ? null : new(strokes, PlanOf(strokes));
    }

    /// <summary>The traces of those strokes that finishing them would keep.</summary>
    internal DitchPlan PlanOf(IEnumerable<PlanStroke> strokes)
    {
        PlanStroke[] kept = [.. strokes.Where(Plan.WouldKeep)];

        return AfterTheQueue([.. kept.Select(stroke => TraceOf(stroke) with { CutFrom = CutFromIn(kept, stroke) })]);
    }

    /// <summary>The plan of those traces, which the ditches still queued count for.</summary>
    internal DitchPlan AfterTheQueue(ImmutableArray<DitchTrace> traces) =>
        new(traces) { Queued = [.. _confirmation.QueuedBeds] };

    // None if the one that was cut is no longer in the plan.
    private static DitchCutPoint? CutFromIn(PlanStroke[] strokes, PlanStroke stroke)
    {
        if (stroke.CutFrom is not var (key, at))
        {
            return null;
        }

        var cut = Array.FindIndex(strokes, other => other.Key == key);

        return cut < 0 ? null : new(cut, at);
    }

    /// <returns>The chunks the capture holds for a query about strokes on those plan chunks, to be received from the
    /// publication before asking. It also leaves them in the capture builder.</returns>
    internal ImmutableArray<int> Declare(ImmutableArray<int> chunks)
    {
        _capture.Declare(chunks.AsSpan(), ViewInterest.None);
        return _capture.Region;
    }

    /// <summary>Whether the latest publication was built with all those chunks.</summary>
    internal bool HasArrived(ImmutableArray<int> region)
    {
        foreach (var chunk in region)
        {
            if (_servedRegion.BinarySearch(chunk) < 0)
            {
                return false;
            }
        }

        return true;
    }

    internal CaptureSignature SignatureOf(ImmutableArray<int> chunks) => _capture.Signature(chunks.AsSpan());

    // With no capture possible the query still runs and fails with the reason: never an evaluation over missing data.
    internal PreviewCapture CaptureOf(ImmutableArray<int> chunks)
    {
        var built = _capture.Build(chunks.AsSpan());

        return new(new DitchReaders(built.Capture, built.Error), built.Capture?.Step ?? 0);
    }

    internal DitchPlanPreview? DetailOf(PreviewResult answer) => _preview.DetailOf(answer);

    internal PreviewResult? Seen =>
        _seen.Current is { Succeeded: true } current && current.Version == Plan.Version ? current : null;

    internal PreviewCapture LatestCapture()
    {
        _ = Strokes();

        return CaptureOf(_chunks);
    }

    // A stroke that is evaluated has two points or more, and so the size and the bed of its sub-tool.
    private DitchTrace TraceOf(PlanStroke stroke)
    {
        var (size, bed) = (stroke.Size!.Value, stroke.Bed!.Value);
        var drawn = new Stroke(
            stroke.Points.Select(point => new StrokePoint(point)).ToArray(),
            stroke.Spans.Select(span => span.Primitive).ToArray());
        var profile = new DitchProfile(size.WidthMm / MillimetresPerCentimetre, size.Depth, false, false);

        return new(drawn, _tool.TypeId, profile, bed.Slope, bed.IntakeDepth, bed.LevelChoice);
    }

    // What the preview took for the stroke in progress, the last of the plan; null while it does not say. Of the
    // ditches a hole parts it into, "at one height" only if all are.
    private bool? LevelInProgress()
    {
        var strokes = Strokes();
        if (Detail is not { } detail || strokes.IsEmpty || !Plan.WouldKeep(Plan.CurrentPlanStroke!))
        {
            return null;
        }

        var parts = detail.Traces.Where(trace => trace.Source == strokes.Length - 1).ToArray();

        return parts.Length == 0 ? null : parts.All(trace => trace.IsLevel);
    }

    // Asked every frame. While the answer is not here the last one stays, so that pressing a button twice goes on from
    // what it showed.
    private int? JointIntake()
    {
        var answer = View;
        if (_jointVersion == Plan.Version && ReferenceEquals(_jointAnswer, answer))
        {
            return _jointIntake;
        }

        (_jointVersion, _jointAnswer) = (Plan.Version, answer);
        if (Plan.CurrentPlanStroke is not { } stroke || !Plan.WouldKeep(stroke))
        {
            _jointIntake = null;
        }
        else if (answer is not null)
        {
            _jointIntake = JointIntakeIn(answer);
        }

        return _jointIntake;
    }

    // Of the ditches a hole parts the last stroke into, only the one the intake goes to tells it.
    private int? JointIntakeIn(PreviewResult answer)
    {
        var inProgress = Strokes().Length - 1;

        return _preview.DetailOf(answer)?.Traces
            .Where(trace => trace.Source == inProgress)
            .Select(trace => trace.JointIntakeUnits)
            .FirstOrDefault(intake => intake is not null);
    }

    private void Ask()
    {
        (_askedVersion, _askedQueuedVersion) = (Plan.Version, QueuedVersion);
        _askedSignature = _capture.Signature(_chunks.AsSpan());
        _seen.Request(ToolId, Plan.Version, Assemble()!.Plan, LatestCapture());
    }

    // An order that leaves the queue changes what is evaluated without touching the plan.
    private bool IsAnotherPlan() => _askedVersion != Plan.Version || _askedQueuedVersion != QueuedVersion;

    private bool WhatItReadsChanged() => _capture.Signature(_chunks.AsSpan()) != _askedSignature;

    // What finishing would drop is not evaluated; its chunks are declared, to have them when the next point comes.
    private ImmutableArray<PlanStroke> Strokes()
    {
        if (_strokesVersion != Plan.Version)
        {
            var seen = PlanConfirmation.StrokesSeen(Plan);
            _strokes = [.. seen.Where(Plan.WouldKeep)];
            _chunks = ChunksOf(seen);
            _strokesVersion = Plan.Version;
        }

        return _strokes;
    }

    // Around each part: half the width of the ditch, the cell beside it and how far its arc leaves the chord.
    internal ImmutableArray<int> ChunksOf(IReadOnlyList<PlanStroke> strokes)
    {
        var chunks = new SortedSet<int>();
        foreach (var stroke in strokes)
        {
            var beside = ((stroke.Size?.WidthMm ?? _tool.Options.WidthMm) / 2) + GridResolve.CellSizeMm;
            for (var index = 0; index < stroke.Points.Count; index++)
            {
                var from = Math.Max(0, index - 1);
                var bulge = index == 0 ? 0 : Math.Abs(stroke.Spans[from].Primitive.SagittaMm);
                ChunkBoxes.AddAlong(
                    chunks, _shape, stroke.Points[from], stroke.Points[index],
                    _capture.ReachBeyondMargin(beside + bulge));
            }
        }

        return [.. chunks];
    }

    private static double MetresOf(int units) => (double)units / Elevation.UnitsPerMetre;
}
