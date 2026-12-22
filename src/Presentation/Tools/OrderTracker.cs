using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Follows each order of the player from the queue to what became of it (tools rule 8). It only knows the orders
/// given through it, and it belongs to the view thread.
/// </summary>
public sealed class OrderTracker(IPlayerCommandInbox inbox)
{
    private readonly List<TrackedOrder> _queued = [];

    // In the order they settled, until their tool takes them.
    private readonly List<TrackedOrder> _settled = [];

    /// <summary>The orders not applied yet, in the order they were given.</summary>
    public IReadOnlyList<TrackedOrder> Queued => _queued;

    public CommandTicket Submit<TCommand>(in TCommand command, OrderLabel label)
        where TCommand : struct
    {
        var ticket = inbox.Submit(in command);
        _queued.Add(new TrackedOrder(ticket, label, OrderState.Queued));
        return ticket;
    }

    /// <summary>
    /// False if the order is not queued here, or was already sealed with a step: it stays queued until its outcome is
    /// read.
    /// </summary>
    public bool TryWithdraw(CommandTicket ticket)
    {
        var index = IndexOf(ticket);
        if (index < 0 || !inbox.TryWithdraw(ticket))
        {
            return false;
        }

        Settle(index, _queued[index] with { State = OrderState.Withdrawn });
        return true;
    }

    /// <summary>Takes what the orders gave. Called once with every publication.</summary>
    public void Read(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        foreach (var outcome in publication.Events<CommandOutcome>())
        {
            var index = IndexOf(outcome.Ticket);
            if (index >= 0)
            {
                Settle(index, _queued[index] with
                {
                    State = outcome.Applied ? OrderState.Applied : OrderState.Rejected,
                    Reason = outcome.Reason,
                    ResultValue = outcome.ResultValue,
                });
            }
        }
    }

    /// <summary>
    /// Hands a tool, once, its orders that have left the queue, in the order they did: those of a step in the order of
    /// application, so that the plans that come back do so in it.
    /// </summary>
    public IReadOnlyList<TrackedOrder> TakeSettled(string toolId)
    {
        // A tool asks every frame while an order of it is queued, so a frame with nothing settled reserves nothing. The
        // lambdas live in another method: their closure is created on entering the method that captures toolId.
        if (_settled.Count == 0)
        {
            return Array.Empty<TrackedOrder>();
        }

        return Take(toolId);
    }

    private List<TrackedOrder> Take(string toolId)
    {
        var taken = _settled.FindAll(order => order.Label.ToolId == toolId);
        _settled.RemoveAll(order => order.Label.ToolId == toolId);
        return taken;
    }

    private int IndexOf(CommandTicket ticket) => _queued.FindIndex(order => order.Ticket == ticket);

    private void Settle(int index, TrackedOrder settled)
    {
        _queued.RemoveAt(index);
        _settled.Add(settled);
    }
}
