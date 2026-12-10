using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// Runs the partitions on its own threads and the calling one (ADR-0002 D6). How many is the host's choice: it
/// changes how long a section takes, never its result. Only one section runs at a time.
/// </summary>
public sealed class PartitionRunner : IPartitionRunner, IDisposable
{
    private readonly Thread[] _workers;
    private readonly SemaphoreSlim _wake = new(0);
    private readonly SemaphoreSlim _done = new(0);

    // Written by the calling thread before the workers are woken; null tells them to end.
    private Section? _section;
    private int _isRunning;
    private bool _isDisposed;

    public PartitionRunner(int threadCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(threadCount);

        _workers = new Thread[threadCount - 1];
        for (var index = 0; index < _workers.Length; index++)
        {
            _workers[index] = new Thread(WorkUntilDisposed) { IsBackground = true, Name = $"partition-worker-{index}" };
            _workers[index].Start();
        }
    }

    public void Run(int partitionCount, Action<int> body)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentOutOfRangeException.ThrowIfNegative(partitionCount);
        ArgumentNullException.ThrowIfNull(body);

        // Rejected with any number of threads, so that a nested section does not only fail on some machines.
        if (Interlocked.Exchange(ref _isRunning, 1) != 0)
        {
            throw new InvalidOperationException("A section cannot be run while another one is running.");
        }

        try
        {
            RunSection(new Section(partitionCount, body));
        }
        finally
        {
            Volatile.Write(ref _isRunning, 0);
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _section = null;
        Wake(_workers.Length);
        foreach (var worker in _workers)
        {
            worker.Join();
        }

        _wake.Dispose();
        _done.Dispose();
    }

    private void RunSection(Section section)
    {
        // The calling thread works too, so no more helpers than the other partitions are needed.
        var helpers = Math.Max(0, Math.Min(_workers.Length, section.PartitionCount - 1));
        _section = section;
        Wake(helpers);
        section.Work();
        for (var helper = 0; helper < helpers; helper++)
        {
            _done.Wait();
        }

        _section = null;
        section.ThrowFirstFailure();
    }

    private void Wake(int workers)
    {
        // Release does not accept 0.
        if (workers > 0)
        {
            _wake.Release(workers);
        }
    }

    private void WorkUntilDisposed()
    {
        while (true)
        {
            _wake.Wait();
            var section = _section;
            if (section is null)
            {
                return;
            }

            section.Work();
            _done.Release();
        }
    }

    private sealed class Section(int partitionCount, Action<int> body)
    {
        private readonly object _failureLock = new();
        private int _nextPartition;
        private int _failedPartition = int.MaxValue;
        private ExceptionDispatchInfo? _failure;

        public int PartitionCount => partitionCount;

        public void Work()
        {
            int partition;
            while ((partition = Interlocked.Increment(ref _nextPartition) - 1) < partitionCount)
            {
                try
                {
                    body(partition);
                }
                catch (Exception exception)
                {
                    Record(partition, exception);
                }
            }
        }

        public void ThrowFirstFailure() => _failure?.Throw();

        private void Record(int partition, Exception exception)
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
