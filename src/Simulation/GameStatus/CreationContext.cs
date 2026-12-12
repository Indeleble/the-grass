using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Session;

internal sealed class CreationContext(CreationRequest request) : ICreationContext
{
    public CreationRequest Request { get; } = request;

    public ICommandSink Commands => throw new NotImplementedException();

    public ICommandOutcomes Outcomes => throw new NotImplementedException();

    public bool ApplyPendingCommands() => throw new NotImplementedException();
}
