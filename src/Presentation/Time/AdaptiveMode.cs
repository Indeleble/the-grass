using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

public sealed class AdaptiveMode
{
    public AdaptiveMode(StepPlanner planner, Ratio worldSecondsPerRealSecond, Ratio dayRealSeconds) =>
        ArgumentNullException.ThrowIfNull(planner);

    public bool IsEnabled { get; set; }

    public bool IsBraking => throw new NotImplementedException();

    public void Follow(bool isWalking) => throw new NotImplementedException();
}
