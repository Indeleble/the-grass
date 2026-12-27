using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the game gives the roads tool to evaluate a plan as the owner does (ADR-0016 D7 and D8).</summary>
/// <param name="Rules">The rules the owner evaluates with; null if the game has none, and then nothing is evaluated.</param>
/// <param name="ReadersOf">The readers of a capture.</param>
/// <param name="Shape">The map, to know which chunks a plan touches.</param>
/// <param name="MaxBatterWidthM">How far a bank may run from the road before the evaluator gives it up; from the data
/// of the terraforming.</param>
public sealed record RoadToolWorld(
    IRoadRulesReader? Rules, Func<WorldCapture, IWorldReaders> ReadersOf, GridShape Shape, double MaxBatterWidthM)
{
    /// <summary>Where a query runs; each of the two queries of the tool asks for its own. The controller needs it
    /// when the rules have road types; the game adds it where it owns the worker.</summary>
    public Func<IPreviewExecutor>? NewExecutor { get; init; }

    public Func<IRoadRulesReader, IPlanEvaluator<RoadPlan>> EvaluatorFor { get; init; } =
        rules => new RoadPlanEvaluator(rules);
}

/// <summary>
/// Joins what the roads tool needs to show and confirm a plan: it evaluates the plan of the tool against the capture
/// of the latest publication, keeps only the answer of the plan it has now, and confirms through
/// <see cref="PlanConfirmation"/> (stories tools 015b, 016 and 025). It belongs to the view thread.
/// </summary>
public sealed class RoadPlanController
{
    private readonly ToolPlan _plan;
    private readonly CaptureBuilder _capture;
    private readonly RoadToolWorld _world;
    private readonly OrderTracker _orders;

    // How far from the line of a stroke a query may read.
    private readonly int _reachMm;

    // Where and how far a junction of the plan makes a query read.
    private readonly JoinReach _join;

    // Null if the game has no rules or no road types: nothing can be evaluated or sent.
    private readonly RoadTool? _tool;

    private long _askedVersion = -1;
    private CaptureSignature _askedSignature;
    private bool _stale;

    // The region the last publication taken was built for: chunks outside it may not have arrived yet.
    private ImmutableArray<int> _servedRegion = [];

    // The chunks of the plan as the view sees it, kept for the version and the network they were worked out for.
    private int _chunksVersion = -1;
    private PublishedRoadNetwork? _chunksNetwork;
    private ImmutableArray<int> _seenChunks = [];
    private ConfirmationOutcome? _unavailable;

    // The strokes of the plan as the view sees them, assembled once per version.
    private int _assembledVersion = -1;
    private AssembledRoadPlan? _assembled;

    public RoadPlanController(ToolPlan plan, CaptureBuilder capture, OrderTracker orders, RoadToolWorld world)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(world);
        (_plan, _capture, _world, _orders) = (plan, capture, world, orders);
        var (roadWidthMm, marginMm, platformMm, dataMm) = (0, 0, 0, 0);
        if (world.Rules is { Types.IsDefaultOrEmpty: false } rules)
        {
            roadWidthMm = rules.Types[0].MinWidthMm;
            // As the evaluator looks for the roads near a plan.
            marginMm = Math.Max(rules.MinNodeSpacingMm, (roadWidthMm + rules.MaxRoadWidthMm + 1) / 2);
            platformMm = ChunkBoxes.PlatformReach(rules);
            dataMm = ChunkBoxes.FusingDistanceOfData(rules.JunctionLimits);
            var newExecutor = world.NewExecutor
                ?? throw new ArgumentException("A world with road types needs an executor.", nameof(world));
            _tool = ToolOf(rules, orders, newExecutor);
        }

