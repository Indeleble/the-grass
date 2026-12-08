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
    CommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct;
}

internal sealed class CommandSink : ICommandSink
{
    public CommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct => throw new NotImplementedException();
}
