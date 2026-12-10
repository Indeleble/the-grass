using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Loop;

/// <summary>Runs the world one step at a time, in the phases of ADR-0002 D2.</summary>
public sealed class SimulationStep
{
    public SimulationStep(
        WorldTimeParameters time,
        CommandQueue commands,
        IEnumerable<IStepProcess> processes,
        IStepPublisher? publisher = null)
    {
    }

    /// <summary>Steps completed. Set it to resume a game; it adds a step when phase 2 ends.</summary>
    public long StepCount { get; init; }

    // Skeleton: no phase runs yet.
    public void Run() => _ = StepCount;
}
