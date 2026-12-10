using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Commands;

/// <summary>What the command queue holds that affects the future.</summary>
public sealed class CommandQueueState : IHashableState
{
    public CommandQueueState(CommandQueue queue, CommandCodecs codecs)
    {
    }

    public string SystemId => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
