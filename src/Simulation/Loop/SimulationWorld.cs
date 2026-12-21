using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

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
    private readonly IHashableState[] _states;
    private readonly Queue<Action> _waitingForBoundary = [];
    private bool _isStepping;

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

        _states = [.. all];
        _hasher = new StateHasher(_states);
    }

    public long StepCount => _step.StepCount;

    /// <summary>The hash of the state as it is; call it between two steps.</summary>
    public StateHash ComputeHash() => _hasher.Compute();

    StepResult ISteppedWorld.RunStep() => RunStep();

    /// <summary>
    /// Publishes the last step again for a view that changed its interest, without running a step or changing the
    /// state (ADR-0024 D5). Only for the simulation thread: the others go through
    /// <see cref="ISimulationRunner.RunBetweenSteps"/>. Returns false if there was nothing to publish.
    /// </summary>
    internal bool PublishBetweenSteps() => _step.PublishBetweenSteps();

    /// <summary>
    /// Every state of the world, in ordinal order of the system ids. Throws
    /// <see cref="InvalidOperationException"/> if one of them cannot be saved.
    /// </summary>
    internal IReadOnlyList<ISavableState> SavableStates() => _states
        .Select(state => state as ISavableState
            ?? throw new InvalidOperationException($"System '{state.SystemId}' cannot be saved."))
        .OrderBy(state => state.SystemId, StringComparer.Ordinal)
        .ToArray();

    /// <summary>
    /// Runs the action now if no step is running, and otherwise when the running one ends. Only for the simulation
    /// thread, as its queue is not synchronised: the others go through <see cref="ISimulationRunner.RunBetweenSteps"/>.
    /// </summary>
    internal void AtBoundary(Action action)
    {
        if (_isStepping)
        {
            _waitingForBoundary.Enqueue(action);
            return;
        }

        action();
    }

    internal StepResult RunStep()
    {
        _isStepping = true;
        _step.Run();
        _isStepping = false;
        while (_waitingForBoundary.TryDequeue(out var action))
        {
            action();
        }

        var secondOfDay = _step.DateAt(StepCount).SecondOfDay;
        var closedDay = secondOfDay == 0;
        var hash = closedDay || secondOfDay == Noon ? ComputeHash() : null;
        return new StepResult(StepCount, HasNewCriticalAlert: false, closedDay, hash);
    }

    internal const string ClockSystemId = "loop.clock";
    internal const int ClockStateVersion = 2;

    /// <summary>
    /// The calendar a saved clock holds, which the mounting needs before anything is imported. Throws
    /// <see cref="InvalidDataException"/> on a state that is too short.
    /// </summary>
    internal static (int DaysPerSeason, int StartSecondOfDay) SavedCalendar(ReadOnlyMemory<byte> clockState)
    {
        var reader = new CanonicalReader(clockState);
        reader.ReadInt64();
        reader.ReadInt32();
        return (reader.ReadInt32(), reader.ReadInt32());
    }

    // The version of DetMath is state: another one gives other results from the same counters (ADR-0004 D11). So is
    // the calendar, which rules over that of data/ (ADR-0012 D3).
    private sealed class ClockState(SimulationStep step) : ISavableState
    {
        public string SystemId => ClockSystemId;

        public int StateVersion => ClockStateVersion;

        public void WriteState(ICanonicalWriter writer)
        {
            writer.Write(step.StepCount);
            writer.Write(DetMath.Version);
            writer.Write(step.Time.DaysPerSeason);
            writer.Write(step.Time.StartSecondOfDay);
        }

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
        {
            this.ThrowIfUnreadable(savedStateVersion, oldestReadable: ClockStateVersion);
            var steps = reader.ReadInt64();

            // The saved version of DetMath is read and dropped: the state loads all the same (ADR-0012 D10).
            reader.ReadInt32();
            var calendar = (reader.ReadInt32(), reader.ReadInt32());
            if (calendar != (step.Time.DaysPerSeason, step.Time.StartSecondOfDay))
            {
                throw new InvalidDataException($"System '{SystemId}' was saved with another calendar.");
            }

            if (steps < 0)
            {
                throw new InvalidDataException($"System '{SystemId}' cannot load a step count of {steps}.");
            }

            step.Resume(steps);
        }

        public void RebuildDerived(ILoadContext context)
        {
        }
    }
}
