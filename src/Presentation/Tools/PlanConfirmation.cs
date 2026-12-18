using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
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

    /// <summary>An order was turned down or withdrawn and its plan is back in the tool.</summary>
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

    public ToolPlan Plan { get; } = plan;

    public RoadPlanAssembler Assembler { get; } = assembler;

    public ConfirmationPorts Ports { get; } = ports;

    public OrderTracker Orders { get; } = orders;

    public bool IsConfirming => throw new NotImplementedException();

    /// <summary>What the last confirmation gave, until the player confirms again or changes the plan.</summary>
    public ConfirmationOutcome? Outcome => throw new NotImplementedException();

    public void Confirm() => throw new NotImplementedException();

    /// <summary>Called every frame: takes the revalidation and the orders that left the queue.</summary>
    public void Poll() => throw new NotImplementedException();

    /// <returns>Where to take the view for the next problem, or warning if there is no problem; null if none.</returns>
    public Mm2? NextProblem() => throw new NotImplementedException();
}
