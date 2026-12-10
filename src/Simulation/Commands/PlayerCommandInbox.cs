using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The only way the player's orders reach the simulation (ADR-0003 D8). An order is queued until the next step
/// starts, which seals it. Safe to call from any thread.
/// </summary>
public interface IPlayerCommandInbox
{
    /// <summary>How many orders are queued: given, not yet sealed with a step.</summary>
    int QueuedCount { get; }

    /// <summary>
    /// Queues an order. One that cannot be sent throws and spends no number. The sequence of the ticket names
    /// the order for <see cref="TryWithdraw"/> and for its outcome; it is not the sequence of its
    /// <see cref="CommandKey"/>, which is given at sealing so that a withdrawn order leaves no gap.
    /// </summary>
    CommandTicket Submit<TCommand>(in TCommand command)
        where TCommand : struct;

    IPlayerCommandBatch BeginBatch();

    /// <summary>Takes a queued order away. False if it is not queued, because it was sealed or never was.</summary>
    bool TryWithdraw(CommandTicket ticket);
}

internal sealed class PlayerCommandInbox(CommandQueue queue) : IPlayerCommandInbox
{
    // The player is a single emitter, so its index never depends on what is loaded.
    private static readonly EmitterId _player = new(0);

    private readonly object _gate = new();

    // In order of arrival.
    private readonly List<PlayerOrder> _queued = [];

    // Only names orders while the game runs: it is neither state nor part of any key.
    private long _lastTicket;

    // The player's sequence counter, which is state: only a sealed order moves it.
    private long _lastSequence;

    public int QueuedCount
    {
        get
        {
            lock (_gate)
            {
                return _queued.Count;
            }
        }
    }

    public CommandTicket Submit<TCommand>(in TCommand command)
        where TCommand : struct =>
        Accept([Prepare(in command)])[0];

    public IPlayerCommandBatch BeginBatch() => new PlayerCommandBatch(this);

    public bool TryWithdraw(CommandTicket ticket)
    {
        lock (_gate)
        {
            for (var index = 0; index < _queued.Count; index++)
            {
                if (_queued[index].Ticket == ticket)
                {
                    _queued.RemoveAt(index);
                    return true;
                }
            }

            return false;
        }
    }

    // Checked on the caller's thread, so that a command that cannot be sent throws where it was given.
    internal PlayerOrder Prepare<TCommand>(in TCommand command)
        where TCommand : struct
    {
        queue.CheckSendable(CommandOrigin.Player, in command);
        return new PlayerOrder<TCommand>(command);
    }

    // Under a single lock, so that no cut falls between two of them and their numbers are consecutive.
    internal ImmutableArray<CommandTicket> Accept(IReadOnlyList<PlayerOrder> orders)
    {
        var tickets = ImmutableArray.CreateBuilder<CommandTicket>(orders.Count);
        lock (_gate)
        {
            foreach (var order in orders)
            {
                order.Ticket = new CommandTicket(CommandOrigin.Player, _player, checked(++_lastTicket));
                _queued.Add(order);
                tickets.Add(order.Ticket);
            }
        }

        return tickets.MoveToImmutable();
    }

    // The orders still queued, in order and without a number: they have none until they are sealed.
    internal void WriteQueued(CommandCodecs codecs, ICanonicalWriter writer)
    {
        lock (_gate)
        {
            writer.WriteCount(_queued.Count);
            foreach (var order in _queued)
            {
                order.Write(codecs, writer);
            }
        }
    }

    // What a save held. The orders get a new ticket: the one they had is not saved.
    internal void Restore(long lastSequence, IReadOnlyList<PlayerOrder> orders)
    {
        lock (_gate)
        {
            _lastSequence = lastSequence;
            _queued.Clear();
            Accept(orders);
        }
    }

    // The cut at the start of a step: what is queued now is sealed with it.
    internal void SealQueued()
    {
        lock (_gate)
        {
            foreach (var order in _queued)
            {
                order.SendTo(queue, checked(++_lastSequence));
            }

            _queued.Clear();
        }
    }
}

internal abstract class PlayerOrder
{
    public CommandTicket Ticket { get; set; }

    public abstract void SendTo(CommandQueue queue, long sequence);

    public abstract void Write(CommandCodecs codecs, ICanonicalWriter writer);
}

internal sealed class PlayerOrder<TCommand>(TCommand command) : PlayerOrder
    where TCommand : struct
{
    public override void SendTo(CommandQueue queue, long sequence) => queue.Enqueue(Ticket, sequence, in command);

    public override void Write(CommandCodecs codecs, ICanonicalWriter writer) => codecs.Write(in command, writer);
}
