using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// A step and everything of the state that enters its hash (ADR-0002 D11). Every runner goes through it, so that
/// they all hash the same state on the same steps.
/// </summary>
public sealed class SimulationWorld : ISteppedWorld
{
    // 12:00 of world time; with 24:00, the fixed points of the hash (partida/tiempo, CA-20).
    private const int Noon = 12 * 3_600;

    private readonly SimulationStep _step;
    private readonly StateHasher _hasher;

    /// <summary>
    /// <paramref name="systems"/> are every system and mod with state. The clock, the command queue and the
    /// deferred day of <paramref name="step"/> are added here, so that no caller can leave them out.
    /// </summary>
    public SimulationWorld(SimulationStep step, CommandCodecs codecs, IEnumerable<IHashableState> systems)
    {
        _step = step;
        List<IHashableState> all = [.. systems, new ClockState(step), new CommandQueueState(step.Commands, codecs)];
        if (step.Deferred is { } deferred)
        {
            all.Add(deferred);
        }

        _hasher = new StateHasher(all);
    }

    public long StepCount => _step.StepCount;

    /// <summary>The hash of the state as it is; call it between two steps.</summary>
    public StateHash ComputeHash() => _hasher.Compute();

    StepResult ISteppedWorld.RunStep() => RunStep();

    internal IReadOnlyList<Saving.ISavableState> SavableStates() => throw new System.NotImplementedException();

    internal StepResult RunStep()
    {
        _step.Run();

        var secondOfDay = _step.DateAt(StepCount).SecondOfDay;
        var closedDay = secondOfDay == 0;
        var hash = closedDay || secondOfDay == Noon ? ComputeHash() : null;
        return new StepResult(StepCount, HasNewCriticalAlert: false, closedDay, hash);
    }

    // The version of DetMath is state: another one gives other results from the same counters (ADR-0004 D11).
    private sealed class ClockState(SimulationStep step) : IHashableState
    {
        public string SystemId => "loop.clock";

        public void WriteState(ICanonicalWriter writer)
        {
            writer.Write(step.StepCount);
            writer.Write(DetMath.Version);
        }
    }
}
