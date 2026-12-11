using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;

namespace TheGrass.Presentation.Time;

/// <summary>
/// The clock of steps (partida/tiempo, «when a step ends»): each step takes a stretch of the injected clock,
/// is authorized when it starts and published when it ends. It never waits for the frames.
/// </summary>
public sealed class StepClock
{
    /// <param name="stepCap">Most steps authorized and not finished; null for the one of ADR-0002 D8.</param>
    public StepClock(
        StepPlanner planner, ISimulationRunner runner, IRealTimeSource time, Calendar calendar, int? stepCap = null) =>
        throw new NotImplementedException();

    /// <summary>One frame: runs the steps due, publishes those ended and only then takes the inputs.</summary>
    /// <returns>The results published in this frame, in step order.</returns>
    public IReadOnlyList<StepResult> Frame(params TimeInput[] inputs) => throw new NotImplementedException();
}
