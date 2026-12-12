using System;
using System.Threading;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Tests.Guardado;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

// montaje 005. No test waits on the clock: the time limits only keep a deadlock from hanging the run.
public class RunBetweenStepsTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    // CA-MON005-1.
    [Fact]
    public void Inline_RunsTheActionAtOnceOnTheCallerAndReturnsItsResult()
    {
        var runner = new InlineSimulationRunner(new FakeWorld().World);
        var ran = 0;

        var thread = runner.RunBetweenSteps(() =>
        {
            ran++;
            return Environment.CurrentManagedThreadId;
        });

        Assert.Equal(1, ran);
        Assert.Equal(Environment.CurrentManagedThreadId, thread);
    }

    // CA-MON005-2.
    [Fact]
    public void Threaded_AskedDuringAStep_RunsOnTheSimulationThreadAfterThatStepAndBeforeTheNext()
    {
        using var gate = new StepGate(atStep: 3);
        var world = new FakeWorld();
        world.DuringStep = () => gate.Hold(world.World.StepCount + 1);
        using var runner = new ThreadedSimulationRunner(world.World);
        runner.Authorize(10);
        gate.WaitUntilReached();

        var asking = Asking.Start(
            () => runner.RunBetweenSteps(() => (world.World.StepCount, Thread.CurrentThread.Name)));
        var queued = SpinWait.SpinUntil(() => runner.PendingBetweenSteps == 1, Limit);
        gate.Open();

        Assert.Equal((3L, "simulation"), asking.Result());
        Assert.True(queued);
        runner.WaitUntilIdle();
        Assert.Equal(10, world.World.StepCount);
    }

    // CA-MON005-2: in pause too.
    [Fact]
    public void Threaded_Paused_ServesTheActionAndReturnsItsResult()
    {
        using var runner = new ThreadedSimulationRunner(new FakeWorld().World);

        var asking = Asking.Start(() => runner.RunBetweenSteps(() => Thread.CurrentThread.Name));

        Assert.Equal("simulation", asking.Result());
    }

    // CA-MON005-3.
    [Fact]
    public void Threaded_AnActionThatThrows_ReachesTheCallerAndTheRunnerGoesOn()
    {
        var world = new FakeWorld();
        using var runner = new ThreadedSimulationRunner(world.World);
        var defect = new InvalidTimeZoneException("broken");

        var asking = Asking.Start(() => runner.RunBetweenSteps<int>(() => throw defect));

        Assert.Same(defect, Assert.Throws<InvalidTimeZoneException>(() => asking.Result()));
        runner.Authorize(5);
        runner.WaitUntilIdle();
        Assert.Equal(5, world.World.StepCount);
        Assert.Equal(7, Asking.Start(() => runner.RunBetweenSteps(() => 7)).Result());
    }

    // A world whose step failed is not to be read, as in HashState.
    [Fact]
    public void Threaded_AfterAStepThatFailed_Throws()
    {
        var defect = new InvalidTimeZoneException("broken");
        var world = new FakeWorld { DuringStep = () => throw defect };
        using var runner = new ThreadedSimulationRunner(world.World);
        runner.Authorize(1);
        runner.WaitUntilIdle();

        var asking = Asking.Start(() => runner.RunBetweenSteps(() => 7));

        Assert.Same(defect, Assert.Throws<InvalidOperationException>(() => asking.Result()).InnerException);
    }

    [Fact]
    public void Threaded_PendingWhenTheStepFails_IsRefusedWithoutRunning()
    {
        using var gate = new StepGate(atStep: 1);
        var defect = new InvalidTimeZoneException("broken");
        var world = new FakeWorld();
        world.DuringStep = () =>
        {
            gate.Hold(1);
            throw defect;
        };
        using var runner = new ThreadedSimulationRunner(world.World);
        runner.Authorize(1);
        gate.WaitUntilReached();
        var ran = false;
        var asking = Asking.Start(() => runner.RunBetweenSteps(() => ran = true));
        var queued = SpinWait.SpinUntil(() => runner.PendingBetweenSteps == 1, Limit);
        gate.Open();

        Assert.Same(defect, Assert.Throws<InvalidOperationException>(() => asking.Result()).InnerException);
        Assert.True(queued);
        Assert.False(ran);
    }

    // The simulation thread would wait for itself.
    [Fact]
    public void Threaded_AskedFromTheSimulationThread_Throws()
    {
        using var runner = new ThreadedSimulationRunner(new FakeWorld().World);

        var asking = Asking.Start(
            () => runner.RunBetweenSteps(() => runner.RunBetweenSteps(() => 7)));

        Assert.Throws<InvalidOperationException>(() => asking.Result());
    }

    // Saving and hashing the same boundary is one action: asking for the hash there cannot wait for that action.
    [Fact]
    public void Threaded_HashAskedByTheActionItself_IsTheHashOfTheWorld()
    {
        var world = new FakeWorld();

        // Disposed only once answered: a thread waiting for itself would never be joined.
        var runner = new ThreadedSimulationRunner(world.World);
        runner.Authorize(3);
        runner.WaitUntilIdle();

        var hash = Asking.Start(() => runner.RunBetweenSteps(runner.HashState)).Result();

        Assert.Equal(world.World.ComputeHash().Total, hash);
        runner.Dispose();
    }

    // CA-MON005-7.
    [Fact]
    public void Dispose_WithAPendingAction_DoesNotHangAndRefusesIt()
    {
        using var gate = new StepGate(atStep: 3);
        var world = new FakeWorld();
        world.DuringStep = () => gate.Hold(world.World.StepCount + 1);
        var runner = new ThreadedSimulationRunner(world.World);
        runner.Authorize(10);
        gate.WaitUntilReached();
        var ran = false;
        var asking = Asking.Start(() => runner.RunBetweenSteps(() => ran = true));
        var queued = SpinWait.SpinUntil(() => runner.PendingBetweenSteps == 1, Limit);
        var closing = new Thread(runner.Dispose);

        closing.Start();
        var refused = SpinWait.SpinUntil(() => runner.PendingBetweenSteps == 0, Limit);
        gate.Open();

        Assert.True(closing.Join(Limit));
        Assert.True(queued && refused);
        Assert.Throws<ObjectDisposedException>(() => asking.Result());
        Assert.False(ran);
        Assert.Throws<ObjectDisposedException>(() => runner.RunBetweenSteps(() => 7));
    }

    // Asks from a thread of its own, keeping what it got for the test thread.
    private sealed class Asking<T>
    {
        private readonly Thread _thread;
        private T? _result;
        private Exception? _failure;

        public Asking(Func<T> ask)
        {
            _thread = new Thread(() => _failure = Record.Exception(() => { _result = ask(); }))
            {
                IsBackground = true,
            };
            _thread.Start();
        }

        public T Result()
        {
            Assert.True(_thread.Join(Limit), "The request was never answered.");
            if (_failure is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(_failure).Throw();
            }

            return _result!;
        }
    }

    private static class Asking
    {
        public static Asking<T> Start<T>(Func<T> ask) => new(ask);
    }

    // Stops the simulation thread inside one step until the test opens it.
    private sealed class StepGate(long atStep) : IDisposable
    {
        private readonly ManualResetEventSlim _reached = new();
        private readonly ManualResetEventSlim _open = new();

        public void Hold(long step)
        {
            if (step == atStep)
            {
                _reached.Set();
                _open.Wait();
            }
        }

        public void WaitUntilReached() => Assert.True(_reached.Wait(Limit));

        public void Open() => _open.Set();

        public void Dispose()
        {
            _reached.Dispose();
            _open.Dispose();
        }
    }
}
