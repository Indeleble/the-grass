using System;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>How often a shown value may change, and the range that rate has to be in; all from data.</summary>
public readonly record struct RefreshSettings(int Hz, int MinHz, int MaxHz);

/// <summary>
/// Holds what is shown between two refreshes (ADR-0010 D6): when the interval is over it reads the publication in
/// force then, whole, so that every field shown is of the same step and no old value is ever queued.
/// </summary>
/// <typeparam name="TShown">
/// What is shown. It is copied out of the publication: it must keep no span or object of it.
/// </typeparam>
public sealed class RefreshThrottle<TShown>
{
    private readonly IRealTimeSource _clock;
    private readonly Func<StepPublication, TShown> _read;
    private readonly TimeSpan _interval;
    private TimeSpan _due = TimeSpan.MinValue;

    /// <summary>Throws <see cref="ArgumentOutOfRangeException"/> for a rate outside its range.</summary>
    public RefreshThrottle(IRealTimeSource clock, RefreshSettings settings, Func<StepPublication, TShown> read)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.MinHz, nameof(settings));
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.Hz, settings.MinHz, nameof(settings));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Hz, settings.MaxHz, nameof(settings));

        _clock = clock;
        _read = read;

        // Rounded up, so that it is never faster than the rate.
        _interval = TimeSpan.FromTicks((TimeSpan.TicksPerSecond + settings.Hz - 1) / settings.Hz);
    }

    /// <summary>Default before the first refresh.</summary>
    public TShown? Shown { get; private set; }

    /// <summary>Call it every frame with the publication in force.</summary>
    /// <returns>True if <see cref="Shown"/> has been read again.</returns>
    public bool Update(StepPublication current)
    {
        var now = _clock.Now;
        if (now < _due)
        {
            return false;
        }

        Shown = _read(current);
        _due = now + _interval;
        return true;
    }
}
