using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>
/// The real speed (partida/tiempo, rule 11): the effective one times the world time advanced over the world
/// time due in the last window. Both are continuous, so that neither slots nor whole steps move it.
/// </summary>
public sealed class RealSpeedMeter
{
    private readonly StepPlanner _planner;
    private readonly StepClock _clock;
    private readonly TimeSpan _window;
    private readonly RealSpeedIndicator _indicator;
    private readonly Queue<Interval> _intervals = [];

    private TimeControlState _state;
    private Ratio _speed;
    private TimeSpan _windowStart;
    private TimeSpan _lastSample;
    private double _position;

    public RealSpeedMeter(TimeSettings settings, StepPlanner planner, StepClock clock)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(clock);

        _planner = planner;
        _clock = clock;
        _window = TimeSpan.FromTicks(settings.RealSpeedWindowSeconds.FloorOf(TimeSpan.TicksPerSecond));
        _indicator = new(settings);
        _state = planner.Effective;
        _speed = planner.EffectiveSpeed;
    }

    /// <summary>Null while there is no full window of running time.</summary>
    public double? RealSpeed { get; private set; }

    public RealSpeedReading Reading => _indicator.Reading;

    /// <summary>To be called after every frame of the clock, at the instant of that frame.</summary>
    public void Sample(TimeSpan now)
    {
        if (_planner.Effective != _state || _planner.EffectiveSpeed != _speed)
        {
            Restart(now);
            return;
        }

        if (_state.Run != TimeRunState.Running)
        {
            return;
        }

        Measure(now);
        if (now - _windowStart >= _window)
        {
            Publish(now);
        }
    }

    // Only a change of the effective state restarts the window: an annulled request changes nothing.
    private void Restart(TimeSpan now)
    {
        _state = _planner.Effective;
        _speed = _planner.EffectiveSpeed;
        _intervals.Clear();
        RealSpeed = null;
        _windowStart = _lastSample = now;

        if (_state.Run == TimeRunState.Running)
        {
            _position = _clock.AdvancedWorldSeconds(now);
            _indicator.Restart();
        }
        else
        {
            _indicator.Pause();
        }
    }

    private void Measure(TimeSpan now)
    {
        var position = _clock.AdvancedWorldSeconds(now);
        var due = _clock.DueWorldSeconds(_position, now - _lastSample);
        _intervals.Enqueue(new(now, position - _position, due));
        _position = position;
        _lastSample = now;

        while (_intervals.Peek().End <= now - _window)
        {
            _intervals.Dequeue();
        }
    }

    private void Publish(TimeSpan now)
    {
        var advanced = 0.0;
        var due = 0.0;
        foreach (var interval in _intervals)
        {
            advanced += interval.Advanced;
            due += interval.Due;
        }

        if (due <= 0)
        {
            return;
        }

        // A burst that recovers backlog never reads above the effective speed.
        var effective = (double)_speed.Numerator / _speed.Denominator;
        var measured = effective * Math.Min(advanced / due, 1);
        RealSpeed = measured;
        _indicator.Evaluate(now, measured, _speed);
    }

    private readonly record struct Interval(TimeSpan End, double Advanced, double Due);
}
