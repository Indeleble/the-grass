using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace TheGrass.Presentation.Tools;

/// <summary>Where the jobs of the preview run, one after another (ADR-0016 D7 and its note of 2026-12-20).</summary>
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

/// <summary>
/// One thread of its own, not the shared pool, for every job of the preview: the validation of the plans and the cut
/// and the triangles of the plan drawn share it and its queue (story 062). Disposing it cancels the job that runs,
/// drops those that wait and ends the thread.
/// </summary>
public sealed class PreviewWorker : IPreviewWorker, IDisposable
{
    // Technical value: the name the debugger and the profiler show.
    private const string ThreadName = "Preview worker";

    // Technical value (story 063): how long closing the game waits for a job that does not look at its token. A cut or
    // a validation checks it between pieces far more often than this; past it the thread is left, as a background one.
    private static readonly TimeSpan DefaultJoinTimeout = TimeSpan.FromSeconds(2);

    private static readonly Lazy<PreviewWorker> SharedWorker = new(() => new PreviewWorker());

    private readonly Queue<Action> _jobs = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly CancellationToken _stopping;
    private readonly Thread _thread;
    private readonly TimeSpan _joinTimeout;
    private bool _stopped;

    public PreviewWorker()
        : this(DefaultJoinTimeout)
    {
    }

    /// <param name="joinTimeout">How long disposing waits for the thread; the tests make it short.</param>
    public PreviewWorker(TimeSpan joinTimeout)
    {
        _joinTimeout = joinTimeout;
        _stopping = _stop.Token;

        // A background thread: a game that ends without closing its tools is not kept alive by it.
        _thread = new Thread(Run) { IsBackground = true, Name = ThreadName };
        _thread.Start();
    }

    /// <summary>The worker of the tools of the game, started the first time it is asked for.</summary>
    public static PreviewWorker Shared => SharedWorker.Value;

    public int ThreadId => _thread.ManagedThreadId;

    public bool IsAlive => _thread.IsAlive;

    public CancellationToken Stopping => _stopping;

    public void Post(Action job)
    {
        ArgumentNullException.ThrowIfNull(job);
        lock (_jobs)
        {
            ObjectDisposedException.ThrowIf(_stopped, this);
            _jobs.Enqueue(job);
            Monitor.Pulse(_jobs);
        }
    }

    public void Dispose()
    {
        lock (_jobs)
        {
            if (_stopped)
            {
                return;
            }

            _stopped = true;
            _jobs.Clear();
            Monitor.Pulse(_jobs);
        }

        _stop.Cancel();

        // A thread left behind may still be running a job linked to the stop, so its source is kept for it.
        if (_thread.Join(_joinTimeout))
        {
            _stop.Dispose();
        }
    }

    private void Run()
    {
        while (Next() is { } job)
        {
            RunGuarded(job);
        }
    }

