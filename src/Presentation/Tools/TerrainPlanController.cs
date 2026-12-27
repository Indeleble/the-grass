using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the game gives the terrain tool to evaluate a plan as the owner does (ADR-0016 D7 and D8).</summary>
/// <param name="Evaluator">The evaluator of the owner; it also arms the command of what it evaluated.</param>
/// <param name="ReadersOf">The readers of a capture.</param>
/// <param name="Shape">The map, to know which chunks a plan touches.</param>
/// <param name="MaxBatterWidthM">How far a bank may run from the band before the evaluator gives it up; from the data
/// of the terraforming.</param>
public sealed record TerrainToolWorld(
    TerraformingPlanEvaluator Evaluator, Func<WorldCapture, IWorldReaders> ReadersOf, GridShape Shape,
    double MaxBatterWidthM)
{
    /// <summary>Where a query runs; each of the two queries of the tool asks for its own.</summary>
    public Func<IPreviewExecutor> NewExecutor { get; init; } = () => new ThreadPreviewExecutor();
}

/// <summary>What the terrain tool holds of the player: the plan, the trench options and the sub-tool.</summary>
public sealed record TerrainTool(ToolPlan Plan, TrenchOptions Trench, ToolOptions Options)
{
    /// <summary>The options of the areas to fill; null while the game has not mounted them.</summary>
    public FillOptions? Fill { get; init; }
}

/// <summary>
/// Joins what the terrain tool needs to show and confirm a trench (story 088b): it turns the strokes of the plan into a
/// <see cref="TerraformingPlan"/>, evaluates it against the capture of the latest publication, keeps only the answer of
/// the plan it has now, and confirms revalidating it (tools rules 4 and 8). It belongs to the view thread.
/// </summary>
public sealed class TerrainPlanController
{
    public const string ToolId = "terrain";

    private readonly TerrainTool _tool;
    private readonly CaptureBuilder _capture;
    private readonly TerrainToolWorld _world;
    private readonly PreviewQuery<TerraformingPlan> _seen;
    private readonly TerrainConfirmation _confirmation;

    private long _askedVersion = -1;
    private CaptureSignature _askedSignature;
    private bool _stale;
    private TerraformingPlan? _askedPlan;

    // The last answer of an older version looked at, and what it is worth for the plan of Version.
    private (int Version, PreviewResult? Answer, PreviewResult? Carried) _carried;

    // The region declared for the plan and the one the last publication taken was built for.
    private ImmutableArray<int> _region = [];
    private ImmutableArray<int> _servedRegion = [];

    // The strokes of the plan and their chunks, kept for the version they were worked out for.
    private int _strokesVersion = -1;
    private ImmutableArray<PlanStroke> _strokes = [];
    private ImmutableArray<int> _chunks = [];

