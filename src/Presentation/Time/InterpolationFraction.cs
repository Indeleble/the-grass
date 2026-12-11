using System;

namespace TheGrass.Presentation.Time;

/// <summary>The step whose stretch is running and how much of it is done, between its publication and the last.</summary>
public readonly record struct StretchProgress(long Step, double Fraction);

public static class InterpolationFraction
{
    /// <returns>(t − s_k) / d_k, held between 0 and 1 (ADR-0002 D9).</returns>
    public static double At(TimeSpan now, TimeSpan start, TimeSpan duration) =>
        Math.Clamp((double)(now - start).Ticks / duration.Ticks, 0, 1);
}
