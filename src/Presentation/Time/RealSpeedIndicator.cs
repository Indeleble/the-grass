using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

public enum RealSpeedText
{
    Hidden,
    Measuring,
    Value,
}

/// <summary>What the indicator says; <paramref name="Value"/> only counts with <see cref="RealSpeedText.Value"/>.</summary>
public readonly record struct RealSpeedReading(RealSpeedText Text, double Value = 0);

/// <summary>When the real speed is worth showing (partida/tiempo, rule 11).</summary>
public sealed class RealSpeedIndicator
{
    // A requirement of the interface, not a balance value: the text changes twice a second at most.
    private static readonly TimeSpan TextInterval = TimeSpan.FromMilliseconds(500);

    private readonly decimal _showBelow;
    private readonly decimal _hideAbove;

    private bool _isVisible;
    private TimeSpan? _lastChange;

    public RealSpeedIndicator(TimeSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _showBelow = Exact(settings.RealSpeedShowFraction);
        _hideAbove = Exact(settings.RealSpeedHideFraction);
    }

    public RealSpeedReading Reading { get; private set; }

    /// <summary>A new measure of a full window.</summary>
    public void Evaluate(TimeSpan now, double realSpeed, Ratio effective)
    {
        if (now - _lastChange < TextInterval)
        {
            return;
        }

        var visible = IsWorthShowing((decimal)realSpeed, Exact(effective));
        var reading = visible ? new RealSpeedReading(RealSpeedText.Value, realSpeed) : default;
        _isVisible = visible;
        if (reading != Reading)
        {
            Reading = reading;
            _lastChange = now;
        }
    }

    /// <summary>The game stops: nothing is shown, but it is remembered whether it was.</summary>
    public void Pause()
    {
        Reading = default;
        _lastChange = null;
    }

    /// <summary>The window starts anew while running.</summary>
    public void Restart()
    {
        Reading = _isVisible ? new(RealSpeedText.Measuring) : default;
        _lastChange = null;
    }

    // Two thresholds so that it does not blink.
    private bool IsWorthShowing(decimal realSpeed, decimal effective) =>
        _isVisible ? realSpeed <= _hideAbove * effective : realSpeed < _showBelow * effective;

    private static decimal Exact(Ratio ratio) => (decimal)ratio.Numerator / ratio.Denominator;
}
