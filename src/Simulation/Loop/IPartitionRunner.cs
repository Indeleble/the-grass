using System;

namespace TheGrass.Simulation.Loop;

/// <summary>The only way a step runs work in parallel (ADR-0002 D6).</summary>
public interface IPartitionRunner
{
    /// <summary>
    /// Runs <paramref name="body"/> once for each partition from 0 to <paramref name="partitionCount"/> - 1, and
    /// returns when all have run. The count comes from the data, never from the number of threads. Partitions run
    /// in any order and on any thread: each one writes only what is its own, and whatever crosses partitions goes
    /// to <see cref="PartitionBuffers{T}"/>. If any throws, all still run and the exception of the one with the
    /// lowest index is thrown.
    /// </summary>
    void Run(int partitionCount, Action<int> body);
}
