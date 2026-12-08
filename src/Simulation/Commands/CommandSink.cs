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

    public CommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct
    {
        var ticket = new CommandTicket(origin, emitter, checked(_lastSequence + 1));
        queue.Enqueue(ticket, in command);
        _lastSequence = ticket.Sequence;
        return ticket;
    }
}
