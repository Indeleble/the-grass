using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Water;

/// <summary>What a water simulation continues from, taken at a step boundary (ADR-0001 D13 and D16).</summary>
/// <param name="NextStep">The world step that has not run yet.</param>
/// <param name="State">The water at the end of the step before it.</param>
/// <param name="PendingSummaries">
/// The summaries the next R steps will plan with, in the order they will use them. Their number is R, so that a
/// loaded game keeps the delay it was saved with.
/// </param>
public sealed record WaterSnapshot(long NextStep, WaterState State, IReadOnlyList<WaterChunkSummary> PendingSummaries)
{
    /// <summary>The water each system has withdrawn and not yet returned, in units of 0.1 L, by system.</summary>
    public IReadOnlyList<long> RetiredBalances { get; init; } = [];

    /// <summary>
    /// For each pending summary, the system of every position of the withdrawals of its step: a summary says how
    /// much was served, not to whom. Empty when no step has asked for anything.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<int>> PendingWithdrawalSystems { get; init; } = [];

    /// <summary>A game about to run step 0: the first R steps plan with the summary of the initial state.</summary>
    public static WaterSnapshot Initial(WaterState state, WaterChunkSummary summary, int readDelaySteps)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(readDelaySteps);

        return new WaterSnapshot(0, state, Enumerable.Repeat(summary, readDelaySteps).ToArray());
    }
}
