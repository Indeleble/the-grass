using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

internal sealed class ManualTime : IRealTimeSource
{
    public TimeSpan Now { get; set; }
}

/// <summary>A runner whose cost is a number of steps it may finish in each frame.</summary>
internal sealed class FakeRunner : ISimulationRunner, ICriticalAlertSource
{
    private readonly Queue<StepResult> _results = [];
    private long _authorized;
    private double _credit;

    /// <summary>Steps it finishes per frame; null runs them as they are authorized.</summary>
    public double? StepsPerFrame { get; set; }

    public Dictionary<long, string[]> Alerts { get; } = [];

    public List<long> Run { get; } = [];

    private long Done => Run.Count == 0 ? 0 : Run[^1];

    public void Authorize(long upToStep)
    {
        _authorized = Math.Max(_authorized, upToStep);
        if (StepsPerFrame is null)
        {
            Finish(int.MaxValue);
        }
    }

    public void RevokeNotStarted() => _authorized = Done;

    public bool TryTakeResult(out StepResult result) => _results.TryDequeue(out result);

    public ulong HashState() => (ulong)Done;

    public T RunBetweenSteps<T>(Func<T> action) => action();

    public IReadOnlyList<string> NewCriticalAlerts(long step) => Alerts.GetValueOrDefault(step, []);

    /// <summary>Does the work of one frame.</summary>
    public void Work()
    {
        if (StepsPerFrame is not { } perFrame)
        {
            return;
        }

        _credit = Math.Min(_credit + perFrame, Math.Ceiling(perFrame));
        _credit -= Finish((int)_credit);
    }

    private int Finish(int budget)
    {
        var finished = 0;
        while (finished < budget && Done < _authorized)
        {
            var step = Done + 1;
            Run.Add(step);
            _results.Enqueue(new(step, Alerts.ContainsKey(step), step % (86_400 / StepSeconds) == 1_080, null));
            finished++;
        }

        return finished;
    }
}

/// <summary>A planner, a clock of steps and their doubles, walked frame by frame at 60 fps.</summary>
internal sealed class ClockRig
{
    public static readonly TimeSpan FrameLength = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    public const int OneTimes = 2;
    public const int FiveTimes = 3;
    public const int FiftyTimes = 4;

    public ClockRig(TimeSettings? settings = null, int startSecondOfDay = 6 * 3_600, int? stepCap = null)
    {
        Planner = new StepPlanner(settings ?? Proposed(), StepSeconds);
        AutoPause = new AutoPause(Runner, settings ?? Proposed(), StepSeconds);
        Guard = new ResumeGuard(settings ?? Proposed());
        Clock = new StepClock(
            Planner, Runner, Time, new Calendar(StepSeconds, 15, startSecondOfDay), stepCap, AutoPause, Guard);
        Planner.FinishSettling();
    }

    public AutoPause AutoPause { get; }

    public ResumeGuard Guard { get; }

    /// <summary>The frame at a given instant.</summary>
    public void FrameAt(TimeSpan instant, params TimeInput[] inputs)
    {
        Time.Now = instant;
        Runner.Work();
        Published.AddRange(Clock.Frame(inputs).Select(result => result.Step));
    }

    public ManualTime Time { get; } = new();

    public FakeRunner Runner { get; } = new();

    public StepPlanner Planner { get; }

    public StepClock Clock { get; }

    public List<long> Published { get; } = [];

    /// <summary>The next frame, one frame length later.</summary>
    public IReadOnlyList<StepResult> Frame(params TimeInput[] inputs)
    {
        Time.Now += FrameLength;
        Runner.Work();
        var results = Clock.Frame(inputs);
        Published.AddRange(results.Select(result => result.Step));
        return results;
    }

    public void Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            Frame();
        }
    }

    public void Resume(int speed = OneTimes) => Frame(new TimeInput(TimeAction.ChooseSpeed, speed));
}
