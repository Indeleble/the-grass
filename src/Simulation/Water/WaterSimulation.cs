using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Water;

/// <summary>Owns the cycle of the water steps: step k plans with the summary of step k − R (ADR-0001 D5).</summary>
public sealed class WaterSimulation
{
    private readonly IWaterSolver _solver;
    private readonly WaterSolverParameters _parameters;

    // The summaries already read and not yet used, oldest first. Those of the steps from _nextToRead on are still
    // in the solver: both together are always R.
    private readonly Queue<WaterChunkSummary> _unused;
    private long _nextToRead;
    private long _nextStep;

    /// <summary>Loads the snapshot into the solver, which stays owned by the caller.</summary>
    public WaterSimulation(IWaterSolver solver, WaterSolverParameters parameters, WaterSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(solver);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegative(snapshot.NextStep);
        ArgumentOutOfRangeException.ThrowIfZero(snapshot.PendingSummaries.Count);

        _solver = solver;
        _parameters = parameters;
        _unused = new Queue<WaterChunkSummary>(snapshot.PendingSummaries);
        _nextStep = snapshot.NextStep;
        _nextToRead = snapshot.NextStep;
        ReadDelaySteps = snapshot.PendingSummaries.Count;
        solver.Load(snapshot.State);
    }

    /// <summary>The world step the next <see cref="BeginStep"/> runs.</summary>
    public long NextStep => _nextStep;

    /// <summary>R: step k plans with the summary of step k − R.</summary>
    public int ReadDelaySteps { get; }

    /// <summary>Asks for the sheet at the end of the step last begun.</summary>
    public void RequestSheet() => _solver.RequestSheet(_nextStep - 1);

    /// <summary>The sheet asked for, once it has arrived.</summary>
    public bool TryTakeSheet(out WaterSheet sheet) => _solver.TryTakeSheet(out sheet);

    /// <summary>
    /// The summary of step k − R, published by the step k under way or last run; null until this instance has
    /// begun a step.
    /// </summary>
    public WaterChunkSummary? Published { get; private set; }

    /// <summary>Plans the next world step and starts it in the solver.</summary>
    public void BeginStep(WaterStepInput input)
    {
        ReadArrivedSummaries();
        if (_unused.Count == 0)
        {
            WaitForNextSummary();
        }

        var lagged = _unused.Peek();
        _solver.BeginStep(_nextStep, input, WaterSubstepPlanner.Plan(lagged, _parameters));

        // Only now: a step the solver rejects has used nothing.
        _unused.Dequeue();
        Published = lagged;
        _nextStep++;
    }

    /// <summary>Runs at most <paramref name="maxSubsteps"/> of the current step; returns how many remain.</summary>
    public int Advance(int maxSubsteps) => _solver.Advance(maxSubsteps);

    /// <summary>Blocking; only at a step boundary.</summary>
    public WaterSnapshot Export()
    {
        // First, as it is what refuses a step under way.
        var state = _solver.ExportState();
        while (_nextToRead < _nextStep)
        {
            WaitForNextSummary();
        }

        return new WaterSnapshot(_nextStep, state, Array.AsReadOnly(_unused.ToArray()));
    }

    // Reading them as they arrive keeps the solver from holding them; the order of use does not change.
    private void ReadArrivedSummaries()
    {
        while (_nextToRead < _nextStep && _solver.TryTakeSummary(_nextToRead, out var summary))
        {
            _unused.Enqueue(summary);
            _nextToRead++;
        }
    }

    private void WaitForNextSummary()
    {
        _unused.Enqueue(_solver.WaitSummary(_nextToRead));

        // After the wait: one the solver refuses has not been read.
        _nextToRead++;
    }
}
