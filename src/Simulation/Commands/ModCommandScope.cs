using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// One call to a mod (ADR-0003 D10): what the mod sends through its sink meanwhile is held, and only reaches
/// the queue on <see cref="Commit"/>. Disposing of a call that was not committed, because the mod threw or the
/// caller found it over budget, drops what it sent and gives its sequence numbers back.
/// </summary>
public sealed class ModCommandScope : IDisposable
{
    private readonly CommandQueue _queue;
    private readonly CommandTypeRegistry _types;
    private readonly CommandSink _sink;
    private readonly long _sequenceBefore;
    private readonly List<IHeldCommand> _held = [];
    private bool _isClosed;

    private ModCommandScope(CommandQueue queue, CommandTypeRegistry types, CommandSink sink)
    {
        _queue = queue;
        _types = types;
        _sink = sink;
        _sequenceBefore = sink.StartHolding(this);
    }

    private interface IHeldCommand
    {
        void SendTo(CommandQueue queue);
    }

    /// <summary>
    /// Opens a call of <paramref name="modId"/>; <paramref name="types"/> is the registry of
    /// <paramref name="queue"/>. Throws <see cref="InvalidOperationException"/> while that mod has another call
    /// open.
    /// </summary>
    public static ModCommandScope Open(CommandQueue queue, CommandTypeRegistry types, string modId) =>
        new(queue, types, (CommandSink)queue.SinkForMod(modId));

    /// <summary>
    /// Sends everything held and ends the call. Throws <see cref="InvalidOperationException"/> if it had already
    /// ended.
    /// </summary>
    public void Commit()
    {
        if (_isClosed)
        {
            throw new InvalidOperationException("The mod call has already ended.");
        }

        // Ended before sending: if the queue refuses a command, which is a defect of the game, disposing must not
        // give back the numbers of those already sent.
        _isClosed = true;
        _sink.StopHolding();
        foreach (var command in _held)
        {
            command.SendTo(_queue);
        }
    }

    public void Dispose()
    {
        if (_isClosed)
        {
            return;
        }

        _isClosed = true;
        _sink.StopHolding(_sequenceBefore);
    }

    // The shape is checked now, so that a command that cannot be sent throws inside the call of its mod.
    internal void Hold<TCommand>(CommandTicket ticket, in TCommand command)
        where TCommand : struct
    {
        _types.CheckShape(ticket.Origin, in command);
        _held.Add(new HeldCommand<TCommand>(ticket, command));
    }

    private sealed class HeldCommand<TCommand>(CommandTicket ticket, TCommand command) : IHeldCommand
        where TCommand : struct
    {
        public void SendTo(CommandQueue queue) => queue.Enqueue(ticket, in command);
    }
}
