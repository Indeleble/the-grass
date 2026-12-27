using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

public enum ConfirmationResult
{
    /// <summary>The order is queued and the plan left the tool.</summary>
    Sent,

    /// <summary>Something cannot be built: nothing was sent.</summary>
    Problems,

    /// <summary>What the owner would answer now is not what the player saw.</summary>
    Differs,

    /// <summary>The view was calculating or in error when the player confirmed.</summary>
    NotSeen,

    /// <summary>The query of the revalidation failed.</summary>
    QueryFailed,

    /// <summary>An order was turned down or withdrawn: its plan is back in the tool, or waits for it to be empty
    /// (terrain).</summary>
    Returned,
}

/// <summary>What confirming gave, and what the view shows or points at.</summary>
public sealed record ConfirmationOutcome(ConfirmationResult Result, long PlanVersion)
{
    public int ProblemCount { get; init; }

    /// <summary>The first part that differs; null if only the cost does.</summary>
    public int? PartIndex { get; init; }

    /// <summary>Where the view goes.</summary>
    public Mm2? Position { get; init; }

    /// <summary>Why the owner turned the order down.</summary>
    public ReasonCode Reason { get; init; }
}

/// <summary>What the confirmation reads and asks: the view's query, the one that revalidates, and the world.</summary>
public sealed record ConfirmationPorts(
    PreviewQuery<RoadPlan> Seen, PreviewQuery<RoadPlan> Revalidation, Func<PreviewCapture> LatestCapture);

