using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace TheGrass.Simulation.Commands;

/// <summary>An order that gave another result when it was repeated.</summary>
/// <param name="Replayed">Null if the repeated game holds no order of that step and sequence.</param>
public readonly record struct OrderDifference(long Step, long Sequence, OrderResult Recorded, OrderResult? Replayed);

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

    /// <summary>How many orders of the log have been fed.</summary>
    public int FedCount => _next;

    /// <summary>How many orders wait for a later step.</summary>
    public int LeftCount => _orders.Length - _next;

    /// <summary>How many of the orders fed have an <see cref="OrderResult.Unknown"/> result in the log.</summary>
    public int WithoutResultCount => _orders.Take(_next).Count(order => order.Result == OrderResult.Unknown);

    /// <summary>
    /// The orders fed so far that did not give in <paramref name="replayed"/> what they gave in the log, in their
    /// order; call it once their steps have run. One whose result the log does not know only differs if it is missing.
    /// </summary>
    public IReadOnlyList<OrderDifference> DifferencesIn(OrderLog replayed)
    {
        ArgumentNullException.ThrowIfNull(replayed);

        // Only looked up, never iterated.
        var results = replayed.Orders.ToDictionary(order => (order.Step, order.Sequence), order => order.Result);
        var differences = new List<OrderDifference>();
        foreach (var order in _orders.Take(_next))
        {
            var found = results.TryGetValue((order.Step, order.Sequence), out var result);
            if (!found || (order.Result != OrderResult.Unknown && result != order.Result))
            {
                differences.Add(new OrderDifference(order.Step, order.Sequence, order.Result, found ? result : null));
            }
        }

        return differences;
    }
}
