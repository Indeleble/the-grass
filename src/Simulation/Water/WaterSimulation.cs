using System;

namespace TheGrass.Simulation.Water;

/// <summary>Owns the cycle of the water steps: step k plans with the summary of step k − R (ADR-0001 D5).</summary>
public sealed class WaterSimulation
{
    /// <summary>Loads the snapshot into the solver, which stays owned by the caller.</summary>
    public WaterSimulation(IWaterSolver solver, WaterSolverParameters parameters, WaterSnapshot snapshot) =>
        throw new NotImplementedException();

    /// <summary>
    /// The summary of step k − R, published by the step k under way or last run; null until this instance has
    /// begun a step.
    /// </summary>
    public WaterChunkSummary? Published => throw new NotImplementedException();

    /// <summary>Plans the next world step and starts it in the solver.</summary>
    public void BeginStep(WaterStepInput input) => throw new NotImplementedException();

    /// <summary>Runs at most <paramref name="maxSubsteps"/> of the current step; returns how many remain.</summary>
    public int Advance(int maxSubsteps) => throw new NotImplementedException();

    /// <summary>Blocking; only at a step boundary.</summary>
    public WaterSnapshot Export() => throw new NotImplementedException();
}
