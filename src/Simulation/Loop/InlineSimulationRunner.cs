using System;

namespace TheGrass.Simulation.Loop;

/// <summary>Runs the steps on the caller's thread as they are authorized, for SimCli and the tests.</summary>
public sealed class InlineSimulationRunner(SimulationWorld world) : ISimulationRunner
{
    private readonly SimulationWorld _world = world;

    public void Authorize(long upToStep) => throw new NotImplementedException();

    public void RevokeNotStarted() => throw new NotImplementedException();

    public bool TryTakeResult(out StepResult result) => throw new NotImplementedException();

    public ulong HashState() => throw new NotImplementedException();
}
