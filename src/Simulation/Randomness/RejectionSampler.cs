using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Rejection sampling over the consecutive roll indices of one key (ADR-0005).</summary>
public static class RejectionSampler
{
    /// <summary>The first accepted attempt, or null when all of them are rejected.</summary>
    public static uint? FirstAccepted(uint maxAttempts, Func<uint, bool> accepts) => throw new NotImplementedException();
}
