using System;

namespace TheGrass.Simulation.Numerics;

/// <summary>Sum of doubles over fixed partitions, combined in partition order (ADR-0004 D9).</summary>
/// <remarks>
/// <para>
/// Partitions are consecutive runs of the partition size; the last one may be shorter. Each one is
/// added from its first value to its last, and the partials from the first partition to the last. The
/// result depends only on the values and the partition size, so partials may be computed on any
/// thread and in any order. Saved games depend on this order: it must not change.
/// </para>
/// <para>No NaN or infinity goes in or comes out.</para>
/// </remarks>
public static class PartitionedSum
{
    public static int PartitionCount(int valueCount, int partitionSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(valueCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(partitionSize);

        // Rounding up by adding the size first would overflow for large sizes.
        return (valueCount / partitionSize) + (valueCount % partitionSize == 0 ? 0 : 1);
    }

    /// <summary>The sum of one partition of <paramref name="values"/>.</summary>
    public static double Partial(ReadOnlySpan<double> values, int partitionSize, int partitionIndex)
    {
        int partitionCount = PartitionCount(values.Length, partitionSize);
        ArgumentOutOfRangeException.ThrowIfNegative(partitionIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(partitionIndex, partitionCount);

        int start = partitionIndex * partitionSize;
        int length = Math.Min(partitionSize, values.Length - start);
        return AddInOrder(values.Slice(start, length), nameof(values));
    }

    /// <summary>Adds the partials, given in partition order.</summary>
    public static double Combine(ReadOnlySpan<double> partials) => AddInOrder(partials, nameof(partials));

    /// <summary>The same result as combining every partial, computed on the calling thread.</summary>
    public static double Sum(ReadOnlySpan<double> values, int partitionSize)
    {
        int partitionCount = PartitionCount(values.Length, partitionSize);
        double sum = 0;
        for (int index = 0; index < partitionCount; index++)
        {
            sum = Add(sum, Partial(values, partitionSize, index));
        }

        return sum;
    }

    private static double AddInOrder(ReadOnlySpan<double> terms, string paramName)
    {
        double sum = 0;
        foreach (double term in terms)
        {
            if (!double.IsFinite(term))
            {
                throw new ArgumentOutOfRangeException(paramName, term, "Only finite numbers can be added.");
            }

            sum = Add(sum, term);
        }

        return sum;
    }

    private static double Add(double sum, double term)
    {
        double result = sum + term;
        return double.IsFinite(result) ? result : throw new OverflowException("The sum does not fit in a double.");
    }
}