/// <summary>Confirms the roads plan: revalidates it and sends its order (tools rules 4 and 8).</summary>
public sealed class PlanConfirmation(
    ToolPlan plan, RoadPlanAssembler assembler, ConfirmationPorts ports, OrderTracker orders)
{
    public const string ToolId = "roads";

    // What a confirmation waits for: the plan as it was sent to revalidate, and what the player saw of it.
    private sealed record Pending(long Version, PreviewResult? Seen, AssembledRoadPlan Assembled);

    // The strokes of each order in the queue, so that a plan can come back (rule 8), in the order given; the ticket of
    // each is at the same index.
    private readonly List<IReadOnlyList<PlanStroke>> _queued = [];
    private readonly List<CommandTicket> _queuedTickets = [];
    private long _queuedVersion;
    private Pending? _pending;
    private ConfirmationOutcome? _outcome;
    private int _problemCursor;
    private long _cursorVersion;
    private long _ordersGiven;

    public bool IsConfirming => _pending is not null;

    /// <summary>The strokes of each order sent and not settled yet, in the order they were given. The list is the
    /// queue itself: it changes when <see cref="QueuedVersion"/> does.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _queued;

    /// <summary>Changes only when an order joins the queue or leaves it.</summary>
    public long QueuedVersion => _queuedVersion;

    /// <summary>What the last confirmation gave, until the player confirms again or changes the plan.</summary>
    public ConfirmationOutcome? Outcome => _outcome is { } outcome && outcome.PlanVersion == plan.Version ? outcome : null;

    /// <summary>Finishes the stroke in progress, and revalidates unless the view already shows a problem.</summary>
    public void Confirm()
    {
        if (IsConfirming)
        {
            return;
        }

        _outcome = null;

        // [PREGUNTA: aplicada la recomendada] What the player saw is the preview of the plan before the stroke in
        // progress is finished: finishing it changes the plan, and the revalidation says if that matters.
        var seen = SeenOf(plan.Version);
        plan.FinishStroke();
        var assembled = assembler.Assemble(plan.Strokes);
        if (assembled.Plan.Sections.IsEmpty)
        {
            return;
        }

        var problems = ProblemPartsOf(seen);
        if (problems.Count > 0)
        {
            _outcome = new(ConfirmationResult.Problems, plan.Version)
            {
                ProblemCount = problems.Count,
                Position = StartOf(assembled, problems[0]),
            };
            return;
        }

        _pending = new Pending(plan.Version, seen, assembled);
        ports.Revalidation.Request(ToolId, plan.Version, assembled.Plan, ports.LatestCapture());
    }

    /// <summary>Called every frame: takes the revalidation and the orders that left the queue.</summary>
    public void Poll()
    {
        // Only an order of this tool can come back, so a frame with none sent asks the tracker for nothing.
        if (_queued.Count > 0)
        {
            TakeBackSettledOrders();
        }

        if (_pending is not { } pending)
        {
            return;
        }

        ports.Revalidation.Collect();
        if (ports.Revalidation.IsCalculating)
        {
            return;
        }

        _pending = null;
        if (plan.Version == pending.Version && ports.Revalidation.LastReceived is { } answer
            && answer.Version == pending.Version)
        {
            Settle(pending, answer);
        }
    }

    /// <returns>Where to take the view for the next problem, or warning if there is no problem; null if none.</returns>
    public Mm2? NextProblem()
    {
        if (_cursorVersion != plan.Version)
        {
            (_problemCursor, _cursorVersion) = (0, plan.Version);
        }

        var seen = SeenOf(plan.Version);
        var parts = ProblemPartsOf(seen);
        parts = parts.Count > 0 ? parts : WarnedPartsOf(seen);
        if (parts.Count == 0)
        {
            return null;
        }

        var part = parts[_problemCursor++ % parts.Count];
        return StartOf(assembler.Assemble(StrokesSeen(plan)), part);
    }

    /// <summary>The strokes the view evaluates: those finished and the one in progress, with its arcs and anchors.</summary>
    public static IReadOnlyList<PlanStroke> StrokesSeen(ToolPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.CurrentPlanStroke is { } current ? [.. plan.Strokes, current] : plan.Strokes;
    }

    private void Settle(Pending pending, PreviewResult answer)
    {
        if (!answer.Succeeded)
        {
            _outcome = new(ConfirmationResult.QueryFailed, pending.Version);
        }
        else if (pending.Seen is null)
        {
            _outcome = new(ConfirmationResult.NotSeen, pending.Version);
        }
        else if (pending.Seen.Fingerprint.Matches(answer.Fingerprint))
        {
            Send(pending, answer);
        }
        else
        {
            var part = FirstDifference(pending.Seen.Evaluation!, answer.Evaluation!);
            _outcome = new(ConfirmationResult.Differs, pending.Version)
            {
                PartIndex = part,
                Position = part is { } index ? StartOf(pending.Assembled, index) : null,
            };
        }
    }

    private void Send(Pending pending, PreviewResult answer)
    {
        var command = BuildRoads.CommandOf(pending.Assembled.Plan, pending.Assembled.PlanModes, answer.Fingerprint);
        var ticket = orders.Submit(in command, new OrderLabel(ToolId, ++_ordersGiven));
        _queued.Add([.. plan.Strokes]);
        _queuedTickets.Add(ticket);
        _queuedVersion++;
        plan.TryDiscard(confirmed: true);
        _outcome = new(ConfirmationResult.Sent, plan.Version);
    }

    private void TakeBackSettledOrders()
    {
        foreach (var order in orders.TakeSettled(ToolId))
        {
            var index = _queuedTickets.IndexOf(order.Ticket);
            if (index < 0)
            {
                continue;
            }

            var strokes = _queued[index];
            _queued.RemoveAt(index);
            _queuedTickets.RemoveAt(index);
            _queuedVersion++;
            if (order.State == OrderState.Applied)
            {
                continue;
            }

            plan.Return(strokes);
            _outcome = new(ConfirmationResult.Returned, plan.Version) { Reason = order.Reason };
        }
    }

    // The answer the view holds for the plan as it is now; none while it calculates or when it failed.
    private PreviewResult? SeenOf(long version) =>
        ports.Seen.Current is { Succeeded: true } seen && seen.Version == version ? seen : null;

    private static List<int> PartsOf(PreviewResult? seen, Func<PlanPart, bool> matches) =>
        seen?.Evaluation is { } evaluation
            ? [.. Enumerable.Range(0, evaluation.Parts.Count).Where(i => matches(evaluation.Parts[i]))]
            : [];

    private static List<int> ProblemPartsOf(PreviewResult? seen) =>
        PartsOf(seen, part => part.Class == PlanPartClass.NotBuildable);

    // The same rule the summary counts warnings with, so the two cannot drift apart.
    private static List<int> WarnedPartsOf(PreviewResult? seen) => PartsOf(seen, PlanSummary.IsWarning);

    private static Mm2? StartOf(AssembledRoadPlan assembled, int part) =>
        part < assembled.SectionStarts.Length ? assembled.SectionStarts[part] : null;

    // Class and codes, as the fingerprint reads them; null if only the cost, or the number of parts, differs.
    private static int? FirstDifference(PlanEvaluation seen, PlanEvaluation now)
    {
        var shared = Math.Min(seen.Parts.Count, now.Parts.Count);
        for (var i = 0; i < shared; i++)
        {
            if (seen.Parts[i].Class != now.Parts[i].Class || CodesOf(seen.Parts[i]) != CodesOf(now.Parts[i]))
            {
                return i;
            }
        }

        return seen.Parts.Count == now.Parts.Count ? null : shared;
    }

    private static string CodesOf(PlanPart part) =>
        string.Join('|', part.Reasons.Select(reason => reason.Code).Order(StringComparer.Ordinal));
}
