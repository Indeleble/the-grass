using System;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Water;

/// <summary>
/// Runs the partitions of the CPU twin on the thread pool, at most <see cref="ThreadCount"/> at a time (decision D79,
/// hydrology 029/montaje 018). It owns no thread, so a game that is never disposed leaves none behind.
/// </summary>
internal sealed class PooledPartitionRunner : IPartitionRunner
{
    public PooledPartitionRunner(int threadCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(threadCount);
        ThreadCount = threadCount;
    }

    public int ThreadCount { get; }

    public void Run(int partitionCount, Action<int> body) => throw new NotImplementedException();
}
