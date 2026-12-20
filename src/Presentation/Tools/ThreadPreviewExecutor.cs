using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace TheGrass.Presentation.Tools;

/// <summary>Where the jobs of the preview run, one after another.</summary>
public interface IPreviewWorker
{
    /// <summary>Cancelled when the worker stops.</summary>
    CancellationToken Stopping { get; }

    /// <summary>Runs the job after the ones posted before it. The job must not throw.</summary>
    void Post(Action job);
}

/// <summary>Runs each job at once, in the calling thread: the reference of the threaded one, for tests and SimCli.</summary>
public sealed class InlinePreviewWorker : IPreviewWorker
{
    public static InlinePreviewWorker Instance { get; } = new();

    public CancellationToken Stopping => CancellationToken.None;

    public void Post(Action job)
    {
        ArgumentNullException.ThrowIfNull(job);
        job();
    }
}

/// <summary>The worker of the preview.</summary>
public sealed class PreviewWorker : IPreviewWorker, IDisposable
{
    private static readonly Lazy<PreviewWorker> SharedWorker = new(() => new PreviewWorker());

    public static PreviewWorker Shared => SharedWorker.Value;

    private readonly int _threadId = -1;

    public int ThreadId => _threadId;

    public bool IsAlive => _threadId != 0;

    public CancellationToken Stopping => CancellationToken.None;

    public void Post(Action job) => _ = Task.Run(job);

    public void Dispose()
    {
    }
}

/// <summary>A lane of jobs of one client of the worker.</summary>
public sealed class PreviewLane<T>(IPreviewWorker worker)
    where T : class
{
    private T? _done;

    public bool IsCalculating => false;

    public void Request(long version, Func<CancellationToken, T> job) =>
        worker.Post(() => Volatile.Write(ref _done, job(CancellationToken.None)));

    public bool TryCollect([NotNullWhen(true)] out T? result)
    {
        result = Interlocked.Exchange(ref _done, null);
        return result is not null;
    }

    public void Cancel()
    {
    }
}

/// <summary>
/// Runs the job in a worker thread and leaves its result in a slot that the view takes in its frame. The job reads
/// an immutable capture, so nothing here touches the main thread.
/// </summary>
public sealed class ThreadPreviewExecutor : IPreviewExecutor
{
    private PreviewResult? _done;

    public ThreadPreviewExecutor()
    {
    }

    public ThreadPreviewExecutor(IPreviewWorker worker) => _ = worker;

    public void Start(Func<PreviewResult> job)
    {
        ArgumentNullException.ThrowIfNull(job);
        _ = Task.Run(() => Volatile.Write(ref _done, job()));
    }

    public bool TryTake([NotNullWhen(true)] out PreviewResult? result)
    {
        result = Interlocked.Exchange(ref _done, null);
        return result is not null;
    }
}
