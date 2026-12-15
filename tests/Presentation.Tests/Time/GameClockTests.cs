using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story herramientas-de-trazado 007: the game advances from the frames, which never wait (TD-484).</summary>
public sealed class GameClockTests
{
    private const int FiftyTimes = 4;
    private static readonly TimeSpan FrameLength = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    // CA-H007-1: paused, no step is authorized; resumed, each frame runs the steps due.
    [Fact]
    public void Paused_AuthorizesNothing_AndResumedPublishesTheStepsDue()
    {
        var time = new ManualTime();
        var runner = new FakeRunner();
        using var clock = Clock(runner, time, new Released(), () => { });
        for (var frame = 0; frame < 60; frame++)
        {
            time.Now += FrameLength;
            Assert.Empty(clock.Frame());
        }

        Assert.Empty(runner.Run);
        clock.ChooseSpeed(FiftyTimes);
        var published = new List<long>();
        for (var frame = 0; frame < 60; frame++)
        {
            time.Now += FrameLength;
            published.AddRange(clock.Frame().Select(result => result.Step));
        }

        Assert.NotEmpty(published);
        Assert.Equal(runner.Run.GetRange(0, published.Count), published);
    }

    // CA-H007-1: a pause asked between frames takes effect in the next one.
    [Fact]
    public void Pause_StopsAuthorizingSteps()
    {
        var time = new ManualTime();
        var runner = new FakeRunner();
        using var clock = Clock(runner, time, new Released(), () => { });
        clock.Resume();
        Frames(clock, time, 120);

        clock.Pause();
        Frames(clock, time, 1);
        var authorized = runner.Run.Count;
        Frames(clock, time, 120);

        Assert.True(authorized > 0);
        Assert.Equal(authorized, runner.Run.Count);
    }

    // CA-H007-2 (TD-484): the thread of the frames is also the render thread a step waits for.
    [Fact]
    public async Task AStepThatWaitsForTheRenderThread_NeverHoldsAFrame()
    {
        using var render = new RenderThreadDouble();
        var time = new ManualTime();
        using var runner = new RenderBoundRunner(render);
        using var clock = Clock(runner, time, runner, render.Close);
        using var stop = new CancellationTokenSource();
        const int stepsToPublish = 3;
        var published = 0;

        // No wall-clock measure: the frames go on until the runner thread has published some steps, however late
        // the scheduler runs it. A frame that waited for its step would never return, and only that hits the patience.
        var frames = Task.Factory.StartNew(
            () =>
            {
                clock.ChooseSpeed(FiftyTimes);
                while (published < stepsToPublish && !stop.IsCancellationRequested)
                {
                    time.Now += FrameLength;
                    published += clock.Frame().Count;
                    render.ServePending();
                }
            },
            TestContext.Current.CancellationToken,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        var finished = await Finishes(frames);
        await stop.CancelAsync();
        Assert.True(finished, "a frame waited for the step that waits for it");
        Assert.True(published >= stepsToPublish);
    }

    // CA-H007-4: releasing with a step in flight on the render thread ends: the render thread is closed first.
    [Fact]
    public async Task Dispose_WithAStepWaitingForTheRenderThread_ClosesItBeforeTheRunner()
    {
        using var render = new RenderThreadDouble();
        var time = new ManualTime();
        var runner = new RenderBoundRunner(render);
        var order = new List<string>();
        var clock = Clock(runner, time, new Released(() => { order.Add("runner"); runner.Dispose(); }), () =>
        {
            order.Add("render");
            render.Close();
        });
        clock.Resume();

        // The first frame takes the resume; the second authorizes the first step.
        Frames(clock, time, 2);
        Assert.True(render.WaitForPending(Patience), "no step reached the render thread");

        var release = Task.Run(clock.Dispose, TestContext.Current.CancellationToken);

        Assert.True(await Finishes(release), "releasing waited for the step that waits for the render thread");
        Assert.Equal(["render", "runner"], order);
    }

    [Fact]
    public void Dispose_CanBeRepeated()
    {
        var released = 0;
        var clock = Clock(new FakeRunner(), new ManualTime(), new Released(() => released++), () => { });

        clock.Dispose();
        clock.Dispose();

        Assert.Equal(1, released);
    }

    private static GameClock Clock(ISimulationRunner runner, ManualTime time, IDisposable lifetime, Action closeRenderThread)
    {
        var planner = new StepPlanner(Proposed(), StepSeconds);
        planner.FinishSettling();
        var steps = new StepClock(planner, runner, time, new Calendar(StepSeconds, 15, 6 * 3_600));
        return new GameClock(steps, lifetime, closeRenderThread);
    }

    private static async Task<bool> Finishes(Task work) =>
        await Task.WhenAny(work, Task.Delay(Patience, TestContext.Current.CancellationToken)) == work;

    private static void Frames(GameClock clock, ManualTime time, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            time.Now += FrameLength;
            clock.Frame();
        }
    }

