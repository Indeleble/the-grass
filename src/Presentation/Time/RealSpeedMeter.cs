using System;

namespace TheGrass.Presentation.Time;

public sealed class RealSpeedMeter
{
    public RealSpeedMeter(TimeSettings settings, StepPlanner planner, StepClock clock)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(clock);
    }

    public double? RealSpeed => throw new NotImplementedException();

    public RealSpeedReading Reading => throw new NotImplementedException();

    public void Sample(TimeSpan now) => throw new NotImplementedException();
}
