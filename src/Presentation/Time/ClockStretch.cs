using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;

namespace TheGrass.Presentation.Time;

/// <summary>The stretch of the injected clock that a step takes, from its start to its publication.</summary>
internal sealed class ClockStretch(long step, TimeSpan start, TimeSpan duration, Ratio speed)
{
    // Latency is only bounded from this speed up (partida/tiempo, rule 11: long stretches).
    private static readonly Ratio ReferenceSpeed = new(1, 1);

    public long Step { get; private set; } = step;

    public TimeSpan Start { get; private set; } = start;

    public TimeSpan Duration { get; private set; } = duration;

    public TimeSpan End => Start + Duration;

    public Ratio Speed { get; private set; } = speed;

    /// <summary>Instant at which a pause froze the stretch.</summary>
    public TimeSpan? HeldAt { get; set; }

    public bool IsLong => HeldAt is not null || Speed < ReferenceSpeed;

    public StepResult? Result { get; set; }

    /// <summary>Makes a stretch of the pool a new one: the clock reuses them so that a step reserves no memory.</summary>
    public void Reuse(long step, TimeSpan start, TimeSpan duration, Ratio speed)
    {
        Step = step;
        Start = start;
        Duration = duration;
        Speed = speed;
        HeldAt = null;
        Result = null;
    }

    /// <summary>Keeps the fraction done and gives what is left the new duration.</summary>
    public void Rescale(TimeSpan now, TimeSpan duration, Ratio speed)
    {
        var done = InterpolationFraction.At(HeldAt ?? now, Start, Duration);
        Start = now - (duration * done);
        Duration = duration;
        Speed = speed;
        HeldAt = null;
    }
}