    private sealed class Released(Action? onDispose = null) : IDisposable
    {
        public void Dispose() => onDispose?.Invoke();
    }

    /// <summary>
    /// Stands for the render thread of the engine: work asked from elsewhere runs only when the thread that owns it
    /// serves it, between its frames, and a close ends every wait.
    /// </summary>
    private sealed class RenderThreadDouble : IDisposable
    {
        private readonly ConcurrentQueue<TaskCompletionSource> _pending = new();
        private readonly CancellationTokenSource _closed = new();
        private readonly SemaphoreSlim _asked = new(0);

        public void Run()
        {
            var call = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending.Enqueue(call);
            _asked.Release();
            call.Task.Wait(_closed.Token);
        }

        public void ServePending()
        {
            while (_pending.TryDequeue(out var call))
            {
                call.TrySetResult();
            }
        }

        public bool WaitForPending(TimeSpan patience) => _asked.Wait(patience);

        public void Close() => _closed.Cancel();

        public void Dispose()
        {
            _closed.Dispose();
            _asked.Dispose();
        }
    }

    /// <summary>A runner on a thread of its own whose every step needs a work of the render thread.</summary>
    private sealed class RenderBoundRunner : ISimulationRunner, IDisposable
    {
        private readonly RenderThreadDouble _render;
        private readonly ConcurrentQueue<StepResult> _results = new();
        private readonly Thread _thread;
        private readonly object _gate = new();
        private long _authorized;
        private long _done;
        private bool _closed;

        public RenderBoundRunner(RenderThreadDouble render)
        {
            _render = render;
            _thread = new Thread(Run) { IsBackground = true };
            _thread.Start();
        }

        public void Authorize(long upToStep)
        {
            lock (_gate)
            {
                _authorized = Math.Max(_authorized, upToStep);
                Monitor.PulseAll(_gate);
            }
        }

        public void RevokeNotStarted()
        {
            lock (_gate)
            {
                _authorized = _done;
            }
        }

        public bool TryTakeResult(out StepResult result) => _results.TryDequeue(out result);

        public ulong HashState() => throw new InvalidOperationException("The frames never wait for a hash.");

        public T RunBetweenSteps<T>(Func<T> action) => throw new InvalidOperationException("The frames never wait.");

        public void Dispose()
        {
            lock (_gate)
            {
                _closed = true;
                Monitor.PulseAll(_gate);
            }

            _thread.Join();
        }

        private void Run()
        {
            while (TryTakeStep(out var step))
            {
                try
                {
                    _render.Run();
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                _results.Enqueue(new StepResult(step, false, false, null));
            }
        }

        private bool TryTakeStep(out long step)
        {
            lock (_gate)
            {
                while (!_closed && _done >= _authorized)
                {
                    Monitor.Wait(_gate);
                }

                step = ++_done;
                return !_closed;
            }
        }
    }
}
