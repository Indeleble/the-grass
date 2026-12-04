using System;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class PartitionedSumTests
{
    private const int ValueSeed = 20261204;
    private const int ValueCount = 10_007;
    private const int PartitionSize = 64;
    private const int ThreadCount = 8;
    private const int MaxBinaryExponent = 40;

    // Rounding makes this list add up to 0 or to 1 depending on where the partitions are cut.
    private static readonly double[] CutSensitive = [1e16, 1.0, -1e16, 1.0];

    // CA-N010-1
    [Fact]
    public void Combine_PartialsFromSeveralThreadsInReverseOrder_HasTheSameBitsAsOneThread()
    {
        double[] values = MixedMagnitudes();
        Assert.NotEqual(Bits(values.Sum()), Bits(values.Reverse().Sum()));

        double[] sequential = PartialsOnThisThread(values, PartitionSize);
        double[] parallel = PartialsInReverseOrderOnThreads(values, PartitionSize, ThreadCount);

        Assert.Equal(Bits(PartitionedSum.Combine(sequential)), Bits(PartitionedSum.Combine(parallel)));
    }

    // Determinism: whatever the number of threads, the result is the one of the one-call sum.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(ThreadCount)]
    public void Combine_AnyNumberOfThreads_HasTheSameBitsAsSum(int threadCount)
    {
        double[] values = MixedMagnitudes();

        double[] partials = PartialsInReverseOrderOnThreads(values, PartitionSize, threadCount);

        Assert.Equal(Bits(PartitionedSum.Sum(values, PartitionSize)), Bits(PartitionedSum.Combine(partials)));
    }

    // Determinism: the partition size is part of the input; each partition is added on its own.
    [Theory]
    [InlineData(1, 1.0)]
    [InlineData(2, 0.0)]
    [InlineData(3, 1.0)]
    [InlineData(4, 1.0)]
    [InlineData(int.MaxValue, 1.0)]
    public void Sum_CutSensitiveList_DependsOnThePartitionSize(int partitionSize, double expected)
    {
        Assert.Equal(Bits(expected), Bits(PartitionedSum.Sum(CutSensitive, partitionSize)));
    }

    [Theory]
    [InlineData(new[] { 1e16, 1.0, -1e16 }, 0.0)]
    [InlineData(new[] { 1e16, -1e16, 1.0 }, 1.0)]
    public void Combine_Partials_AddsThemInPartitionOrder(double[] partials, double expected)
    {
        Assert.Equal(Bits(expected), Bits(PartitionedSum.Combine(partials)));
    }

    [Theory]
    [InlineData(0, 4, 0)]
    [InlineData(1, 4, 1)]
    [InlineData(4, 4, 1)]
    [InlineData(5, 4, 2)]
    [InlineData(1, int.MaxValue, 1)]
    [InlineData(int.MaxValue, 1, int.MaxValue)]
    [InlineData(int.MaxValue, 2, 1_073_741_824)]
    public void PartitionCount_ValueCount_CountsTheShortLastPartition(int valueCount, int partitionSize, int expected)
    {
        Assert.Equal(expected, PartitionedSum.PartitionCount(valueCount, partitionSize));
    }

    [Theory]
    [InlineData(0, 3.0)]
    [InlineData(1, 12.0)]
    [InlineData(2, 16.0)]
    public void Partial_PartitionIndex_AddsOnlyThatPartition(int partitionIndex, double expected)
    {
        double[] values = [1.0, 2.0, 4.0, 8.0, 16.0];

        Assert.Equal(expected, PartitionedSum.Partial(values, 2, partitionIndex));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void Partial_PartitionIndexOutOfRange_Throws(int partitionIndex)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.Partial(CutSensitive, 2, partitionIndex));
    }

    // CA-N010-2
    [Fact]
    public void Sum_EmptyList_IsPositiveZero()
    {
        Assert.Equal(Bits(0.0), Bits(PartitionedSum.Sum([], PartitionSize)));
    }

    // CA-N010-2
    [Fact]
    public void Combine_NoPartials_IsPositiveZero()
    {
        Assert.Equal(Bits(0.0), Bits(PartitionedSum.Combine([])));
    }

    // CA-N010-2
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NonPositivePartitionSize_Throws(int partitionSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.Sum(CutSensitive, partitionSize));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.Sum([], partitionSize));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.PartitionCount(1, partitionSize));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.Partial(CutSensitive, partitionSize, 0));
    }

    [Fact]
    public void PartitionCount_NegativeValueCount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.PartitionCount(-1, 1));
    }

    // CA-N010-2
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void NonFiniteValue_Throws(double value)
    {
        double[] values = [1.0, 2.0, value];

        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.Sum(values, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.Partial(values, 2, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartitionedSum.Combine(values));
    }

    // No infinity may come out either: finite values can overflow, inside a partition or when combining.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Sum_FiniteValuesThatOverflow_Throws(int partitionSize)
    {
        double[] values = [double.MaxValue, double.MaxValue];

        Assert.Throws<OverflowException>(() => PartitionedSum.Sum(values, partitionSize));
    }

    [Fact]
    public void PartialAndCombine_FiniteValuesThatOverflow_Throw()
    {
        double[] values = [double.MinValue, double.MinValue];

        Assert.Throws<OverflowException>(() => PartitionedSum.Partial(values, 2, 0));
        Assert.Throws<OverflowException>(() => PartitionedSum.Combine(values));
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    private static double[] MixedMagnitudes()
    {
        var random = new Random(ValueSeed);
        return Enumerable.Range(0, ValueCount)
            .Select(_ => Math.ScaleB(random.NextDouble() - 0.5, random.Next(-MaxBinaryExponent, MaxBinaryExponent + 1)))
            .ToArray();
    }

    private static double[] PartialsOnThisThread(double[] values, int partitionSize)
    {
        var partials = new double[PartitionedSum.PartitionCount(values.Length, partitionSize)];
        for (int index = 0; index < partials.Length; index++)
        {
            partials[index] = PartitionedSum.Partial(values, partitionSize, index);
        }

        return partials;
    }

    // Each thread takes its share of the partitions from the last to the first.
    private static double[] PartialsInReverseOrderOnThreads(double[] values, int partitionSize, int threadCount)
    {
        var partials = new double[PartitionedSum.PartitionCount(values.Length, partitionSize)];
        Thread[] threads = Enumerable.Range(0, threadCount)
            .Select(first => new Thread(() =>
            {
                for (int index = partials.Length - 1 - first; index >= 0; index -= threadCount)
                {
                    partials[index] = PartitionedSum.Partial(values, partitionSize, index);
                }
            }))
            .ToArray();

        Array.ForEach(threads, thread => thread.Start());
        Array.ForEach(threads, thread => thread.Join());
        return partials;
    }
}
