using System;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Water;

/// <summary>
/// Runs the partitions of the CPU twin on the thread pool, at most <see cref="ThreadCount"/> at a time (decision D79,
/// montaje 018). It owns no thread, so a game that is never disposed leaves none behind; the count changes how long
/// a section takes, never its result (ADR-0002 D6). Only one section runs at a time, as with every runner.
/// </summary>
internal sealed class PooledPartitionRunner : IPartitionRunner
{
    private readonly ParallelOptions _options;
    private readonly object _failureLock = new();

    // Cached, so that a substep of the twin allocates no closure of its own.
    private readonly Action<int> _runPartition;

    // The section under way.
    private Action<int>? _body;
    private int _failedPartition;
    private ExceptionDispatchInfo? _failure;

    public PooledPartitionRunner(int threadCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(threadCount);
        ThreadCount = threadCount;
        _options = new ParallelOptions { MaxDegreeOfParallelism = threadCount };
        _runPartition = RunPartition;
    }

    public int ThreadCount { get; }

    public void Run(int partitionCount, Action<int> body)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partitionCount);
        ArgumentNullException.ThrowIfNull(body);

        _body = body;
        _failedPartition = int.MaxValue;
        _failure = null;
        Parallel.For(0, partitionCount, _options, _runPartition);
        _body = null;

        _failure?.Throw();
    }

    // Caught here, so that every partition runs and the lowest one's is thrown, as IPartitionRunner says.
    private void RunPartition(int partition)
    {
        try
        {
            _body!(partition);
        }
        catch (Exception exception)
        {
            lock (_failureLock)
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
