using TheGrass.Simulation.Commands;

namespace TheGrass.Presentation.Tools;

/// <summary>Who gave an order: the tool and the plan it confirmed.</summary>
public readonly record struct OrderLabel(string ToolId, long PlanId);

public enum OrderState
{
    /// <summary>Waiting for the next step, which a paused game does not run.</summary>
    Queued,
    Applied,
    Rejected,
    Withdrawn,
}

/// <summary>One order of the player as the view knows it.</summary>
public sealed record TrackedOrder(CommandTicket Ticket, OrderLabel Label, OrderState State)
{
    /// <summary>Why it was turned down; none unless <see cref="OrderState.Rejected"/>.</summary>
    public ReasonCode Reason { get; init; }

    /// <summary>What applying it gave, such as the id of what was made; 0 unless applied.</summary>
    public long ResultValue { get; init; }
}