        _reachMm = (roadWidthMm / 2) + (int)Math.Ceiling(world.MaxBatterWidthM * 1000) + GridResolve.CellSizeMm;
        // Junctions fuse within the sum of their drawn cores or within the distances of the data.
        var coresMm = 2 * platformMm;
        _join = new(
            marginMm,
            capture.ReachBeyondMargin(ChunkBoxes.SearchReach(world.Shape, marginMm) + platformMm + _reachMm),
            Math.Max(coresMm, dataMm),
            dataMm > coresMm);
    }

    public ToolPlan Plan => _plan;

    /// <summary>Whether the plan as it is now has a road to ask about: a single point draws none. False with no rules.
    /// </summary>
    public bool HasSections => _tool is { } tool && !Assembled(tool).Plan.Sections.IsEmpty;

    /// <summary>The answer to the plan as it is now; null while it is not here or with no rules.</summary>
    public PreviewResult? View =>
        _tool?.Seen.Current is { } answer && answer.Version == _plan.Version ? answer : null;

    /// <summary>What the last confirmation gave, until the player confirms again or changes the plan.</summary>
    public ConfirmationOutcome? Outcome =>
        _unavailable is { } failed && failed.PlanVersion == _plan.Version ? failed : _tool?.Confirmation.Outcome;

    /// <summary>The strokes of each order of the tool still queued, in the order they were given.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued =>
        _tool?.Confirmation.Queued ?? Array.Empty<IReadOnlyList<PlanStroke>>();

    /// <summary>The line of each section of each order of <see cref="Queued"/>, as the order sent it: assembled again
    /// from its strokes, so that its kinks are rounded and its arcs sampled.</summary>
    public IReadOnlyList<IReadOnlyList<Mm2[]>> QueuedAxes() =>
        _tool is null
            ? []
            : [.. Queued.Select(strokes => _tool.Assembler.Assemble(strokes).Plan.Sections
                .Select(section => RoadPlanTopology.SampleAxis(section.Stroke))
                .ToArray())];

    /// <summary>Changes only when an order joins the queue or leaves it.</summary>
    public long QueuedVersion => _tool?.Confirmation.QueuedVersion ?? 0;

    /// <summary>Called every frame, after <see cref="Declare"/>: takes the answers and asks again only if the plan
    /// changed or the world did. While the declared region has not arrived it asks nothing, so the plan calculates
    /// instead of failing over chunks that are on their way.</summary>
    public void Frame()
    {
        if (_tool is null)
        {
            return;
        }

        PollConfirmation();
        if (RegionArrived() && (_askedVersion != _plan.Version || (_stale && WhatItReadsChanged())))
        {
            Ask(_tool);
        }

        _stale = false;

        _tool.Seen.Collect();
    }

    /// <summary>Takes the revalidation of a confirmed plan and the orders that came back, with nothing else: what the
    /// frame of a closed tool still does, so that a plan confirmed just before closing it is sent (previa M-1).</summary>
    public void PollConfirmation() => _tool?.Confirmation.Poll();

    /// <summary>The view took a publication: what the plan is evaluated against may have changed.</summary>
    /// <param name="builtFor">The region of the tool the publication was built for.</param>
    public void PublicationApplied(ImmutableArray<int> builtFor)
    {
        _servedRegion = builtFor.IsDefault ? [] : builtFor;
        _stale = true;
    }

    /// <summary>What the orders of the player became; every publication, also with the tool closed or with no rules,
    /// so that none of them stays queued (tools rule 8).</summary>
    public void ReadOrders(StepPublication publication) => _orders.Read(publication);

    public void Confirm()
    {
        if (_tool is null)
        {
            _plan.FinishStroke();
            _unavailable = new ConfirmationOutcome(ConfirmationResult.QueryFailed, _plan.Version);
            return;
        }

        _tool.Confirmation.Confirm();
    }

    public Mm2? NextProblem() => _tool?.Confirmation.NextProblem();

    /// <returns><paramref name="current"/> with the chunks of the plan, so that the replica receives them.</returns>
    public ViewInterest Declare(ViewInterest current) =>
        _capture.Declare(SeenChunks().AsSpan(), current);

    private RoadTool ToolOf(IRoadRulesReader rules, OrderTracker orders, Func<IPreviewExecutor> newExecutor)
    {
        // [PREGUNTA: aplicada la recomendada — the tool draws the first type of the table (the dirt road), at its
        // minimum width, until the tools offer the types]
        // The limits the evaluator checks the kinks with, from the rules themselves.
        var assembler = new RoadPlanAssembler(rules.Types[0].MinWidthMm, typeId: 0, rules.StrokeLimitsOf(0));
        var seen = new PreviewQuery<RoadPlan>(new RequiresCapture(_world.EvaluatorFor(rules)), newExecutor());
        var revalidation = new PreviewQuery<RoadPlan>(new RequiresCapture(_world.EvaluatorFor(rules)), newExecutor());
        var ports = new ConfirmationPorts(seen, revalidation, () => CaptureOf(ChunksOf(_plan.Strokes)));

        return new RoadTool(assembler, seen, new PlanConfirmation(_plan, assembler, ports, orders));
    }

    // Both regions are sorted, so a single pass tells whether every declared chunk was in the one served.
    private bool RegionArrived()
    {
        var served = 0;
        foreach (var chunk in _capture.Region)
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

    private bool WhatItReadsChanged() => _capture.Signature(SeenChunks().AsSpan()) != _askedSignature;

    private void Ask(RoadTool tool)
    {
        _askedVersion = _plan.Version;
        var chunks = SeenChunks();
        _askedSignature = _capture.Signature(chunks.AsSpan());
        if (HasSections)
        {
            tool.Seen.Request(PlanConfirmation.ToolId, _plan.Version, Assembled(tool).Plan, CaptureOf(chunks));
        }
    }

    private AssembledRoadPlan Assembled(RoadTool tool)
    {
        if (_assembled is null || _assembledVersion != _plan.Version)
        {
            _assembled = tool.Assembler.Assemble(PlanConfirmation.StrokesSeen(_plan));
            _assembledVersion = _plan.Version;
        }

        return _assembled;
    }

    // With no capture possible the query still runs and fails with the reason: never an evaluation over missing data.
    private PreviewCapture CaptureOf(ImmutableArray<int> chunks)
    {
        var built = _capture.Build(chunks.AsSpan());
        return built.Capture is { } capture
            ? new PreviewCapture(_world.ReadersOf(capture), capture.Step)
            : new PreviewCapture(new MissingReaders(built.Error ?? "No capture."), 0);
    }

    private ImmutableArray<int> SeenChunks()
    {
        if (_chunksVersion != _plan.Version || !ReferenceEquals(_chunksNetwork, _capture.Roads))
        {
            _seenChunks = ChunksOf(PlanConfirmation.StrokesSeen(_plan));
            (_chunksVersion, _chunksNetwork) = (_plan.Version, _capture.Roads);
        }

        return _seenChunks;
    }

    // The chunks along the axis of each stroke, arcs included, widened by all a query may read around it: half the width of the
    // road, the longest bank and one cell more; and those the junctions of the strokes make it read.
    private ImmutableArray<int> ChunksOf(IReadOnlyList<PlanStroke> strokes)
    {
        var chunks = new SortedSet<int>();
        var axes = new List<Mm2[]>(strokes.Count);
        foreach (var stroke in strokes)
        {
            var axis = SpanCrosses.AxisOf(stroke);
            axes.Add(axis);
            for (var index = 0; index < axis.Length; index++)
            {
                var from = axis[Math.Max(0, index - 1)];
                ChunkBoxes.AddAlong(chunks, _world.Shape, from, axis[index], _capture.ReachBeyondMargin(_reachMm));
            }
        }

        ChunkBoxes.AddJoined(chunks, _world.Shape, _capture.Roads, axes, _join);

        return [.. chunks];
    }

    private sealed record RoadTool(RoadPlanAssembler Assembler, PreviewQuery<RoadPlan> Seen, PlanConfirmation Confirmation);

    // What a query reads when there is no capture; the evaluator refuses it with the reason.
    private sealed class MissingReaders(string reason) : IWorldReaders
    {
        public string Reason { get; } = reason;

        public IRoadNetworkReader Roads => throw new InvalidOperationException(Reason);

        public ITerrainReader Terrain => throw new InvalidOperationException(Reason);
    }

    // The failure of a query that has no capture is a state of the preview, whatever the evaluator reads.
    private sealed class RequiresCapture(IPlanEvaluator<RoadPlan> inner) : IPlanEvaluator<RoadPlan>
    {
        public void Evaluate(in RoadPlan plan, IWorldReaders world, PlanEvaluation result)
        {
            if (world is MissingReaders missing)
            {
                throw new InvalidOperationException(missing.Reason);
            }

            inner.Evaluate(in plan, world, result);
        }
    }
}
