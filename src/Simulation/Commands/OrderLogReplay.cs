using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// Gives the orders of a log back to the player's inbox, each in its step (ADR-0003 D8). From the same initial
/// state, which includes the player's sequence counter, they get the sequences they had.
/// </summary>
public sealed class OrderLogReplay
{
    private readonly ImmutableArray<LoggedOrder> _orders;
    private int _next;

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> on a log whose step goes back or whose sequence does not
    /// grow, which no game can have written.
    /// </summary>
    public OrderLogReplay(IEnumerable<LoggedOrder> orders)
    {
        _orders = [.. orders];
        for (var index = 1; index < _orders.Length; index++)
        {
            var (previous, order) = (_orders[index - 1], _orders[index]);
            if (order.Step < previous.Step || order.Sequence <= previous.Sequence)
            {
                throw new InvalidOperationException(
                    $"Order log is out of order: step {order.Step}, sequence {order.Sequence} follows "
                    + $"step {previous.Step}, sequence {previous.Sequence}.");
            }
        }
    }

    /// <summary>
    /// Queues the orders of <paramref name="step"/>; call it before the phase 1 of every step, in turn. Throws
    /// <see cref="InvalidOperationException"/> if an order of an earlier step was never fed.
    /// </summary>
    public void FeedStep(long step, IPlayerCommandInbox inbox)
    {
        if (_next < _orders.Length && _orders[_next].Step < step)
        {
            throw new InvalidOperationException(
                $"Order log replay is at step {step} and never fed the order of step {_orders[_next].Step}.");
        }

        for (; _next < _orders.Length && _orders[_next].Step == step; _next++)
        {
            _orders[_next].SubmitTo(inbox);
        }
    }
}
