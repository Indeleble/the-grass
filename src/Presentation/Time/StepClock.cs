using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;

namespace TheGrass.Presentation.Time;

/// <summary>
/// The clock of steps (partida/tiempo, «when a step ends»): each step takes a stretch of the injected clock,
/// is authorized when it starts and published when it ends. It never waits for the frames.
/// </summary>
public sealed class StepClock
{
    // ADR-0002 D8: the cap is two frames' worth of steps at 60 frames per second.
    private const int CapInFrames = 2;
    private const int NominalFramesPerSecond = 60;

    private readonly StepPlanner _planner;
    private readonly ISimulationRunner _runner;
    private readonly IRealTimeSource _time;
    private readonly Calendar _calendar;
    private readonly int? _stepCap;
    private readonly AutoPause? _autoPause;
    private readonly ResumeGuard? _guard;

    private TimeSpan _previousFrame;

    // Steps authorized and not published yet, in order.
    private readonly List<Stretch> _stretches = [];
    private readonly List<StepResult> _published = [];

    private long _nextStep = 1;
    private TimeSpan _nextStart;

    /// <param name="stepCap">Most steps authorized and not finished; null for the one of ADR-0002 D8.</param>
    public StepClock(
        StepPlanner planner,
        ISimulationRunner runner,
        IRealTimeSource time,
        Calendar calendar,
        int? stepCap = null,
        AutoPause? autoPause = null,
        ResumeGuard? guard = null)
    {
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(calendar);

        _planner = planner;
        _runner = runner;
        _time = time;
        _calendar = calendar;
        _stepCap = stepCap;
        _autoPause = autoPause;
        _guard = guard;
    }

    private bool IsRunning => _planner.Effective.Run == TimeRunState.Running;

    /// <summary>One frame: runs the steps due, publishes those ended and only then takes the inputs.</summary>
    /// <returns>The results published in this frame, in step order.</returns>
    public IReadOnlyList<StepResult> Frame(params TimeInput[] inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var now = _time.Now;
        _published.Clear();
        TakeResults();

        // A change that takes effect with a publication lets the next steps run in this same frame.
        TimeControlState before;
        do
        {
            before = _planner.Effective;
            Execute(now);
            Publish(now);
        }
        while (IsRunning && _planner.Effective != before);

        foreach (var input in inputs)
        {
            Take(input, now);
        }

        _previousFrame = now;
        return [.. _published];
    }

    /// <summary>
    /// The world time of the clock of steps minus what is pending (rule 11), in seconds since the first step:
    /// the step whose stretch holds <paramref name="now"/> counts in part; with late steps, the first of them.
    /// </summary>
    public double AdvancedWorldSeconds(TimeSpan now)
    {
        var step = _nextStep;
        var fraction = 0.0;
        foreach (var stretch in _stretches)
        {
            if (stretch.End <= now && stretch.Result is null)
            {
                step = stretch.Step;
                break;
            }

            if (stretch.Start <= now && now < stretch.End)
            {
                step = stretch.Step;
                fraction = (double)(now - stretch.Start).Ticks / (stretch.End - stretch.Start).Ticks;
                break;
            }
        }

        return (step - 1 + fraction) * _planner.WorldStepSeconds;
    }

    public StretchProgress ProgressAt(TimeSpan now) => throw new NotImplementedException();

    /// <returns>The world seconds that F1 gives to a stretch of real time starting at a point of the world.</returns>
    public double DueWorldSeconds(double fromWorldSeconds, TimeSpan elapsed)
    {
        double stepSeconds = _planner.WorldStepSeconds;
        var position = fromWorldSeconds;
        double left = elapsed.Ticks;
        while (true)
        {
            var step = (long)(position / stepSeconds) + 1;
            double duration = Ticks(_planner.DurationAt(SecondOfDay(step))).Ticks;
            var end = step * stepSeconds;
            var toEnd = (end - position) / stepSeconds * duration;
            if (toEnd >= left)
            {
                return position + (left / duration * stepSeconds) - fromWorldSeconds;
            }

            left -= toEnd;
            position = end;
        }
    }

    private void Execute(TimeSpan now)
    {
        if (!IsRunning || _planner.HasPendingRequest || IsHeldByAlert())
        {
            return;
        }

        var allowed = LoseTheBacklogBeyondTheCap(now);
        while (allowed-- > 0 && _nextStart <= now)
        {
            var duration = Ticks(_planner.BeginStep(SecondOfDay(_nextStep)));
            var stretch = new Stretch(_nextStep, _nextStart, duration);
            _stretches.Add(stretch);
            _nextStart += duration;
            _runner.Authorize(_nextStep++);
            TakeResults();

            // Nothing runs after a step whose alert is going to pause (D8).
            if (Pauses(stretch))
            {
                return;
            }
        }
    }

