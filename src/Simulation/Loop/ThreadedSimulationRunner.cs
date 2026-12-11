using System;

namespace TheGrass.Simulation.Loop;

/// <summary>Runs the authorized steps one after another on a thread of its own (ADR-0002 D7).</summary>
public sealed class ThreadedSimulationRunner : ISimulationRunner, IDisposable
{
    public ThreadedSimulationRunner(SimulationWorld world)
        : this((ISteppedWorld)world)
    {
    }

    internal ThreadedSimulationRunner(ISteppedWorld world) => throw new NotImplementedException();

    public void Authorize(long upToStep) => throw new NotImplementedException();

    public void RevokeNotStarted() => throw new NotImplementedException();

    public bool TryTakeResult(out StepResult result) => throw new NotImplementedException();

    public ulong HashState() => throw new NotImplementedException();

    /// <summary>Blocks until the thread has nothing left that it may run.</summary>
    internal void WaitUntilIdle() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
