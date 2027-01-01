using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Confirms a terrain plan: revalidates it and sends its order, and gives the plan back if the owner turns it down
/// (tools rules 4 and 8). The same pattern as <see cref="PlanConfirmation"/>, which is tied to the roads plan.
/// </summary>
internal sealed class TerrainConfirmation(
    TerrainPlanController controller,
    PreviewQuery<TerraformingPlan> seen,
    PreviewQuery<TerraformingPlan> revalidation,
    TerraformingPlanEvaluator evaluator)
{
    // What a confirmation waits for: the plan sent to revalidate, what it reads and what the player saw of it.
    private sealed record Pending(long Version, PreviewResult? Seen, TerraformingPlan Plan, IWorldReaders Readers);

    // The strokes of each order in the queue, so that a plan can come back; the ticket of each, and the height of its
    // wall, are at the same index.
    private readonly List<IReadOnlyList<PlanStroke>> _queued = [];
    private readonly List<(CommandTicket Ticket, int WallHeight)> _queuedOrders = [];

    // The plans turned down that are not back yet, in the order their orders were applied.
    private readonly List<(IReadOnlyList<PlanStroke> Strokes, int WallHeight, ReasonCode Reason)> _waiting = [];
    private Pending? _pending;
    private ConfirmationOutcome? _outcome;
    private long _ordersGiven;

    private ToolPlan Plan => controller.Plan;

    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _queued;

    public long QueuedVersion { get; private set; }

    public bool IsRevalidating => _pending is not null;

    public ConfirmationOutcome? Outcome => _outcome is { } outcome && outcome.PlanVersion == Plan.Version ? outcome : null;

    /// <summary>Finishes the stroke in progress, and revalidates unless the view already shows a problem.</summary>
    public void Confirm()
    {
        if (_pending is not null)
        {
            return;
        }

        _outcome = null;

        // What the player saw is the preview from before the stroke in progress is finished, as with the roads.
        var shown = seen.Current is { Succeeded: true } current && current.Version == Plan.Version ? current : null;
        Plan.FinishStroke();
        if (controller.Assemble() is not { } plan)
        {
            return;
        }

        var problems = shown?.Evaluation is { } evaluation
            ? evaluation.Parts.Count(part => part.Class == PlanPartClass.NotBuildable)
            : 0;
        if (problems > 0)
        {
            _outcome = new(ConfirmationResult.Problems, Plan.Version)
            {
                ProblemCount = problems,
                Position = StartOf(plan, FirstProblem(shown!.Evaluation!)),
            };
            return;
        }

        var capture = controller.LatestCapture();
        _pending = new Pending(Plan.Version, shown, plan, capture.Readers);
        revalidation.Request(TerrainPlanController.ToolId, Plan.Version, plan, capture);
    }

    /// <summary>Called every frame: takes the revalidation and the orders that left the queue.</summary>
    public void Poll()
    {
        // Only an order of this tool can come back, so a frame with none sent asks the tracker for nothing.
        if (_queued.Count > 0)
        {
            TakeBackSettledOrders();
        }

        if (_waiting.Count > 0)
        {
            ReturnWaiting();
        }

        if (_pending is not { } pending)
        {
            return;
        }

        revalidation.Collect();
        if (revalidation.IsCalculating)
        {
            return;
        }

        _pending = null;
        if (Plan.Version == pending.Version && revalidation.LastReceived is { } answer
            && answer.Version == pending.Version)
        {
            Settle(pending, answer);
        }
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
        else if (IsWhatWasSeen(pending.Seen.Evaluation!, answer.Evaluation!))
        {
            Send(pending, answer.Evaluation!.OrderFingerprint);
        }
        else
        {
            var part = FirstDifference(pending.Seen.Evaluation!, answer.Evaluation!);
            _outcome = new(ConfirmationResult.Differs, pending.Version)
            {
                PartIndex = part,
                Position = part is { } index ? StartOf(pending.Plan, index) : null,
            };
        }
    }

    private void Send(Pending pending, PlanFingerprint revalidated)
    {
        var command = evaluator.CommandOf(pending.Plan, pending.Readers, revalidated);
        var ticket = controller.Orders.Submit(in command, new OrderLabel(TerrainPlanController.ToolId, ++_ordersGiven));
        _queued.Add([.. Plan.Strokes]);
        _queuedOrders.Add((ticket, pending.Plan.WallHeight));
        QueuedVersion++;
        Plan.TryDiscard(confirmed: true);
        _outcome = new(ConfirmationResult.Sent, Plan.Version);
    }

    private void TakeBackSettledOrders()
    {
        foreach (var order in controller.Orders.TakeSettled(TerrainPlanController.ToolId))
        {
            var index = _queuedOrders.FindIndex(queued => queued.Ticket == order.Ticket);
            if (index < 0)
            {
                continue;
            }

            var (strokes, wallHeight) = (_queued[index], _queuedOrders[index].WallHeight);
            _queued.RemoveAt(index);
            _queuedOrders.RemoveAt(index);
            QueuedVersion++;
            if (order.State == OrderState.Applied)
            {
                controller.Cancellation.Remember(order.ResultValue);
                continue;
            }

            _waiting.Add((strokes, wallHeight, order.Reason));
            SayReturned(order.Reason);
        }
    }

    // An order has a single action, so a plan turned down does not join one of another sub-tool in the tool: it waits
    // until the tool is empty. That departs from tools rule 8 only then (user decision, 2026-12-27).
    // [PREGUNTA: aplicada la recomendada] A wall waits for an empty tool also with a wall in it: a plan has one height and
    // one crown, so joining would change those of one of the two.
    private void ReturnWaiting()
    {
        var index = 0;
        while (index < _waiting.Count)
        {
            var (strokes, wallHeight, reason) = _waiting[index];
            var isWall = strokes[0].SubTool == SubTool.Wall;
            if (Plan.HasContent && (isWall || Plan.SubTool != strokes[0].SubTool))
            {
                index++;
                continue;
            }

            _waiting.RemoveAt(index);
            if (isWall)
            {
                RecallWall(wallHeight);
            }

            Plan.Return(strokes);
            SayReturned(reason);
        }
    }

    // A wall comes back alone, with its height and its sub-tool.
    // [PREGUNTA: aplicada la recomendada] Only the wall chooses its sub-tool: a fill or a trench that comes back leaves
    // that of the player, as story 089b2 asks.
    private void RecallWall(int height)
    {
        controller.Tool.Wall!.Restore(height);
        controller.Tool.Options.SubTool = SubTool.Wall;
    }

    // Said when the order is turned down, and again when a plan that waited comes back.
    private void SayReturned(ReasonCode reason) =>
        _outcome = new(ConfirmationResult.Returned, Plan.Version) { Reason = reason };

    // Not the totals of the cost: the work includes preparing stockpiles, which depends on the room left in them (tools
    // rule 4). The fingerprint of the order holds the rest of the work, the cells, the volumes and the walls; compared
    // with == because both may be missing.
    private static bool IsWhatWasSeen(PlanEvaluation seen, PlanEvaluation now) =>
        FirstDifference(seen, now) is null
        && seen.OrderFingerprint == now.OrderFingerprint;

    private static Mm2? StartOf(TerraformingPlan plan, int part) =>
        part < plan.Strokes.Length ? plan.Strokes[part].Points[0] : null;

    private static int FirstProblem(PlanEvaluation evaluation) =>
        Enumerable.Range(0, evaluation.Parts.Count)
            .First(i => evaluation.Parts[i].Class == PlanPartClass.NotBuildable);

    // Class and codes, as the fingerprint reads them; null if the parts are the same.
    private static int? FirstDifference(PlanEvaluation before, PlanEvaluation now)
    {
        var shared = Math.Min(before.Parts.Count, now.Parts.Count);
        for (var i = 0; i < shared; i++)
        {
            if (before.Parts[i].Class != now.Parts[i].Class || CodesOf(before.Parts[i]) != CodesOf(now.Parts[i]))
            {
                return i;
            }
        }

        return before.Parts.Count == now.Parts.Count ? null : shared;
    }

    private static string CodesOf(PlanPart part) =>
        string.Join('|', part.Reasons.Select(reason => reason.Code).Order(StringComparer.Ordinal));
}
