using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 012: the query of the preview, off the main thread (ADR-0016 D7).</summary>
public sealed class PreviewQueryTests : IDisposable
{
    private const string Wood = "wood";
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private readonly CostEvaluator _evaluator = new();
    private readonly PreviewCapture _capture = new(new NoReaders(), 42);
    private readonly PreviewWorker _worker = new();

    public void Dispose() => _worker.Dispose();

    // CA-H106-3: the thread of the preview always has an owner who disposes of it.
    [Fact]
    public void NoWorker_IsSharedByDefault()
    {
        Assert.Null(typeof(PreviewWorker).GetProperty("Shared"));
        Assert.Null(typeof(ThreadPreviewExecutor).GetConstructor(Type.EmptyTypes));
    }

    private static PlanFingerprint FingerprintOf(int plan)
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddCost(Wood, plan);
        return evaluation.Fingerprint();
    }

    // CA-H012-1
    [Fact]
    public void ACorrectQuery_AnswersWithItsIdVersionStepEvaluationAndFingerprint()
    {
        var query = new PreviewQuery<int>(_evaluator, new InlinePreviewExecutor());

        query.Request("road", 1, 5, _capture);
        query.Collect();

        var current = Assert.IsType<PreviewResult>(query.Current);
        Assert.Equal(("road", 1L, 42L), (current.PlanId, current.Version, current.CaptureStep));
        Assert.Equal(new PlanCost(Wood, 5), Assert.Single(current.Evaluation!.Costs));
        Assert.True(current.Fingerprint.Matches(FingerprintOf(5)));
        Assert.True(current.Succeeded);
        Assert.True(query.CanConfirm);
        Assert.False(query.IsCalculating);
    }

    [Fact]
    public void BeforeAnyAnswer_NothingIsCurrentAndNothingConfirms()
    {
        var query = new PreviewQuery<int>(_evaluator, new InlinePreviewExecutor());

        Assert.Null(query.Current);
        Assert.False(query.CanConfirm);
    }

    // CA-H012-2
    [Fact]
    public void ANewRequest_ReplacesTheOneThatWaits_AndTheWaitingOneStartsWhenTheRunningEnds()
    {
        var executor = new ManualExecutor();
        var query = new PreviewQuery<int>(_evaluator, executor);

        query.Request("road", 1, 1, _capture);
        query.Request("road", 2, 2, _capture);
        query.Request("road", 3, 3, _capture);

        Assert.Equal(1, executor.Started);
        executor.Finish();
        query.Collect();
        Assert.Equal(2, executor.Started);
        executor.Finish();
        query.Collect();

        Assert.Equal([1, 3], _evaluator.Evaluated);
        Assert.Equal(3L, query.Current!.Version);
    }

    [Fact]
    public void WhileOneRuns_NoSecondOneStartsUntilItIsCollected()
    {
        var executor = new ManualExecutor();
        var query = new PreviewQuery<int>(_evaluator, executor);

        query.Request("road", 1, 1, _capture);
        executor.Finish();
        query.Request("road", 2, 2, _capture);

        Assert.Equal(1, executor.Started);
    }

    // CA-H012-3
    [Fact]
    public void TheResultOfASupersededVersion_IsOnlyTheLastReceivedWhileCalculating()
    {
        var executor = new ManualExecutor();
        var query = new PreviewQuery<int>(_evaluator, executor);
        query.Request("road", 1, 1, _capture);
        query.Request("road", 2, 2, _capture);

        executor.Finish();
        query.Collect();

        Assert.Null(query.Current);
        Assert.Equal(1L, query.LastReceived!.Version);
        Assert.True(query.IsCalculating);
        Assert.False(query.CanConfirm);
    }

    [Fact]
    public void TheResultOfAnotherPlan_IsNeverGivenAsCurrent()
    {
        var executor = new ManualExecutor();
        var query = new PreviewQuery<int>(_evaluator, executor);
        query.Request("road", 1, 1, _capture);
        query.Request("wall", 1, 2, _capture);

        executor.Finish();
        query.Collect();

        Assert.Null(query.Current);
        Assert.Equal("road", query.LastReceived!.PlanId);
        Assert.False(query.CanConfirm);
    }

    [Fact]
    public void TheResultOfTheRequestedVersion_BecomesCurrentWhenItArrives()
    {
        var executor = new ManualExecutor();
        var query = new PreviewQuery<int>(_evaluator, executor);
        query.Request("road", 1, 1, _capture);
        query.Request("road", 2, 2, _capture);
        executor.Finish();
        query.Collect();

        executor.Finish();
        query.Collect();

        Assert.Equal(2L, query.Current!.Version);
        Assert.False(query.IsCalculating);
        Assert.True(query.CanConfirm);
    }

    // CA-H012-4
    [Fact]
    public void AnExceptionOfTheEvaluator_IsAnErrorState_AndNothingConfirms()
    {
        _evaluator.FailWith = new InvalidOperationException("broken");
        var query = new PreviewQuery<int>(_evaluator, new InlinePreviewExecutor());

        query.Request("road", 1, 1, _capture);
        query.Collect();

        var current = query.Current!;
        Assert.False(current.Succeeded);
        Assert.Contains("broken", current.Error, StringComparison.Ordinal);
        Assert.Null(current.Evaluation);
        Assert.False(current.Fingerprint.IsValid);
        Assert.False(query.CanConfirm);
    }

    [Fact]
    public void ACorrectQueryAfterAnError_ConfirmsAgain()
    {
        _evaluator.FailWith = new InvalidOperationException("broken");
        var query = new PreviewQuery<int>(_evaluator, new InlinePreviewExecutor());
        query.Request("road", 1, 1, _capture);
        query.Collect();

        _evaluator.FailWith = null;
        query.Request("road", 2, 1, _capture);
        query.Collect();

        Assert.True(query.CanConfirm);
    }

    // A failure result needs a text: without one, the thread executor would never leave a result.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnExceptionWithAnEmptyMessage_IsAnErrorStateNamingItsType(bool threaded)
    {
        _evaluator.FailWith = new InvalidOperationException(string.Empty);
        IPreviewExecutor executor = threaded ? new ThreadPreviewExecutor(_worker) : new InlinePreviewExecutor();
        var query = new PreviewQuery<int>(_evaluator, executor);

        query.Request("road", 1, 1, _capture);
        Settle(query);

        var current = query.Current!;
        Assert.False(current.Succeeded);
        Assert.Equal(nameof(InvalidOperationException), current.Error);
        Assert.False(query.CanConfirm);
    }

    // CA-H012-5
    [Fact]
    public void TheThreadExecutor_AnswersLikeTheInlineOne_ForTheSameRequests()
    {
        var inline = Answers(new InlinePreviewExecutor());
        var threaded = Answers(new ThreadPreviewExecutor(_worker));

        Assert.Equal(inline, threaded);
        Assert.Equal(("road", 5L, FingerprintOf(5).Value), threaded);
    }

    [Fact]
    public void TheThreadExecutor_EvaluatesOffTheCallingThread_AndOnlyDeliversOnCollect()
    {
        var query = new PreviewQuery<int>(_evaluator, new ThreadPreviewExecutor(_worker));

        query.Request("road", 1, 1, _capture);
        Settle(query);

        Assert.NotEqual(Environment.CurrentManagedThreadId, _evaluator.ThreadIds.Single());
        Assert.Equal(1L, query.Current!.Version);
    }

    [Fact]
    public void TheThreadExecutor_KeepsTheResultUntilCollected()
    {
        var executor = new ThreadPreviewExecutor(_worker);
        executor.Start(() => PreviewResult.Failure("road", 1, 0, "late"));

        Assert.True(SpinWait.SpinUntil(() => executor.TryTake(out _), Deadline));
        Assert.False(executor.TryTake(out _));
    }

    private (string Id, long Version, ulong Fingerprint) Answers(IPreviewExecutor executor)
    {
        var query = new PreviewQuery<int>(new CostEvaluator(), executor);
        query.Request("wall", 1, 9, _capture);
        Settle(query);
        for (var version = 1; version <= 5; version++)
        {
            query.Request("road", version, version, _capture);
        }

        Settle(query);
        return (query.Current!.PlanId, query.Current.Version, query.Current.Fingerprint.Value);
    }

    private static void Settle(PreviewQuery<int> query)
    {
        var settled = SpinWait.SpinUntil(
            () =>
            {
                query.Collect();
                return !query.IsCalculating;
            },
            Deadline);
        Assert.True(settled);
    }

    private sealed class CostEvaluator : IPlanEvaluator<int>
    {
        public List<int> Evaluated { get; } = [];

        public List<int> ThreadIds { get; } = [];

        public Exception? FailWith { get; set; }

        public void Evaluate(in int plan, IWorldReaders world, PlanEvaluation result)
        {
            lock (Evaluated)
            {
                Evaluated.Add(plan);
                ThreadIds.Add(Environment.CurrentManagedThreadId);
            }

            if (FailWith is not null)
            {
                throw FailWith;
            }

            result.AddCost(Wood, plan);
        }
    }

    // Holds each job until the test finishes it, so that the order of the events is the test's.
    private sealed class ManualExecutor : IPreviewExecutor
    {
        private Func<PreviewResult>? _running;
        private PreviewResult? _done;

        public int Started { get; private set; }

        public void Start(Func<PreviewResult> job)
        {
            Assert.Null(_running);
            _running = job;
            Started++;
        }

        public void Finish()
        {
            _done = _running!();
            _running = null;
        }

        public bool TryTake([NotNullWhen(true)] out PreviewResult? result)
        {
            result = _done;
            _done = null;
            return result is not null;
        }
    }

    private sealed class NoReaders : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException();

        public ITerrainReader Terrain => throw new NotSupportedException();
    }
}
