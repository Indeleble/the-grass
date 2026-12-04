using System;

namespace TheGrass.Simulation.Time;

/// <summary>Derives the world date from the step counter (ADR-0002 D1).</summary>
public sealed class Calendar
{
    public Calendar(int worldStepSeconds, int daysPerSeason, int startSecondOfDay)
    {
        throw new NotImplementedException();
    }

    public WorldDate DateAt(long stepCount) => throw new NotImplementedException();
}