    // A job must not throw (Post), but one that does must not end the thread: an exception out of a thread of its own
    // ends the process, the game with it. Its clients give their failures a state before this; here it is dropped.
    private static void RunGuarded(Action job)
    {
        try
        {
            job();
        }
#pragma warning disable CA1031 // The last guard of the thread: whatever a job throws, the next one runs.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }

    private Action? Next()
    {
        lock (_jobs)
        {
            while (_jobs.Count == 0 && !_stopped)
            {
                Monitor.Wait(_jobs);
            }

            return _stopped ? null : _jobs.Dequeue();
        }
    }
}

/// <summary>
/// The jobs of one client of the worker (ADR-0016 D7): one runs and one waits, a new request replaces the one that
/// waits and cancels the one that runs, and the result of a version that a newer request superseded is never given.
/// The result is left in a slot that the view takes in its frame. It belongs to the view thread.
/// </summary>
public sealed class PreviewLane<T>(IPreviewWorker worker)
    where T : class
{
    private long _asked = -1;
    private (long Version, Func<CancellationToken, T> Job)? _waiting;
    private CancellationTokenSource? _running;
    private Done? _done;

    public bool IsCalculating => _running is not null || _waiting is not null;

    /// <param name="job">Checks its token between its pieces; a cancelled or failed job gives nothing.</param>
    public void Request(long version, Func<CancellationToken, T> job)
    {
        ArgumentNullException.ThrowIfNull(job);
        _asked = version;
        if (_running is not null)
        {
            _waiting = (version, job);
            _running.Cancel();
            return;
        }

        Start(version, job);
    }

    /// <summary>Takes the result that ended and starts the request that waited; true only for the version asked last.</summary>
    public bool TryCollect([NotNullWhen(true)] out T? result)
    {
        result = null;
        if (Interlocked.Exchange(ref _done, null) is not { } done)
        {
            // A job that a stopped worker dropped from its queue never ends: nothing more will come (story 063).
            if (worker.Stopping.IsCancellationRequested)
            {
                Cancel();
            }

            return false;
        }

        // The end of a request cancelled before it ended frees nothing: its source is gone and another may run.
        if (_running is null || !ReferenceEquals(done.Source, _running))
        {
            return false;
        }

        _running.Dispose();
        _running = null;
        if (_waiting is { } next)
        {
            _waiting = null;
            Start(next.Version, next.Job);
        }

        result = done.Version == _asked ? done.Result : null;
        return result is not null;
    }

    /// <summary>
    /// Drops the request that waits and cancels the one that runs, letting go of its token source (story 063): nothing
    /// asked so far will be given. The lane can be asked again.
    /// </summary>
    public void Cancel()
    {
        (_asked, _waiting) = (-1, null);
        if (_running is { } running)
        {
            _running = null;
            running.Cancel();
            running.Dispose();
        }
    }

    // A stopped worker takes no job, so nothing is started: the lane is left free, not calculating for ever. The lane
    // and whoever stops its worker are both on the view thread, so the worker cannot stop between the check and Post.
    private void Start(long version, Func<CancellationToken, T> job)
    {
        if (worker.Stopping.IsCancellationRequested)
        {
            return;
        }

        var running = CancellationTokenSource.CreateLinkedTokenSource(worker.Stopping);
        _running = running;
        var token = running.Token;
        worker.Post(() => Volatile.Write(ref _done, new Done(version, Run(job, token), running)));
    }

    // In the worker: a failure must not end its thread, and the client gives its own failures a text before this.
    private static T? Run(Func<CancellationToken, T> job, CancellationToken token)
    {
        try
        {
            return token.IsCancellationRequested ? null : job(token);
        }
#pragma warning disable CA1031 // A job that fails or is cancelled gives nothing; the worker goes on with the next.
        catch (Exception)
#pragma warning restore CA1031
        {
            return null;
        }
    }

    /// <param name="Source">The token source of the request, which tells its end from that of a cancelled one.</param>
    private sealed record Done(long Version, T? Result, CancellationTokenSource Source);
}

/// <summary>
/// Runs the job in the worker of the preview and leaves its result in a slot that the view takes in its frame. The
/// job reads an immutable capture, so nothing here touches the main thread.
/// </summary>
public sealed class ThreadPreviewExecutor(IPreviewWorker worker) : IPreviewExecutor
{
    // Technical values of a job that threw: the executor does not know what it was asked. No plan asked has an empty
    // id (PreviewQuery.Request refuses it), so this failure is never the current answer; it only frees the client.
    private const string UnknownPlan = "";
    private const long UnknownVersion = -1;
    private const long UnknownStep = -1;

    private PreviewResult? _done;

    /// <summary>On the worker the tools of the game share.</summary>
    public ThreadPreviewExecutor()
        : this(PreviewWorker.Shared)
    {
    }

    public void Start(Func<PreviewResult> job)
    {
        ArgumentNullException.ThrowIfNull(job);
        worker.Post(() => Volatile.Write(ref _done, Run(job)));
    }

    public bool TryTake([NotNullWhen(true)] out PreviewResult? result)
    {
        result = Interlocked.Exchange(ref _done, null);
        return result is not null;
    }

    // In the worker: a job that throws breaks its contract, but it is given as a failure, not lost, so the client that
    // waits for it is not left calculating for ever.
    private static PreviewResult Run(Func<PreviewResult> job)
    {
        try
        {
            return job();
        }
#pragma warning disable CA1031 // A failed job is a state of the preview, never a crash of the game.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            var error = string.IsNullOrEmpty(exception.Message) ? exception.GetType().Name : exception.Message;
            return PreviewResult.Failure(UnknownPlan, UnknownVersion, UnknownStep, error);
        }
    }
}
