using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Loop;

/// <summary>Runs the steps on the caller's thread as they are authorized, for SimCli and the tests.</summary>
public sealed class InlineSimulationRunner(SimulationWorld world) : ISimulationRunner
{
    private readonly Queue<StepResult> _results = [];

    public void Authorize(long upToStep)
    {
        while (world.StepCount < upToStep)
        {
            _results.Enqueue(world.RunStep());
        }
    }

    // Authorizing runs the steps before it returns, so there is never one left to take back.
    public void RevokeNotStarted()
    {
    }

    public bool TryTakeResult(out StepResult result) => _results.TryDequeue(out result);

    public ulong HashState() => world.ComputeHash().Total;

    // The caller is the simulation thread: whoever asks from inside a step goes through SimulationWorld.AtBoundary.
    public T RunBetweenSteps<T>(Func<T> action) => action();
}
