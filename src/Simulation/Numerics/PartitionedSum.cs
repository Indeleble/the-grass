using System;

namespace TheGrass.Simulation.Numerics;

/// <summary>Sum of doubles over fixed partitions, combined in partition order (ADR-0004 D9).</summary>
public static class PartitionedSum
{
    public static int PartitionCount(int valueCount, int partitionSize) => throw new NotImplementedException();

    public static double Partial(ReadOnlySpan<double> values, int partitionSize, int partitionIndex) =>
        throw new NotImplementedException();

    public static double Combine(ReadOnlySpan<double> partials) => throw new NotImplementedException();

    public static double Sum(ReadOnlySpan<double> values, int partitionSize) => throw new NotImplementedException();
}
