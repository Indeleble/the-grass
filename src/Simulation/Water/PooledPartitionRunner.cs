using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Water;

/// <summary>
/// Runs the partitions of the CPU twin on the calling thread, helped by the thread pool, at most
/// <see cref="ThreadCount"/> at a time (decision D79, montaje 018). It owns no thread, so a game that is never
/// disposed leaves none behind; the count changes how long a section takes, never its result (ADR-0002 D6). Only one
/// section runs at a time, as with every runner.
/// </summary>
/// <remarks>
/// The caller takes partitions too and never waits for the pool to start a helper: only for the partitions already
/// taken. Parallel.For queued even its first share to the pool, so the simulation thread, which is not of the pool,
/// stood still whenever the pool was busy.
/// </remarks>
internal sealed class PooledPartitionRunner : IPartitionRunner
{
    public PooledPartitionRunner(int threadCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(threadCount);
        ThreadCount = threadCount;
    }

    public int ThreadCount { get; }

    public void Run(int partitionCount, Action<int> body)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partitionCount);
        ArgumentNullException.ThrowIfNull(body);
        if (partitionCount == 0)
        {
            return;
        }

        var section = new Section(partitionCount, body);
        for (var helper = 1; helper < Math.Min(ThreadCount, partitionCount); helper++)
        {
            ThreadPool.UnsafeQueueUserWorkItem(section, preferLocal: false);
        }

        section.Execute();
        section.WaitUntilDone();
    }

    // One section: its partitions are taken one by one by whoever runs it. A helper the pool starts once the section
    // is over finds none left and returns.
    private sealed class Section(int partitionCount, Action<int> body) : IThreadPoolWorkItem
    {
        private readonly object _gate = new();
        private readonly int _partitionCount = partitionCount;
        private int _lastTaken = -1;
        private int _pending = partitionCount;
        private int _failedPartition = int.MaxValue;
        private ExceptionDispatchInfo? _failure;

        public void Execute()
        {
            for (var partition = Interlocked.Increment(ref _lastTaken);
                 partition < _partitionCount;
                 partition = Interlocked.Increment(ref _lastTaken))
            {
                RunPartition(partition);
                if (Interlocked.Decrement(ref _pending) == 0)
                {
                    lock (_gate)
                    {
                        Monitor.PulseAll(_gate);
                    }
                }
            }
        }

        // Then throws the exception of the lowest partition that threw, as IPartitionRunner says.
        public void WaitUntilDone()
        {
            lock (_gate)
            {
                while (Volatile.Read(ref _pending) > 0)
                {
                    Monitor.Wait(_gate);
                }
            }

            _failure?.Throw();
        }

        // Caught here, so that every partition runs.
        private void RunPartition(int partition)
        {
            try
            {
                body(partition);
            }
            catch (Exception exception)
            {
                lock (_gate)
                {
                    if (partition < _failedPartition)
                    {
                        _failedPartition = partition;
                        _failure = ExceptionDispatchInfo.Capture(exception);
                    }
                }
            }
        }
    }
}
