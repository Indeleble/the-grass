using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Rejection sampling over the consecutive roll indices of one key (ADR-0005).</summary>
public static class RejectionSampler
{
    /// <summary>
    /// Tries the attempts 0, 1, … in order and returns the first one that <paramref name="accepts"/> takes, or
    /// null when the <paramref name="maxAttempts"/> are exhausted. No attempt follows the accepted one.
    /// <para>
    /// The attempt number is the index to roll with, always on the same key. The maximum is a parameter that
    /// each system reads from its own data file.
    /// </para>
    /// </summary>
    public static uint? FirstAccepted(uint maxAttempts, Func<uint, bool> accepts)
    {
        ArgumentOutOfRangeException.ThrowIfZero(maxAttempts);

        for (uint attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (accepts(attempt))
            {
                return attempt;
            }
        }

        return null;
    }
}