    private bool IsHeldByAlert() => _stretches.Any(Pauses);

    private bool Pauses(Stretch stretch) =>
        stretch.Result is { HasNewCriticalAlert: true } && _autoPause?.WouldPause(stretch.Step) == true;

    // Real time is lost, never steps: the clock jumps and the next step is the same it would have been.
    private int LoseTheBacklogBeyondTheCap(TimeSpan now)
    {
        if (_nextStart > now)
        {
            return 0;
        }

        var cap = _stepCap ?? CapFor(_planner.BeginStep(SecondOfDay(_nextStep)));
        var allowed = Math.Max(0, cap - _stretches.Count(stretch => stretch.Result is null));

        var due = new Queue<TimeSpan>();
        var start = _nextStart;
        var lost = TimeSpan.Zero;
        for (var step = _nextStep; start <= now; step++)
        {
            var duration = Ticks(_planner.BeginStep(SecondOfDay(step)));
            due.Enqueue(duration);
            start += duration;
            if (due.Count > Math.Max(allowed, 1))
            {
                lost += due.Dequeue();
            }
        }

        _nextStart += lost;
        return allowed;
    }

    private void Publish(TimeSpan now)
    {
        while (_stretches.Count > 0 && _stretches[0] is { Result: { } result } stretch && now >= stretch.End)
        {
            var pauses = Pauses(stretch);
            _stretches.RemoveAt(0);
            _published.Add(result);
            _planner.CompleteStep(pauses, anotherInProgress: _stretches.Count > 0);
            if (result.HasNewCriticalAlert)
            {
                PublishAlerts(stretch, now);
            }
        }
    }

    private void PublishAlerts(Stretch stretch, TimeSpan now)
    {
        var paused = _planner.Effective.Run == TimeRunState.AutoPaused;
        _autoPause?.Publish(stretch.Step, paused);
        if (paused)
        {
            // Late if an earlier frame was already past the end of the stretch and could not show it.
            _guard?.Open(stretch.End, now, late: _previousFrame >= stretch.End);
        }
    }

    private void TakeResults()
    {
        while (_runner.TryTakeResult(out var result))
        {
            var stretch = _stretches.Find(candidate => candidate.Step == result.Step);
            if (stretch is not null)
            {
                stretch.Result = result;
                continue;
            }

            // A step taken back too late had already started: it is published at once.
            _published.Add(result);
            _nextStep = Math.Max(_nextStep, result.Step + 1);
        }
    }

    private void Take(TimeInput input, TimeSpan now)
    {
        if (input.IsRepeat || IsGuarded(input, now))
        {
            return;
        }

        var wasRunning = IsRunning;
        _planner.Request(input);

        if (IsRunning && !wasRunning)
        {
            _nextStart = now;
        }
        else if (!IsRunning && wasRunning)
        {
            DropUnfinished();
        }
        else if (_planner.HasPendingRequest && IsLagging(now))
        {
            // With steps pending the action takes effect in its own frame and their time is lost (rule 11).
            DropUnfinished();
            _planner.ApplyRequestNow();
            _nextStart = now;
        }
    }

    // The guard only holds back what would resume; the pause button and a manual pause go through.
    private bool IsGuarded(TimeInput input, TimeSpan now)
    {
        var requested = _planner.Requested;
        var resumes = requested.Run != TimeRunState.Running && requested.Apply(input).Run == TimeRunState.Running;
        return resumes && _guard?.Blocks(input, now) == true;
    }

    private bool IsLagging(TimeSpan now) => _stretches.Any(stretch => stretch.Result is null && stretch.End <= now);

    private void DropUnfinished()
    {
        _runner.RevokeNotStarted();
        var first = _stretches.FindIndex(stretch => stretch.Result is null);
        if (first >= 0)
        {
            _nextStep = _stretches[first].Step;
            _stretches.RemoveRange(first, _stretches.Count - first);
        }
    }

    // The date at a step count is the one at the start of the next step.
    private int SecondOfDay(long step) => _calendar.DateAt(step - 1).SecondOfDay;

    private static int CapFor(Ratio stepSeconds)
    {
        var steps = (Int128)CapInFrames * stepSeconds.Denominator;
        var frames = (Int128)NominalFramesPerSecond * stepSeconds.Numerator;
        return (int)Math.Max(1, (long)((steps + frames - 1) / frames));
    }

    private static TimeSpan Ticks(Ratio seconds) => TimeSpan.FromTicks(seconds.FloorOf(TimeSpan.TicksPerSecond));

    private sealed class Stretch(long step, TimeSpan start, TimeSpan duration)
    {
        public long Step { get; } = step;

        public TimeSpan Start { get; } = start;

        public TimeSpan End { get; } = start + duration;

        public StepResult? Result { get; set; }
    }
}
