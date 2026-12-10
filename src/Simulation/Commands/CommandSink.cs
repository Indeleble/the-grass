using System;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// Names one command. The emitter index is only meaningful within the running game, because adding or removing
/// a mod moves the ones after it: whatever is saved has to name the emitter by its text id (ADR-0003 D4).
/// Sequences start at 1, so the default value names no command.
/// </summary>
public readonly record struct CommandTicket(CommandOrigin Origin, EmitterId Emitter, long Sequence);

/// <summary>The only way a system or a mod sends commands: bound to its emitter (ADR-0003 D10).</summary>
public interface ICommandSink
{
    /// <summary>
    /// Sends a command to apply in phase 1 of the next step. A command that cannot be sent throws, leaves
    /// nothing queued and spends no sequence number.
    /// </summary>
    CommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct;
}

internal sealed class CommandSink(CommandQueue queue, CommandOrigin origin, EmitterId emitter) : ICommandSink
{
    private long _lastSequence;
    private ModCommandScope? _openCall;

    internal EmitterId Emitter => emitter;

    // The count is state: it is set when a save is loaded.
    internal void RestoreCount(long lastSequence) => _lastSequence = lastSequence;

    /// <summary>True while a call of this mod is open.</summary>
    internal bool IsHolding => _openCall is not null;

    public CommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct
    {
        var ticket = new CommandTicket(origin, emitter, checked(_lastSequence + 1));
        if (_openCall is null)
        {
            queue.Enqueue(ticket, in command);
        }
        else
        {
            _openCall.Hold(ticket, in command);
        }

        _lastSequence = ticket.Sequence;
        return ticket;
    }

    // Returns the count to go back to if the call is discarded.
    internal long StartHolding(ModCommandScope call)
    {
        if (_openCall is not null)
        {
            throw new InvalidOperationException("This mod already has a call open.");
        }

        _openCall = call;
        return _lastSequence;
    }

    internal void StopHolding() => _openCall = null;

    internal void StopHolding(long sequenceToGoBackTo)
    {
        _lastSequence = sequenceToGoBackTo;
        StopHolding();
    }
}
