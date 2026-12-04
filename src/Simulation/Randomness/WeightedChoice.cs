using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Draws one of several candidates with a probability proportional to its weight (ADR-0005).</summary>
public static class WeightedChoice
{
    /// <summary>
    /// Index of the first candidate whose running sum of weights exceeds <paramref name="u"/> times the sum of
    /// all of them, so a zero weight is never drawn.
    /// <para>
    /// The weights are added in their order, which the caller keeps stable (text id or entity id): another order
    /// can draw another candidate. They must be finite, not negative and have a positive finite sum.
    /// <paramref name="u"/> must be in [0, 1).
    /// </para>
    /// </summary>
    public static int Choose(ReadOnlySpan<double> weights, double u)
    {
        if (!(u >= 0 && u < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(u), u, "The roll must be in [0, 1).");
        }

        double threshold = u * Sum(weights);
        double running = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            running += weights[i];
            if (running > threshold)
            {
                return i;
            }
        }

        // Only with a subnormal sum can u * sum round up to the sum itself.
        return LastPositive(weights);
    }

    private static double Sum(ReadOnlySpan<double> weights)
    {
        double sum = 0;
        foreach (double weight in weights)
        {
            if (!(double.IsFinite(weight) && weight >= 0))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weights), weight, "Weights must be finite and not negative.");
            }

            sum += weight;
        }

        if (!(double.IsFinite(sum) && sum > 0))
        {
            throw new ArgumentException($"The weights must have a positive finite sum, not {sum}.", nameof(weights));
        }

        return sum;
    }

    private static int LastPositive(ReadOnlySpan<double> weights)
    {
        int last = weights.Length - 1;
        while (weights[last] == 0)
        {
            last--;
        }

        return last;
    }
}