    public TerrainPlanController(TerrainTool tool, CaptureBuilder capture, OrderTracker orders, TerrainToolWorld world)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(world);
        (_tool, _capture, _world, Orders) = (tool, capture, world, orders);
        _seen = new PreviewQuery<TerraformingPlan>(world.Evaluator, world.NewExecutor());
        var revalidation = new PreviewQuery<TerraformingPlan>(world.Evaluator, world.NewExecutor());
        _confirmation = new TerrainConfirmation(this, _seen, revalidation, world.Evaluator);
        Cancellation = new TerrainOrderCancel(orders, () => _confirmation.IsRevalidating);
    }

    public ToolPlan Plan => _tool.Plan;

    /// <summary>The way out of the last order accepted.</summary>
    public TerrainOrderCancel Cancellation { get; }

    internal OrderTracker Orders { get; }

    /// <summary>Only the excavation evaluates and confirms a plan until the other sub-tools come (089b, 088d).</summary>
    private bool Excavates => _tool.Options.SubTool == SubTool.Excavate;

    /// <summary>The version of the plan the tool evaluates and declares; -1 with a sub-tool that has no plan.</summary>
    internal int PlanStamp => Excavates ? Plan.Version : -1;

    public bool HasEvaluatedPlan => Excavates && !Strokes().IsEmpty;

    /// <summary>The answer to the plan as it is now, with any sub-tool: the plan is drawn also outside the excavation,
    /// where it is not asked about again. Null while it is not here.</summary>
    public PreviewResult? View =>
        !Strokes().IsEmpty && _seen.Current is { } answer ? OfThePlanNow(answer) : null;

    /// <summary>What the last confirmation gave, until the player confirms again or changes the plan.</summary>
    public ConfirmationOutcome? Outcome => _confirmation.Outcome;

    /// <summary>The strokes of each order of the tool still queued, in the order they were given.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _confirmation.Queued;

    /// <summary>Changes only when an order joins the queue or leaves it.</summary>
    public long QueuedVersion => _confirmation.QueuedVersion;

    /// <summary>Called every frame, after <see cref="DeclareRegion"/>. While the declared region has not arrived it asks
    /// nothing, so the plan calculates instead of failing over chunks that are on their way.</summary>
    public void Frame()
    {
        PollConfirmation();
        if (!HasEvaluatedPlan)
        {
            return;
        }

        if (RegionArrived() && (_askedVersion != Plan.Version || (_stale && WhatItReadsChanged())))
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
        Cancellation.Poll(Plan.Version);
    }

    /// <summary>The view took a publication: what the plan is evaluated against may have changed.</summary>
    /// <param name="builtFor">The region of the tool the publication was built for.</param>
    public void PublicationApplied(ImmutableArray<int> builtFor)
    {
        _servedRegion = builtFor.IsDefault ? [] : builtFor;
        _stale = true;
    }

    /// <summary>What the orders of the player became; every publication, also with the tool closed.</summary>
    public void ReadOrders(StepPublication publication)
    {
        Orders.Read(publication);
        Cancellation.Read(publication);
    }

    public void Confirm()
    {
        Cancellation.Forget();
        if (Excavates)
        {
            _confirmation.Confirm();
        }
    }

    /// <returns>The region of the plan, so that the replica receives it: the chunks of its band and of its widest
    /// banks, and the margin of the capture around them. It also leaves it in the capture builder.</returns>
    public ImmutableArray<int> DeclareRegion()
    {
        _ = Strokes();
        _capture.Declare(_chunks.AsSpan(), ViewInterest.None);
        _region = _capture.Region;
        return _region;
    }

    /// <summary>The plan of the strokes as they are now, the one in progress included; null with nothing to dig.</summary>
    internal TerraformingPlan? Assemble()
    {
        var strokes = Strokes();
        return strokes.IsEmpty
            ? null
            : new TerraformingPlan(
                TerraformingAction.Excavate,
                TerraformingForm.Line,
                [.. strokes.Select(_tool.Trench.StrokeOf)]);
    }

    // With no capture possible the query still runs and fails with the reason: never an evaluation over missing data.
    internal PreviewCapture LatestCapture()
    {
        _ = Strokes();
        var built = _capture.Build(_chunks.AsSpan());
        return built.Capture is { } capture
            ? new PreviewCapture(_world.ReadersOf(capture), capture.Step)
            : new PreviewCapture(new MissingReaders(built.Error ?? "No capture."), 0);
    }

    private void Ask()
    {
        _askedVersion = Plan.Version;
        _askedSignature = _capture.Signature(_chunks.AsSpan());
        _askedPlan = Assemble()!;
        _seen.Request(ToolId, Plan.Version, _askedPlan, LatestCapture());
    }

    // Leaving a sub-tool ends the stroke in progress: a new version of the plan that asks for the same work, and outside
    // the excavation nothing asks again. Its answer is given for the version it is now; the same one while nothing
    // changes, so that nothing is drawn again. In the excavation an older answer is not given: confirming would not
    // accept it.
    private PreviewResult? OfThePlanNow(PreviewResult answer)
    {
        if (answer.Version == Plan.Version)
        {
            return answer;
        }

        if (Excavates)
        {
            return null;
        }

        if (_carried.Version != Plan.Version || !ReferenceEquals(_carried.Answer, answer))
        {
            var sameWork = _askedPlan is { } asked && asked.Equals(Assemble());
            _carried = (Plan.Version, answer, sameWork ? answer.ForVersion(Plan.Version) : null);
        }

        return _carried.Carried;
    }

    private bool WhatItReadsChanged() => _capture.Signature(_chunks.AsSpan()) != _askedSignature;

    // Both regions are sorted, so a single pass tells whether every declared chunk was in the one served.
    private bool RegionArrived()
    {
        var served = 0;
        foreach (var chunk in _region)
        {
            while (served < _servedRegion.Length && _servedRegion[served] < chunk)
            {
                served++;
            }

            if (served == _servedRegion.Length || _servedRegion[served] != chunk)
            {
                return false;
            }
        }

        return true;
    }

    // [PREGUNTA: aplicada la recomendada] A stroke of one point is not yet a polyline: it is not evaluated, so the
    // first click does not show a plan that digs nothing. Its chunks are declared, to have them when the second comes.
    private ImmutableArray<PlanStroke> Strokes()
    {
        if (_strokesVersion != Plan.Version)
        {
            var seen = PlanConfirmation.StrokesSeen(Plan);
            _strokes = [.. seen.Where(stroke => stroke.Points.Count > 1)];
            _chunks = ChunksOf(seen);
            _strokesVersion = Plan.Version;

            // A plan that was emptied, as when it is sent, is calculated again if it comes back.
            if (_strokes.IsEmpty)
            {
                _askedPlan = null;
            }
        }

        return _strokes;
    }

    // The chunks along each segment of each stroke, widened by all a query may read around it: half the width of the
    // widest band, of a stroke or of what is about to be drawn, the widest bank and one cell more, as the evaluator reads
    // a cell before it sees that it is too far.
    private ImmutableArray<int> ChunksOf(IReadOnlyList<PlanStroke> strokes)
    {
        var chunks = new SortedSet<int>();
        var widthMm = strokes.Max(stroke => stroke.Size?.WidthMm) ?? 0;
        var reach = _capture.ReachBeyondMargin((Math.Max(widthMm, _tool.Trench.WidthMm) / 2)
            + (int)Math.Ceiling(_world.MaxBatterWidthM * 1000) + GridResolve.CellSizeMm);
        foreach (var points in strokes.Select(stroke => stroke.Points))
        {
            for (var index = 0; index < points.Count; index++)
            {
                ChunkBoxes.AddAlong(chunks, _world.Shape, points[Math.Max(0, index - 1)], points[index], reach);
            }
        }

        return [.. chunks];
    }

    // What a query reads when there is no capture: the evaluator reads the ground first and fails with the reason.
    private sealed class MissingReaders(string reason) : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new InvalidOperationException(reason);

        public ITerrainReader Terrain => throw new InvalidOperationException(reason);
    }
}
