using System;
using System.Threading;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The runner of the CPU twin on the thread pool (decision D79).</summary>
public sealed class PooledPartitionRunnerTests
{
    // Only so that a broken runner fails the test instead of hanging it.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 37)]
    [InlineData(4, 1)]
    [InlineData(4, 1_000)]
    public void Run_RunsEveryPartitionExactlyOnce(int threadCount, int partitionCount)
    {
        var runner = new PooledPartitionRunner(threadCount);
        var runs = new int[partitionCount];

        runner.Run(partitionCount, partition => Interlocked.Increment(ref runs[partition]));

        Assert.All(runs, count => Assert.Equal(1, count));
    }

    // The threads are really used: with fewer, the barrier would never open.
    [Fact]
    public void Run_FourThreads_RunsFourPartitionsAtTheSameTime()
    {
        var runner = new PooledPartitionRunner(4);
        using var barrier = new Barrier(4);
        var met = 0;

        runner.Run(4, _ =>
        {
            if (barrier.SignalAndWait(Patience))
            {
                Interlocked.Increment(ref met);
            }
        });

        Assert.Equal(4, met);
    }

    // IPartitionRunner: all run, and the exception of the lowest partition is the one thrown.
    [Fact]
    public void Run_SomePartitionsThrow_RunsAllAndThrowsThatOfTheLowest()
    {
        var runner = new PooledPartitionRunner(4);
        var runs = new int[64];

        var thrown = Assert.Throws<InvalidOperationException>(() => runner.Run(runs.Length, partition =>
        {
            Interlocked.Increment(ref runs[partition]);
            if (partition is 9 or 40 or 63)
            {
                throw new InvalidOperationException($"partition {partition}");
            }
        }));

        Assert.Equal("partition 9", thrown.Message);
        Assert.All(runs, count => Assert.Equal(1, count));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void New_WithoutThreads_Throws(int threadCount) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PooledPartitionRunner(threadCount));

    [Fact]
    public void Run_NegativeCount_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PooledPartitionRunner(1).Run(-1, _ => { }));
}
