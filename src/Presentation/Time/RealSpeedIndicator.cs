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

public sealed class RealSpeedIndicator
{
    public RealSpeedIndicator(TimeSettings settings) => ArgumentNullException.ThrowIfNull(settings);

    public RealSpeedReading Reading => throw new NotImplementedException();

    public void Evaluate(TimeSpan now, double realSpeed, Ratio effective) => throw new NotImplementedException();
}
