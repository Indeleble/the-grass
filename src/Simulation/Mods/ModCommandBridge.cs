using System;
using System.Collections.Generic;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Mods;

public sealed class ModCommandBridge : ICommandResults
{
    public ModCommandBridge(CommandQueue queue, string modId, IReadOnlyDictionary<ReasonCode, string> reasonIds)
    {
    }

    public ModCommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct => throw new NotImplementedException();

    public bool TryGet(ModCommandTicket ticket, out ModCommandResult result) => throw new NotImplementedException();
}
