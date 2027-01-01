using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Confirms a plan of ditches: revalidates it and sends its one order, and gives the plan back if the owner turns it
/// down (tools rules 4, 8 and 27). The pattern of <see cref="TerrainConfirmation"/>, where the parts of the answer are
/// ditches and a stroke may give several.
/// </summary>
internal sealed class DitchConfirmation(
    DitchPlanController controller, PreviewQuery<DitchPlan> revalidation, OrderTracker orders)
{
    // What a confirmation waits for: the strokes sent to revalidate and what the player saw of them.
    private sealed record Pending(long Version, DitchPlanPreview? Seen, ImmutableArray<PlanStroke> Strokes);

    // An order in the queue: for each of its ditches the stroke it comes from and where it starts, and the beds it
    // will dig, for the plans traced before it is applied.
    private sealed record Order(
        CommandTicket Ticket, ImmutableArray<(int Stroke, Mm2 Start)> Ditches, ImmutableArray<DitchBedLevel> Beds);

    // The strokes and the order of each queued command are at the same index.
    private readonly List<IReadOnlyList<PlanStroke>> _queued = [];
    private readonly List<Order> _queuedOrders = [];
    private Pending? _pending;
    private ConfirmationOutcome? _outcome;
    private long _ordersGiven;

    private ToolPlan Plan => controller.Plan;

    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _queued;

    public long QueuedVersion { get; private set; }

    public IEnumerable<DitchBedLevel> QueuedBeds => _queuedOrders.SelectMany(order => order.Beds);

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
        var shown = controller.Seen is { } answer ? controller.DetailOf(answer) : null;
        Plan.FinishStroke();
        if (controller.Assemble() is not { } assembled || SayProblems(shown, assembled.Strokes))
        {
            return;
        }

        _pending = new Pending(Plan.Version, shown, assembled.Strokes);
        revalidation.Request(DitchPlanController.ToolId, Plan.Version, assembled.Plan, controller.LatestCapture());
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

    private bool SayProblems(DitchPlanPreview? shown, ImmutableArray<PlanStroke> strokes)
    {
        if (shown is null)
        {
            return false;
        }

        // Nothing to dig: a problem of the whole plan, which has no ditch to point at.
        if (shown.Traces.IsEmpty)
        {
            _outcome = new(ConfirmationResult.Problems, Plan.Version)
            {
                ProblemCount = 1,
                PartIndex = IndexInPlan(strokes[0]),
                Position = strokes[0].Points[0],
            };

            return true;
        }

        var problems = shown.Traces.Where(trace => trace.Class == PlanPartClass.NotBuildable).ToList();
        if (problems.Count == 0)
        {
            return false;
        }

        _outcome = At(ConfirmationResult.Problems, problems[0], strokes) with { ProblemCount = problems.Count };

        return true;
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
        else
        {
            var now = controller.DetailOf(answer)!;
            if (FirstDifference(pending.Seen, now) is { } changed)
            {
                _outcome = At(ConfirmationResult.Differs, changed, pending.Strokes);
            }
            else
            {
                // What was seen had ditches and no problem, and this is the same: it always has its command.
                Send(pending, now.Command!.Value, now);
            }
        }
    }

    private void Send(Pending pending, BuildDitchCommand command, DitchPlanPreview detail)
    {
        var ticket = orders.Submit(in command, new OrderLabel(DitchPlanController.ToolId, ++_ordersGiven));
        _queued.Add(pending.Strokes);
        _queuedOrders.Add(new(
            ticket,
            [.. detail.Traces.Select(trace => (trace.Source, StartOf(trace)))],
            [.. detail.Traces.SelectMany(trace => trace.Levels)]));
        QueuedVersion++;
        Plan.TryDiscard(confirmed: true);
        _outcome = new(ConfirmationResult.Sent, Plan.Version);
    }

    private void TakeBackSettledOrders()
    {
        foreach (var settled in orders.TakeSettled(DitchPlanController.ToolId))
        {
            var index = _queuedOrders.FindIndex(queued => queued.Ticket == settled.Ticket);
            if (index < 0)
            {
                continue;
            }

            var (strokes, order) = (_queued[index], _queuedOrders[index]);
            _queued.RemoveAt(index);
            _queuedOrders.RemoveAt(index);
            QueuedVersion++;
            if (settled.State != OrderState.Applied)
            {
                Return(strokes, order, settled.Reason);
            }
        }
    }

    // The whole plan comes back as one step (rule 8), pointing at the stroke of the ditch the reason names.
    private void Return(IReadOnlyList<PlanStroke> strokes, Order order, ReasonCode reason)
    {
        Plan.Return(strokes);
        _outcome = new(ConfirmationResult.Returned, Plan.Version) { Reason = reason };
        if (DitchReasons.TryRead(reason, out _, out var ditch) && ditch < order.Ditches.Length)
        {
            var (stroke, start) = order.Ditches[ditch];
            _outcome = _outcome with { PartIndex = IndexInPlan(strokes[stroke]), Position = start };
        }
    }

    private ConfirmationOutcome At(
        ConfirmationResult result, DitchTracePreview ditch, ImmutableArray<PlanStroke> strokes) =>
        new(result, Plan.Version) { PartIndex = IndexInPlan(strokes[ditch.Source]), Position = StartOf(ditch) };

    private int IndexInPlan(PlanStroke stroke) => Plan.Strokes.TakeWhile(other => other != stroke).Count();

    private static Mm2 StartOf(DitchTracePreview ditch) => ditch.Stroke.Points[0].Position;

    // Class and codes, as the fingerprint reads them, and what would be dug: a ditch over other faces, with other beds
    // or mouths is not the one seen.
    // [PREGUNTA: aplicada la recomendada] A change of any of these alone is not sent.
    private static DitchTracePreview? FirstDifference(DitchPlanPreview before, DitchPlanPreview now)
    {
        var shared = Math.Min(before.Traces.Length, now.Traces.Length);
        for (var i = 0; i < shared; i++)
        {
            if (!IsSame(before.Traces[i], now.Traces[i]))
            {
                return now.Traces[i];
            }
        }

        if (before.Traces.Length == now.Traces.Length)
        {
            return null;
        }

        return shared < now.Traces.Length ? now.Traces[shared] : before.Traces[shared];
    }

    private static bool IsSame(DitchTracePreview before, DitchTracePreview now) =>
        before.Class == now.Class
        && before.Source == now.Source
        && CodesOf(before) == CodesOf(now)
        && FacesOf(before).SequenceEqual(FacesOf(now))
        && BedsOf(before).SequenceEqual(BedsOf(now))
        && before.Order?.Profile == now.Order?.Profile;

    private static string CodesOf(DitchTracePreview ditch) =>
        string.Join('|', ditch.Findings.Select(finding => finding.Reason).Order(StringComparer.Ordinal));

    private static ImmutableArray<FaceIndex> FacesOf(DitchTracePreview ditch) => ditch.Order?.Faces ?? [];

    // Not the ground: the same bed under another ground is the same ditch.
    private static IEnumerable<Elevation> BedsOf(DitchTracePreview ditch) => ditch.Levels.Select(level => level.Bed);
}
