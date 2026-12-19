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
    private readonly List<ClockStretch> _stretches = [];
    private readonly List<StepResult> _published = [];

    // Stretches that ended, kept to be reused, and the durations of the steps due: nothing is reserved per frame.
    private readonly Stack<ClockStretch> _spare = new();
    private readonly List<TimeSpan> _due = [];

    private long _nextStep = 1;
    private long _lastPublishedStep;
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

    /// <summary>The date at the last step published, with the state and the speed asked for.</summary>
    public ClockReadout Readout => ClockReadout.Of(_calendar.DateAt(_lastPublishedStep), _planner);

    private bool IsRunning => _planner.Effective.Run == TimeRunState.Running;

    /// <summary>One frame: runs the steps due, publishes those ended and only then takes the inputs.</summary>
    /// <returns>The results published in this frame, in step order; valid until the next frame.</returns>
    public IReadOnlyList<StepResult> Frame(params TimeInput[] inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var now = _time.Now;
        _published.Clear();
        TakeResults();

        // The speed limit may have changed since the last frame: that rescales any stretch (ADR-0002 D9).
        if (IsRunning && StretchInProgress(now) is { HeldAt: null } running && running.Speed != _planner.EffectiveSpeed)
        {
            Settle(running, now);
        }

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

        if (_published.Count > 0)
        {
            _lastPublishedStep = _published[^1].Step;
        }

        _previousFrame = now;
        return _published;
    }

    /// <summary>
    /// The world time of the clock of steps minus what is pending (rule 11), in seconds since the first step:
    /// the step whose stretch holds <paramref name="now"/> counts in part; with late steps, the first of them.
    /// </summary>
    public double AdvancedWorldSeconds(TimeSpan now)
    {
        var (step, fraction) = ProgressAt(now);
        return (step - 1 + fraction) * _planner.WorldStepSeconds;
    }

    /// <returns>The step the view is walking towards and the fraction of its stretch that is done.</returns>
    public StretchProgress ProgressAt(TimeSpan now)
    {
        foreach (var stretch in _stretches)
        {
            if (stretch.HeldAt is null && stretch.End <= now)
            {
                if (stretch.Result is null)
                {
                    return new(stretch.Step, 0);
                }

                continue;
            }

            return new(stretch.Step, InterpolationFraction.At(stretch.HeldAt ?? now, stretch.Start, stretch.Duration));
        }

        return new(_nextStep, 0);
    }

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
            var stretch = NewStretch(_nextStep, _nextStart, duration, _planner.EffectiveSpeed);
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

    private ClockStretch NewStretch(long step, TimeSpan start, TimeSpan duration, Ratio speed)
    {
        if (!_spare.TryPop(out var stretch))
        {
            return new ClockStretch(step, start, duration, speed);
        }

        stretch.Reuse(step, start, duration, speed);
        return stretch;
    }

    // The loops are written by hand: a lambda or a method group would reserve memory in every frame.
    private bool IsHeldByAlert()
    {
        foreach (var stretch in _stretches)
        {
            if (Pauses(stretch))
            {
                return true;
            }
        }

        return false;
    }

    private bool Pauses(ClockStretch stretch) =>
        stretch.Result is { HasNewCriticalAlert: true } && _autoPause?.WouldPause(stretch.Step) == true;

    private int CountUnfinished()
    {
        var count = 0;
        foreach (var stretch in _stretches)
        {
            if (stretch.Result is null)
            {
                count++;
            }
        }

        return count;
    }

    private int IndexOfFirstUnfinished()
    {
        for (var index = 0; index < _stretches.Count; index++)
        {
            if (_stretches[index].Result is null)
            {
                return index;
            }
        }

        return -1;
    }

    private ClockStretch? StretchOf(long step)
    {
        foreach (var stretch in _stretches)
        {
            if (stretch.Step == step)
            {
                return stretch;
            }
        }

        return null;
    }

    // Real time is lost, never steps: the clock jumps and the next step is the same it would have been.
    private int LoseTheBacklogBeyondTheCap(TimeSpan now)
    {
        if (_nextStart > now)
        {
            return 0;
        }

        var cap = _stepCap ?? CapFor(_planner.BeginStep(SecondOfDay(_nextStep)));
        var allowed = Math.Max(0, cap - CountUnfinished());

        _due.Clear();
        var start = _nextStart;
        for (var step = _nextStep; start <= now; step++)
        {
            var duration = Ticks(_planner.BeginStep(SecondOfDay(step)));
            _due.Add(duration);
            start += duration;
        }

        // Of the steps due only the last ones fit the cap; the time of the earlier ones is lost.
        var lost = TimeSpan.Zero;
        for (var index = 0; index < _due.Count - Math.Max(allowed, 1); index++)
        {
            lost += _due[index];
        }

        _nextStart += lost;
        return allowed;
    }

    private void Publish(TimeSpan now)
    {
        while (_stretches.Count > 0
            && _stretches[0] is { Result: { } result, HeldAt: null } stretch
            && now >= stretch.End)
        {
            var pauses = Pauses(stretch);
            _stretches.RemoveAt(0);
            _published.Add(result);
            _planner.CompleteStep(pauses, anotherInProgress: _stretches.Count > 0);
            if (result.HasNewCriticalAlert)
            {
                PublishAlerts(stretch, now);
            }

            _spare.Push(stretch);
        }
    }

    private void PublishAlerts(ClockStretch stretch, TimeSpan now)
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
            var stretch = StretchOf(result.Step);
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
        var inProgress = StretchInProgress(now);
        _planner.Request(input);

        if (inProgress is { IsLong: true })
        {
            Settle(inProgress, now);
        }
        else if (IsRunning && !wasRunning)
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

    // The stretch that started and has not ended, or the one a pause froze.
    private ClockStretch? StretchInProgress(TimeSpan now) =>
        _stretches.Count > 0 && _stretches[^1] is var last && (last.HeldAt is not null || now < last.End)
            ? last
            : null;

    // A long stretch does not wait for its end: what was asked acts on it now (ADR-0002 D9).
    private void Settle(ClockStretch stretch, TimeSpan now)
    {
        _planner.ApplyWithinStep();
        if (!IsRunning)
        {
            stretch.HeldAt ??= now;
            return;
        }

        var duration = Ticks(_planner.DurationAt(SecondOfDay(stretch.Step)));
        stretch.Rescale(now, duration, _planner.EffectiveSpeed);
        _nextStart = stretch.End;
    }

    private bool IsLagging(TimeSpan now)
    {
        foreach (var stretch in _stretches)
        {
            if (stretch.Result is null && stretch.End <= now)
            {
                return true;
            }
        }

        return false;
    }

    private void DropUnfinished()
    {
        _runner.RevokeNotStarted();
        var first = IndexOfFirstUnfinished();
        if (first >= 0)
        {
            _nextStep = _stretches[first].Step;
            for (var index = first; index < _stretches.Count; index++)
            {
                _spare.Push(_stretches[index]);
            }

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
}
