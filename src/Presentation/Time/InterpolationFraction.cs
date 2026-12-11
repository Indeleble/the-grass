using System;

namespace TheGrass.Presentation.Time;

/// <summary>The step whose stretch is running and how much of it is done, between its publication and the last.</summary>
public readonly record struct StretchProgress(long Step, double Fraction);

public static class InterpolationFraction
{
    public static double At(TimeSpan now, TimeSpan start, TimeSpan duration) => throw new NotImplementedException();
}
