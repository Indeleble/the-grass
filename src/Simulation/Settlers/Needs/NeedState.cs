using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The state of a need, ordered from the least to the most serious.</summary>
public enum NeedState
{
    Covered,
    Urgent,
    Deprived,
    Exhausted,
}

/// <summary>States of the needs derived from their levels and the thresholds of data (necesidades, rule 3).</summary>
public sealed class NeedStates(NeedsDefinition needs)
{
    public NeedState StateOf(int needId, Ratio level) => throw new NotImplementedException(needs.ToString());

    /// <returns>The need that is lowest: the most serious state, then the lowest level, then the order of declaration.</returns>
    public int Lowest(ReadOnlySpan<Ratio> levels) => throw new NotImplementedException();
}
