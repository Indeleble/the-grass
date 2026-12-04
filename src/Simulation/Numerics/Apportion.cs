using System;

namespace TheGrass.Simulation.Numerics;

/// <summary>Integer apportionment of a total whose parts always add up to it (ADR-0004).</summary>
public static class Apportion
{
    /// <summary>
    /// Splits <paramref name="total"/> into parts proportional to the weights, in their order.
    /// <para>
    /// Part i is floor(total * W(i) / W) - floor(total * W(i-1) / W), where W(i) is the sum of the
    /// weights up to i and W the sum of all of them. So each part is the floor or the ceiling of its
    /// exact share, the units left by the division fall on the part whose running share completes
    /// them, and a zero weight gets 0. Saved games depend on this rule: it must not change.
    /// </para>
    /// <para>
    /// The weights must not be negative and their sum must fit in a long. A positive total needs a
    /// positive weight. A rejected call leaves <paramref name="parts"/> untouched.
    /// </para>
    /// </summary>
    public static void Split(long total, ReadOnlySpan<long> weights, Span<long> parts)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(total);
        if (parts.Length != weights.Length)
        {
            throw new ArgumentException($"Expected {weights.Length} parts, one per weight.", nameof(parts));
        }

        long weightSum = SumWeights(weights);
        if (weightSum == 0)
        {
            if (total != 0)
            {
                throw new ArgumentException("A positive total needs a positive weight.", nameof(weights));
            }

            parts.Clear();
            return;
        }

        long runningWeight = 0;
        long handedOut = 0;
        for (int index = 0; index < weights.Length; index++)
        {
            runningWeight += weights[index];

            // The product of two longs fits in an Int128, and the quotient never exceeds the total.
            long owed = (long)((Int128)total * runningWeight / weightSum);
            parts[index] = owed - handedOut;
            handedOut = owed;
        }
    }

    private static long SumWeights(ReadOnlySpan<long> weights)
    {
        long sum = 0;
        foreach (long weight in weights)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(weight, nameof(weights));
            sum = checked(sum + weight);
        }

        return sum;
    }
}
