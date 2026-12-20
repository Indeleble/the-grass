using System;
using System.Collections.Generic;
using System.Threading;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 062 (CA-H062-2 and 4): the worker of the preview is a thread of its own, stops clean, and a lane of it runs
/// one job and keeps one waiting, cancels the one that runs when another waits, and never gives a superseded result.
/// </summary>
public class PreviewWorkerTests
{
    // Only a limit so a broken worker fails instead of hanging; no test waits for it to pass.
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    // CA-H062-4: not Task.Run, whose pool is shared with everything else.
    [Fact]
    public void TheThreadExecutor_RunsOnTheWorkersOwnThread_NotOnThePool()
    {
        using var worker = new PreviewWorker();
        var executor = new ThreadPreviewExecutor(worker);
        var (onPool, threadId) = (true, 0);

        executor.Start(() =>
        {
            (onPool, threadId) = (Thread.CurrentThread.IsThreadPoolThread, Environment.CurrentManagedThreadId);
            return PreviewResult.Failure("road", 1, 0, "done");
        });

        Assert.True(SpinWait.SpinUntil(() => executor.TryTake(out _), Deadline));
        Assert.False(onPool);
        Assert.Equal(worker.ThreadId, threadId);
    }

    // CA-H062-4: closing the tool or the game cancels the job that runs, ends the thread and takes no more jobs.
    [Fact]
    public void Disposing_CancelsTheRunningJob_AndEndsTheThread()
    {
        var worker = new PreviewWorker();
        var lane = new PreviewLane<string>(worker);
        using var started = new ManualResetEventSlim();
        var cancelled = false;
        lane.Request(1, token =>
        {
            started.Set();
            cancelled = token.WaitHandle.WaitOne(Deadline);
            return "stopped";
        });
        Assert.True(started.Wait(Deadline, TestContext.Current.CancellationToken));

        worker.Dispose();

        Assert.True(cancelled);
        Assert.False(worker.IsAlive);
        Assert.Throws<ObjectDisposedException>(() => worker.Post(() => { }));
    }

    // CA-H062-4: the cancellation is cooperative, between the pieces of the job, as soon as another request waits.
    [Fact]
    public void ANewRequest_CancelsTheJobThatRuns()
    {
        var worker = new ManualWorker();
        var lane = new PreviewLane<string>(worker);
        var tokens = new List<CancellationToken>();
        lane.Request(1, token =>
        {
            tokens.Add(token);
            return "one";
        });
        worker.RunNext();

        lane.Request(2, _ => "two");

        Assert.True(Assert.Single(tokens).IsCancellationRequested);
    }

    // CA-H062-2: the answer of a version that a newer request superseded is never given, even if it ended.
    [Fact]
    public void TheResultOfASupersededVersion_IsNeverGiven()
    {
        var worker = new ManualWorker();
        var lane = new PreviewLane<string>(worker);
        lane.Request(1, _ => "one");
        worker.RunNext();
        lane.Request(2, _ => "two");

        Assert.False(lane.TryCollect(out _));
        worker.RunNext();
        Assert.True(lane.TryCollect(out var result));
        Assert.Equal("two", result);
        Assert.False(lane.IsCalculating);
    }

    // ADR-0016 D7: one job runs and one waits; a new request replaces the one that waits.
    [Fact]
    public void OneJobRuns_AndOnlyTheNewestWaits()
    {
        var worker = new ManualWorker();
        var lane = new PreviewLane<string>(worker);
        var ran = new List<string>();
        foreach (var version in new[] { 1, 2, 3 })
        {
            lane.Request(version, _ =>
            {
                ran.Add($"v{version}");
                return $"v{version}";
            });
        }

        Assert.Equal(1, worker.Waiting);
        worker.RunNext();
        Assert.False(lane.TryCollect(out _));
        worker.RunNext();

        Assert.True(lane.TryCollect(out var result));
        Assert.Equal("v3", result);
        Assert.Equal(["v3"], ran);
        Assert.Equal(0, worker.Waiting);
    }

    [Fact]
    public void TheInlineWorker_GivesTheResultAtOnce()
    {
        var lane = new PreviewLane<string>(InlinePreviewWorker.Instance);

        lane.Request(1, _ => "one");

        Assert.True(lane.TryCollect(out var result));
        Assert.Equal("one", result);
        Assert.False(lane.IsCalculating);
    }

    // CA-H062-3: a job that throws gives nothing, frees the lane and leaves the worker running.
    [Fact]
    public void AJobThatThrows_GivesNothing_AndTheNextRuns()
    {
        using var worker = new PreviewWorker();
        var lane = new PreviewLane<string>(worker);

        lane.Request(1, _ => throw new InvalidOperationException("broken"));
        Assert.True(SpinWait.SpinUntil(() => !lane.TryCollect(out _) && !lane.IsCalculating, Deadline));
        lane.Request(2, _ => "two");

        string? result = null;
        Assert.True(SpinWait.SpinUntil(() => lane.TryCollect(out result), Deadline));
        Assert.Equal("two", result);
    }

    // Review of story 062, m2: the job of an executor that throws reaches its client as a failure, and the next runs.
    [Fact]
    public void AnExecutorJobThatThrows_GivesAFailure_AndTheNextRuns()
    {
        var worker = new ManualWorker();
        var executor = new ThreadPreviewExecutor(worker);

        executor.Start(() => throw new InvalidOperationException("broken"));
        var thrown = Record.Exception(worker.RunNext);

        Assert.Null(thrown);
        Assert.True(executor.TryTake(out var failure));
        Assert.False(failure.Succeeded);
        Assert.Equal("broken", failure.Error);
        executor.Start(() => PreviewResult.Failure("road", 2, 0, "next"));
        worker.RunNext();
        Assert.True(executor.TryTake(out var next));
        Assert.Equal(2, next.Version);
    }

    // Review of story 062, m2: a job posted straight to the worker that throws does not end its thread.
    [Fact]
    public void AJobPostedToTheWorkerThatThrows_DoesNotEndItsThread()
    {
        using var worker = new PreviewWorker();
        using var ran = new ManualResetEventSlim();

        worker.Post(() => throw new InvalidOperationException("broken"));
        worker.Post(ran.Set);

        Assert.True(ran.Wait(Deadline, TestContext.Current.CancellationToken));
        Assert.True(worker.IsAlive);
    }

    // Closing the drawing drops what waits and cancels what runs; nothing arrives afterwards.
    [Fact]
    public void Cancelling_DropsTheWaitingRequest_AndGivesNothing()
    {
        var worker = new ManualWorker();
        var lane = new PreviewLane<string>(worker);
        lane.Request(1, token => token.IsCancellationRequested ? "cancelled" : "one");
        lane.Request(2, _ => "two");

        lane.Cancel();
        worker.RunNext();

        Assert.False(lane.TryCollect(out _));
        Assert.Equal(0, worker.Waiting);
        Assert.False(lane.IsCalculating);
    }
}

/// <summary>Holds each job until the test runs it, so the order of the events is the test's and there is no race.</summary>
internal sealed class ManualWorker : IPreviewWorker
{
    private readonly Queue<Action> _jobs = new();

    public CancellationToken Stopping => CancellationToken.None;

    public int Waiting => _jobs.Count;

    public void Post(Action job) => _jobs.Enqueue(job);

    public void RunNext()
    {
        Assert.True(_jobs.Count > 0, "No job waits in the worker");
        _jobs.Dequeue()();
    }

    public void RunAll()
    {
        while (_jobs.Count > 0)
        {
            RunNext();
        }
    }
}
