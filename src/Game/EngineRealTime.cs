using System;
using TheGrass.Presentation.Time;

namespace TheGrass.Game;

/// <summary>The monotonic clock of the engine, which the steps are timed with (ADR-0002 D8).</summary>
public sealed class EngineRealTime : IRealTimeSource
{
    // A microsecond is ten ticks of TimeSpan: a universal constant.
    private const long TicksPerMicrosecond = 10;

    /// <summary>Real time since the engine started; it never goes back.</summary>
    public TimeSpan Now => TimeSpan.FromTicks(checked((long)Godot.Time.GetTicksUsec() * TicksPerMicrosecond));
}
