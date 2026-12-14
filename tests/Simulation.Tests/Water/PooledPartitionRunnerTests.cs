using System;
using System.Threading;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Alone, for the tests that need threads of the pool at the same time or that take them all: run beside the rest
/// of the suite, its tests would find the pool busy, and theirs would.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ThreadPoolAlone
{
    public const string Name = "thread pool";
}

/// <summary>The runner of the CPU twin on the thread pool (decision D79).</summary>
[Collection(ThreadPoolAlone.Name)]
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

    // The simulation thread is not of the pool: a section must end even when no thread of the pool is free.
    [Fact]
    public void Run_FromItsOwnThreadWhileThePoolIsBusy_EndsWithoutThePool()
    {
        var runner = new PooledPartitionRunner(4);
        var runs = new int[64];

        var ended = WhileThePoolIsBusy(() =>
        {
            var simulation = new Thread(() =>
                runner.Run(runs.Length, partition => Interlocked.Increment(ref runs[partition])));
            simulation.Start();
            return simulation.Join(Patience);
        });

        Assert.True(ended);
        Assert.All(runs, count => Assert.Equal(1, count));
    }

    // Caps the pool at its minimum and blocks every thread it has; then restores it.
    private static bool WhileThePoolIsBusy(Func<bool> action)
    {
        ThreadPool.GetMaxThreads(out var maxWorkers, out var maxPorts);
        ThreadPool.GetMinThreads(out var minWorkers, out _);
        Assert.True(ThreadPool.SetMaxThreads(minWorkers, maxPorts));
        using var release = new ManualResetEventSlim();
        var started = 0;
        try
        {
            // One more than fits, so that one waits in the queue as the work of the runner would.
            for (var blocker = 0; blocker <= minWorkers; blocker++)
            {
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    Interlocked.Increment(ref started);
                    release.Wait();
                });
            }

            var expected = minWorkers - (Thread.CurrentThread.IsThreadPoolThread ? 1 : 0);
            Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref started) >= expected, Patience));
            return action();
        }
        finally
        {
            release.Set();
            SpinWait.SpinUntil(() => Volatile.Read(ref started) > minWorkers, Patience);
            ThreadPool.SetMaxThreads(maxWorkers, maxPorts);
        }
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
