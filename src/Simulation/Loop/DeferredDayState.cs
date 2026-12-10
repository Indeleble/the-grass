using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Loop;

/// <summary>The day close that waits for its deferred daily steps (ADR-0002 D5).</summary>
public sealed class DeferredDayState : IHashableState
{
    public DeferredDayState(WorldTimeParameters time, int delaySteps) => throw new NotImplementedException();

    public string SystemId => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
