using System;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Water;

/// <summary>
/// Runs the partitions of the CPU twin on the thread pool, at most <see cref="ThreadCount"/> at a time (decision D79,
/// montaje 018). It owns no thread, so a game that is never disposed leaves none behind; the count changes how long
/// a section takes, never its result (ADR-0002 D6).
/// </summary>
internal sealed class PooledPartitionRunner : IPartitionRunner
{
    private readonly ParallelOptions _options;

    public PooledPartitionRunner(int threadCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(threadCount);
        ThreadCount = threadCount;
        _options = new ParallelOptions { MaxDegreeOfParallelism = threadCount };
    }

    public int ThreadCount { get; }

    public void Run(int partitionCount, Action<int> body)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partitionCount);
        ArgumentNullException.ThrowIfNull(body);

        var failures = new ExceptionDispatchInfo?[partitionCount];
        Parallel.For(0, partitionCount, _options, partition =>
        {
            // Caught here, so that every partition runs and the lowest one's is thrown, as IPartitionRunner says.
            try
            {
                body(partition);
            }
            catch (Exception exception)
            {
                failures[partition] = ExceptionDispatchInfo.Capture(exception);
            }
        });

        Array.Find(failures, failure => failure is not null)?.Throw();
    }
}
