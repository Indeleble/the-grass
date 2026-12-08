using System;
using System.Diagnostics.CodeAnalysis;

namespace TheGrass.Simulation.Commands;

/// <summary>The single queue of pending commands (ADR-0003 D3).</summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "ADR-0003 D3.")]
public sealed class CommandQueue
{
    public CommandQueue(CommandTypeRegistry types, EmitterTable emitters) => throw new NotImplementedException();

    public void RegisterHandler<TCommand>(ICommandHandler<TCommand> handler)
        where TCommand : struct => throw new NotImplementedException();

    public ICommandSink SinkForSystem(string textId) => throw new NotImplementedException();

    public ICommandSink SinkForMod(string textId) => throw new NotImplementedException();

    public void ApplyPending(long step) => throw new NotImplementedException();
}
