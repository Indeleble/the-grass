using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// Several orders that enter one and the same step, with consecutive sequences and an outcome each
/// (ADR-0003 D6). It is built by one thread; nothing of it reaches the inbox before <see cref="Deliver"/>.
/// </summary>
public interface IPlayerCommandBatch
{
    /// <summary>
    /// Adds an order. One that cannot be sent throws and spoils the whole batch. Throws
    /// <see cref="InvalidOperationException"/> on a batch already delivered or spoilt.
    /// </summary>
    void Add<TCommand>(in TCommand command)
        where TCommand : struct;

    /// <summary>
    /// Queues every order and returns their tickets in the order added. Throws
    /// <see cref="InvalidOperationException"/> on a batch already delivered or spoilt.
    /// </summary>
    ImmutableArray<CommandTicket> Deliver();
}

internal sealed class PlayerCommandBatch(PlayerCommandInbox inbox) : IPlayerCommandBatch
{
    private readonly List<PlayerOrder> _orders = [];
    private bool _isClosed;

    public void Add<TCommand>(in TCommand command)
        where TCommand : struct
    {
        RejectIfClosed();

        // Closed while the order is checked, so that it stays closed if the check throws.
        _isClosed = true;
        _orders.Add(inbox.Prepare(in command));
        _isClosed = false;
    }

    public ImmutableArray<CommandTicket> Deliver()
    {
        RejectIfClosed();
        _isClosed = true;
        return inbox.Accept(_orders);
    }

    private void RejectIfClosed()
    {
        if (_isClosed)
        {
            throw new InvalidOperationException(
                "The batch takes nothing more: it was delivered or one of its orders could not be sent.");
        }
    }
}
