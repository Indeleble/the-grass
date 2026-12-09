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
    private static readonly Ratio Zero = new(0, 1);

    public NeedState StateOf(int needId, Ratio level)
    {
        var need = needs.Needs[needId];
        if (level <= Zero)
        {
            return NeedState.Exhausted;
        }

        if (level <= need.ShortageThreshold)
        {
            return NeedState.Deprived;
        }

        return level <= need.UrgentThreshold ? NeedState.Urgent : NeedState.Covered;
    }

    /// <param name="levels">The level of each need, by need id; conditions have no level and are skipped.</param>
    /// <returns>The need that is lowest: the most serious state, then the lowest level, then the order of declaration.</returns>
    public int Lowest(ReadOnlySpan<Ratio> levels)
    {
        var lowest = -1;
        for (var id = 0; id < needs.Needs.Count; id++)
        {
            if (needs.Needs[id].Kind == NeedKind.Level && (lowest < 0 || IsLower(id, levels[id], lowest, levels[lowest])))
            {
                lowest = id;
            }
        }

        return lowest;
    }

    // Strict, so that a full tie keeps the need declared first.
    private bool IsLower(int id, Ratio level, int otherId, Ratio otherLevel)
    {
        var state = StateOf(id, level);
        var otherState = StateOf(otherId, otherLevel);
        return state != otherState ? state > otherState : level < otherLevel;
    }
}
