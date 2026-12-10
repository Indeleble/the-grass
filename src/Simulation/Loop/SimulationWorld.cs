using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Loop;

/// <summary>A step and everything of the state that enters its hash (ADR-0002 D11).</summary>
public sealed class SimulationWorld
{
    public SimulationWorld(SimulationStep step, CommandCodecs codecs, IEnumerable<IHashableState> systems)
    {
    }

    public long StepCount => throw new NotImplementedException();

    public StateHash ComputeHash() => throw new NotImplementedException();
}
