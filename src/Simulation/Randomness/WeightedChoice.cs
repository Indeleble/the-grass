using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Draws one of several candidates with a probability proportional to its weight (ADR-0005).</summary>
public static class WeightedChoice
{
    /// <summary>Index of the candidate drawn by the roll <paramref name="u"/>.</summary>
    public static int Choose(ReadOnlySpan<double> weights, double u) => throw new NotImplementedException();
}
