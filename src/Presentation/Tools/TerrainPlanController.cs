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
    /// <summary>Where a query runs; each of the two queries of the tool asks for its own. The controller needs it.
    /// </summary>
    public Func<IPreviewExecutor>? NewExecutor { get; init; }
}

/// <summary>What the terrain tool holds of the player: the plan, the trench options and the sub-tool.</summary>
public sealed record TerrainTool(ToolPlan Plan, TrenchOptions Trench, ToolOptions Options)
{
    /// <summary>The options of the areas to fill; null while the game has not mounted them.</summary>
    public FillOptions? Fill { get; init; }

    /// <summary>The options of the free wall; null while the game has not mounted them.</summary>
    public WallOptions? Wall { get; init; }

    /// <summary>The plan of some strokes, all of one sub-tool: a free wall, a fill of areas or an excavation of lines;
    /// null with none.</summary>
    internal TerraformingPlan? PlanOf(IReadOnlyList<PlanStroke> strokes)
    {
        if (strokes.Count == 0)
        {
            return null;
        }

        if (strokes[0].SubTool == SubTool.Wall)
        {
            // Only the wall options draw strokes of wall, so they are here.
            return new(
                TerraformingAction.FreeWall, TerraformingForm.Line, [.. strokes.Select(WallOptions.StrokeOf)],
                Wall!.Material, Wall.Height);
        }

        return IsArea(strokes[0])
            ? new(TerraformingAction.Fill, TerraformingForm.Area, [.. strokes.Select(AreaOf)])
            : new(TerraformingAction.Excavate, TerraformingForm.Line, [.. strokes.Select(Trench.StrokeOf)]);
    }

    /// <summary>Only an area has a target level.</summary>
    internal static bool IsArea(PlanStroke stroke) => stroke.Level is not null;

    private static TerraformingStroke AreaOf(PlanStroke area) =>
        new([.. area.Points], 0, area.Level.GetValueOrDefault());
}

/// <summary>
/// Joins what the terrain tool needs to show and confirm a trench or a fill (stories 088b and 089b2): it turns the
/// strokes of the plan into a <see cref="TerraformingPlan"/>, evaluates it against the capture of the latest
/// publication, keeps only the answer of the plan it has now, and confirms revalidating it (tools rules 4 and 8), with
/// any sub-tool: the button acts on the plan that is seen. It belongs to the view thread.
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
        var newExecutor = world.NewExecutor
            ?? throw new ArgumentException("The terrain world needs an executor.", nameof(world));
        (_tool, _capture, _world, Orders) = (tool, capture, world, orders);
        _seen = new PreviewQuery<TerraformingPlan>(world.Evaluator, newExecutor());
        var revalidation = new PreviewQuery<TerraformingPlan>(world.Evaluator, newExecutor());
        _confirmation = new TerrainConfirmation(this, _seen, revalidation, world.Evaluator);
        Cancellation = new TerrainOrderCancel(orders, () => _confirmation.IsRevalidating);
    }

    public ToolPlan Plan => _tool.Plan;

    /// <summary>The way out of the last order accepted.</summary>
    public TerrainOrderCancel Cancellation { get; }

    internal OrderTracker Orders { get; }

    public bool HasEvaluatedPlan => !Strokes().IsEmpty;

    /// <summary>The class of the plan: that of what it holds, or of the sub-tool chosen while it is empty. A click of
    /// another sub-tool does not add to it.</summary>
    public SubTool PlanSubTool => Plan.SubTool ?? _tool.Options.SubTool;

    internal TerrainTool Tool => _tool;

    /// <summary>The answer to the plan as it is now; null while it is not here.</summary>
    public PreviewResult? View =>
        HasEvaluatedPlan && _seen.Current is { } answer && answer.Version == Plan.Version ? answer : null;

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
        _confirmation.Confirm();
    }

    /// <returns>The region of the plan, so that the replica receives it: the chunks of its bands and areas and of its
    /// widest banks, and the margin of the capture around them. It also leaves it in the capture builder.</returns>
    public ImmutableArray<int> DeclareRegion()
    {
        _ = Strokes();
        _capture.Declare(_chunks.AsSpan(), ViewInterest.None);
        _region = _capture.Region;
        return _region;
    }

    /// <summary>The plan of the strokes as they are now, the one in progress included; null with nothing to do.</summary>
    internal TerraformingPlan? Assemble() => _tool.PlanOf(Strokes());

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
        _seen.Request(ToolId, Plan.Version, Assemble()!, LatestCapture());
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

    // [PREGUNTA: aplicada la recomendada] What finishing would drop, a line of one point or an area too small, is not
    // evaluated, so the first click does not show a plan that does nothing. Its chunks are declared, to have them when
    // the next point comes.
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

    // All a query may read around the strokes: half the width of the widest band, of a stroke or of what is about to be
    // drawn, the widest bank and one cell more, as the evaluator reads a cell before it sees that it is too far.
    private ImmutableArray<int> ChunksOf(IReadOnlyList<PlanStroke> strokes)
    {
        var chunks = new SortedSet<int>();
        var widthMm = strokes.Max(stroke => stroke.Size?.WidthMm) ?? 0;
        var reach = _capture.ReachBeyondMargin((Math.Max(widthMm, _tool.Trench.WidthMm) / 2)
            + (int)Math.Ceiling(_world.MaxBatterWidthM * 1000) + GridResolve.CellSizeMm);
        foreach (var stroke in strokes)
        {
            if (TerrainTool.IsArea(stroke))
            {
                AddBox(chunks, stroke.Points, reach);
            }
            else
            {
                AddAlong(chunks, stroke.Points, reach);
            }
        }

        return [.. chunks];
    }

    // An area is read inside too: the whole box around it.
    private void AddBox(SortedSet<int> chunks, IReadOnlyList<Mm2> points, int reachMm)
    {
        var least = new Mm2(points.Min(point => point.X), points.Min(point => point.Z));
        var most = new Mm2(points.Max(point => point.X), points.Max(point => point.Z));
        ChunkBoxes.Add(chunks, _world.Shape, least, most, reachMm);
    }

    private void AddAlong(SortedSet<int> chunks, IReadOnlyList<Mm2> points, int reachMm)
    {
        for (var index = 0; index < points.Count; index++)
        {
            ChunkBoxes.AddAlong(chunks, _world.Shape, points[Math.Max(0, index - 1)], points[index], reachMm);
        }
    }

    // What a query reads when there is no capture: the evaluator reads the ground first and fails with the reason.
    private sealed class MissingReaders(string reason) : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new InvalidOperationException(reason);

        public ITerrainReader Terrain => throw new InvalidOperationException(reason);
    }
}
