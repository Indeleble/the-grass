using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Water;

/// <summary>Owns the cycle of the water steps: step k plans with the summary of step k − R (ADR-0001 D5).</summary>
public sealed class WaterSimulation
{
    private readonly IWaterSolver _solver;
    private readonly WaterSolverParameters _parameters;

    // The summaries already read and not yet used, oldest first. Those of the steps from _nextToRead on are still
    // in the solver: both together are always R.
    private readonly Queue<WaterChunkSummary> _unused = new();

    // The faces with channel the solver has: the planner takes the shortest of them, and the depth of those the
    // summary does not bring yet (ADR-0020 D4).
    private ChannelLengths _channels = ChannelLengths.None;
    private long _nextToRead;
    private long _nextStep;

    /// <summary>Loads the snapshot into the solver, which stays owned by the caller.</summary>
    public WaterSimulation(IWaterSolver solver, WaterSolverParameters parameters, WaterSnapshot snapshot)
        : this(solver, parameters, snapshot, [])
    {
    }

    /// <summary>
    /// As the other constructor, for a game whose systems withdraw water: <paramref name="systemIds"/> gives the text
    /// id of each system, at the position of its number in the requests.
    /// </summary>
    public WaterSimulation(
        IWaterSolver solver, WaterSolverParameters parameters, WaterSnapshot snapshot, IReadOnlyList<string> systemIds)
    {
        ArgumentNullException.ThrowIfNull(solver);
        ArgumentNullException.ThrowIfNull(parameters);

        _solver = solver;
        _parameters = parameters;
        Ledger = new WaterLedger(systemIds);
        MinChannelFaceLengthCm = ChannelQuantisation.MinLengthCm(parameters.MinChannelFaceLengthMetres);
        Load(snapshot);
    }

    /// <summary>The water withdrawn and not yet returned, by system (hydrology, rule 12).</summary>
    public WaterLedger Ledger { get; }

    /// <summary>A shorter channel face goes to the solver with this length (ADR-0020, note of 2026-12-29).</summary>
    internal int MinChannelFaceLengthCm { get; }

    /// <summary>The world step the next <see cref="BeginStep"/> runs.</summary>
    public long NextStep => _nextStep;

    /// <summary>R: step k plans with the summary of step k − R. A loaded game keeps the R it was saved with.</summary>
    public int ReadDelaySteps { get; private set; }

    /// <summary>Replaces what the water continues from, at a step boundary: a new game or a load.</summary>
    internal void Load(WaterSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegative(snapshot.NextStep);
        ArgumentOutOfRangeException.ThrowIfZero(snapshot.PendingSummaries.Count);

        Ledger.ThrowIfCannotContinueFrom(snapshot);

        // Before anything is replaced, as the solver is what refuses the state of another grid.
        _solver.Load(snapshot.State);
        Ledger.Load(snapshot);
        _unused.Clear();

        // The first input after a load brings the whole table again: the faces of the state are not new.
        _channels = ChannelLengths.Loaded(snapshot.State, snapshot.NewDitchDepths);
        foreach (var summary in snapshot.PendingSummaries)
        {
            _unused.Enqueue(summary);
        }

        _nextStep = snapshot.NextStep;
        _nextToRead = snapshot.NextStep;
        ReadDelaySteps = snapshot.PendingSummaries.Count;
        Published = null;
    }

    /// <summary>Asks for the sheet at the end of the step last begun.</summary>
    public void RequestSheet() => _solver.RequestSheet(_nextStep - 1);

    /// <summary>The sheet asked for, once it has arrived.</summary>
    public bool TryTakeSheet(out WaterSheet sheet) => _solver.TryTakeSheet(out sheet);

    /// <summary>Blocking: the sheet asked for at <paramref name="step"/>, when it is due and has not arrived.</summary>
    public WaterSheet WaitSheet(long step) => _solver.WaitSheet(step);

    /// <summary>
    /// The summary of step k − R, published by the step k under way or last run; null until this instance has
    /// begun a step.
    /// </summary>
    public WaterChunkSummary? Published { get; private set; }

