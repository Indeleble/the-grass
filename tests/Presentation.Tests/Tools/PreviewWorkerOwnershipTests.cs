using System;
using System.Threading;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 063: the worker of the plan belongs to the game that made it, so it stops with it without hanging the close,
/// and a lane of a stopped worker, or one that is closed, is left neither calculating nor holding its token source.
/// </summary>
public class PreviewWorkerOwnershipTests
{
    // CA-H063-2: the bound the test gives Dispose; the worker waits for its thread much less than this.
    private static readonly TimeSpan DisposeBound = TimeSpan.FromSeconds(1);

    // A short wait for the thread, so the test does not spend the one of the game.
    private static readonly TimeSpan ShortJoin = TimeSpan.FromMilliseconds(50);

    // Only a limit so a broken worker fails instead of hanging; no test waits for it to pass.
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    // CA-H063-2: a job that never looks at its token does not keep the game from closing.
    [Fact]
    public void Dispose_Returns_WhenAJobIgnoresItsToken()
    {
        var worker = new PreviewWorker(ShortJoin);
        using var started = new ManualResetEventSlim();
        using var never = new ManualResetEventSlim();
        worker.Post(() =>
        {
            started.Set();
            never.Wait();
        });
        Assert.True(started.Wait(Deadline, TestContext.Current.CancellationToken));

        try
        {
            // A thread of its own, so a Dispose that hangs fails the test instead of hanging it.
            var disposing = new Thread(worker.Dispose) { IsBackground = true };
            disposing.Start();

            Assert.True(disposing.Join(DisposeBound), "Dispose did not return");
        }
        finally
        {
            // Lets the abandoned thread end; it is a background one, so it would not keep the process alive anyway.
            never.Set();
        }
    }

    // CA-H063-3 (a): the request that waited behind the one that ran is not posted to the stopped worker.
    [Fact]
    public void TheRequestThatWaited_IsNotStarted_OnAStoppedWorker()
    {
        var worker = new PreviewWorker();
        var lane = new PreviewLane<string>(worker);
        using var started = new ManualResetEventSlim();
        lane.Request(1, token =>
        {
            started.Set();
            token.WaitHandle.WaitOne(Deadline);
            return "one";
        });
        Assert.True(started.Wait(Deadline, TestContext.Current.CancellationToken));
        lane.Request(2, _ => "two");

        worker.Dispose();
        var thrown = Record.Exception(() => lane.TryCollect(out _));

        Assert.Null(thrown);
        Assert.False(lane.IsCalculating);
    }

    // CA-H063-3 (b): asking a stopped worker neither throws nor leaves the lane calculating.
    [Fact]
    public void ARequest_OnAStoppedWorker_DoesNotThrow_AndIsNotCalculating()
    {
        var worker = new PreviewWorker();
        worker.Dispose();
        var lane = new PreviewLane<string>(worker);

        var thrown = Record.Exception(() => lane.Request(1, _ => "one"));

        Assert.Null(thrown);
        Assert.False(lane.IsCalculating);
    }

    // CA-H063-3: a job that waited in the queue of the worker is dropped by Dispose and never ends; its lane is
    // freed by the next collection.
    [Fact]
    public void AJobDroppedByDispose_DoesNotLeaveItsLaneCalculating()
    {
        var worker = new PreviewWorker();
        var first = new PreviewLane<string>(worker);
        var second = new PreviewLane<string>(worker);
        using var started = new ManualResetEventSlim();
        first.Request(1, token =>
        {
            started.Set();
            token.WaitHandle.WaitOne(Deadline);
            return "one";
        });
        Assert.True(started.Wait(Deadline, TestContext.Current.CancellationToken));
        second.Request(1, _ => "queued");

        worker.Dispose();
        _ = second.TryCollect(out _);

        Assert.False(second.IsCalculating);
    }

    // CA-H063-4: closing the lane lets go of the token source of the request that runs, not only cancels it.
    [Fact]
    public void Cancelling_DisposesTheSourceOfTheRunningRequest()
    {
        using var worker = new PreviewWorker();
        var lane = new PreviewLane<string>(worker);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var token = CancellationToken.None;
        lane.Request(1, cancel =>
        {
            token = cancel;
            started.Set();
            // The job does not look at its token: the test reads it after the lane is closed.
            release.Wait(Deadline, CancellationToken.None);
            return "one";
        });
        Assert.True(started.Wait(Deadline, TestContext.Current.CancellationToken));

        lane.Cancel();
        release.Set();

        Assert.True(token.IsCancellationRequested);
        Assert.Throws<ObjectDisposedException>(() => token.WaitHandle);
    }

    // CA-H063-4: after closing, the result of the job that ran then is never given, nor does it free a newer request.
    [Fact]
    public void AfterCancelling_TheLaneIsAskedAgain_AndOnlyTheNewResultIsGiven()
    {
        var worker = new ManualWorker();
        var lane = new PreviewLane<string>(worker);
        lane.Request(1, _ => "one");

        lane.Cancel();
        lane.Request(2, _ => "two");
        worker.RunNext();

        Assert.False(lane.TryCollect(out _));
        Assert.True(lane.IsCalculating);
        worker.RunNext();
        Assert.True(lane.TryCollect(out var result));
        Assert.Equal("two", result);
        Assert.False(lane.IsCalculating);
    }

    // CA-H063-5 (no regression): in the usual case the bound of CA-H063-2 leaves no thread alive.
    [Fact]
    public void TenWorkersCreatedAndDisposed_LeaveNoThreadAlive()
    {
        var workers = new PreviewWorker[10];
        for (var index = 0; index < workers.Length; index++)
        {
            workers[index] = new PreviewWorker();
            workers[index].Dispose();
        }

        Assert.All(workers, worker => Assert.False(worker.IsAlive));
    }
}
