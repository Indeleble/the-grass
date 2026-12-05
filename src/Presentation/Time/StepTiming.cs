using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>Turns world time into real time for each speed (partida/tiempo, F1, F3 and F4).</summary>
public sealed class StepTiming
{
    public StepTiming(Ratio dayRealSeconds, DaySlots slots, int worldStepSeconds)
    {
    }

    /// <summary>Real seconds that the world hour around <paramref name="secondOfDay"/> lasts (F1).</summary>
    public Ratio RealSecondsPerHour(int secondOfDay, Ratio speed) => throw new NotImplementedException();

    /// <summary>Real seconds that the step starting at <paramref name="secondOfDay"/> lasts.</summary>
    public Ratio RealSecondsPerStep(int secondOfDay, Ratio speed) => throw new NotImplementedException();

    /// <summary>Simulation steps per real second around <paramref name="secondOfDay"/> (F4).</summary>
    public Ratio StepsPerRealSecond(int secondOfDay, Ratio speed) => throw new NotImplementedException();

    /// <summary>Real seconds that a number of whole days lasts (F3).</summary>
    public Ratio RealSecondsForDays(long days, Ratio speed) => throw new NotImplementedException();
}
