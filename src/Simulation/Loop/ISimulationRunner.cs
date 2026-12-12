using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Loop;

/// <summary>What running a step gave (ADR-0002, interfaces).</summary>
/// <param name="Step">Number of the step, counted from 1.</param>
/// <param name="HasNewCriticalAlert">False until the alerts system exists to raise it.</param>
/// <param name="ClosedDay">True if the step ended at 24:00.</param>
/// <param name="Hash">
/// The state hash taken after phase 6, only on the steps that end at 12:00 or 24:00 (ADR-0002 D11).
/// </param>
public readonly record struct StepResult(long Step, bool HasNewCriticalAlert, bool ClosedDay, StateHash? Hash);

/// <summary>What a runner needs from the world it steps.</summary>
internal interface ISteppedWorld
{
    long StepCount { get; }

    StepResult RunStep();

    StateHash ComputeHash();
}

/// <summary>
/// Runs the steps the host authorizes. The inline and the threaded implementations give the same hash.
/// </summary>
public interface ISimulationRunner
{
    void Authorize(long upToStep);

    /// <summary>Takes back the steps not started yet, as a pause does.</summary>
    void RevokeNotStarted();

    /// <summary>Gives the results in step order, each of them once.</summary>
    bool TryTakeResult(out StepResult result);

    /// <summary>The total hash of the state as it is between two steps.</summary>
    ulong HashState();

    /// <summary>
    /// Runs the action on the simulation thread between two steps, in a pause too, and waits for it (ADR-0029 D9).
    /// What the action throws reaches the caller.
    /// </summary>
    T RunBetweenSteps<T>(Func<T> action);
}