    /// <summary>Plans the next world step and starts it in the solver.</summary>
    public void BeginStep(WaterStepInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Ledger.ThrowIfUnknown(input.Withdrawals);
        ReadArrivedSummaries();
        if (_unused.Count == 0)
        {
            WaitForNextSummary();
        }

        var lagged = _unused.Peek();

        // With the channels of this step, which the solver puts in before its first substep.
        var channels = _channels.After(input.ChannelEdits, _nextStep, ReadDelaySteps);
        _solver.BeginStep(
            _nextStep,
            input,
            WaterSubstepPlanner.Plan(lagged, _parameters, channels.ShortestCm, channels.NewDitch));

        // Only now: a step the solver rejects has used nothing. The balances move with the use of the summary, not
        // with its arrival, so that they do not depend on how fast the solver answers.
        _unused.Dequeue();
        _channels = channels;
        Ledger.Settle(lagged.ServedWithdrawals);
        Ledger.Await(input.Withdrawals);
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

        var snapshot = new WaterSnapshot(_nextStep, state, Array.AsReadOnly(_unused.ToArray()))
        {
            NewDitchDepths = _channels.StillNewAt(_nextStep, ReadDelaySteps),
        };

        return Ledger.AddTo(snapshot);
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

/// <summary>
/// The length of every face with channel, in cm, as the edits of the steps leave them, and the depth of the faces
/// added in the last R steps, which no summary planned with brings yet.
/// </summary>
internal sealed class ChannelLengths
{
    // 0 for a face of a loaded state that the first input has not brought yet.
    private readonly Dictionary<int, ushort> _byFace;

    // Oldest first.
    private readonly NewDitchDepth[] _new;

    private ChannelLengths(Dictionary<int, ushort> byFace, NewDitchDepth[] added)
    {
        _byFace = byFace;
        _new = added;

        // Neither the minimum nor the maximum depends on the order of the dictionary or of the list.
        ShortestCm = byFace.Values.Where(length => length > 0).DefaultIfEmpty().Min();
        NewDitch = new NewDitchDepth(
            0,
            added.Select(entry => entry.DepthUnits).DefaultIfEmpty().Max(),
            added.Select(entry => entry.HollowUnits).DefaultIfEmpty().Max());
    }

    public static ChannelLengths None { get; } = new([], []);

    /// <summary>0 without channels.</summary>
    public int ShortestCm { get; }

    /// <summary>The deepest of the new faces, of whatever step; all 0 without any.</summary>
    public NewDitchDepth NewDitch { get; }

    public static ChannelLengths Loaded(WaterState state, IReadOnlyList<NewDitchDepth> added)
    {
        var byFace = new Dictionary<int, ushort>(state.ChannelCount);
        for (var position = 0; position < state.ChannelCount; position++)
        {
            byFace.Add(state.ChannelFaceAt(position).Value, 0);
        }

        return new ChannelLengths(byFace, [.. added]);
    }

    /// <summary>The faces that a step still counts as new: those added less than R steps before it.</summary>
    public NewDitchDepth[] StillNewAt(long step, int readDelaySteps) =>
        [.. _new.Where(entry => step - entry.Step < readDelaySteps)];

    /// <summary>A new table, as a step the solver rejects must leave this one as it was.</summary>
    public ChannelLengths After(IReadOnlyList<ChannelEdit> edits, long step, int readDelaySteps)
    {
        var added = StillNewAt(step, readDelaySteps);
        if (edits.Count == 0)
        {
            return added.Length == _new.Length ? this : new ChannelLengths(_byFace, added);
        }

        var byFace = new Dictionary<int, ushort>(_byFace);
        // The row of a mouth is below 0: the drop from its bed to that of its hollow.
        var (deepest, drop) = (0, 0);
        foreach (var edit in edits)
        {
            if (edit.Channel is { } channel)
            {
                if (!byFace.ContainsKey(edit.Face.Value))
                {
                    (deepest, drop) = (Math.Max(deepest, channel.BedUnits), Math.Max(drop, -channel.BedUnits));
                }

                byFace[edit.Face.Value] = channel.LengthCm;
            }
            else
            {
                byFace.Remove(edit.Face.Value);
            }
        }

        var entry = new NewDitchDepth(step, deepest, drop > 0 ? drop + deepest : 0);

        return new ChannelLengths(byFace, entry.DepthUnits > 0 || entry.HollowUnits > 0 ? [.. added, entry] : added);
    }
}
