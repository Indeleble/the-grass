using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Water;

/// <summary>The time a step of the river stands for.</summary>
/// <param name="CalendarFactor">Natural days that one day of the game is worth; it scales the base flow only.</param>
/// <param name="WorldStepSeconds">Length of the step.</param>
public readonly record struct RiverClock(Ratio CalendarFactor, int WorldStepSeconds);

/// <summary>The water the river brings into the valley, step by step (hydrology F1 and rule 3).</summary>
public sealed class RiverInflow
{
    public RiverInflow(
        HydrologyInflowParameters inflow, FloodPeak peak, RiverClock clock, IYearTypeSource years) =>
        throw new NotImplementedException();

    /// <summary>Fraction of a unit still owed. Part of the state of the water.</summary>
    public long Remainder => throw new NotImplementedException();

    /// <summary>Continues from a <see cref="Remainder"/> read before, with the same data.</summary>
    public void Restore(long remainder) => throw new NotImplementedException();

    /// <summary>The water of the step that starts at <paramref name="date"/>.</summary>
    public WaterVolume TakeStep(WorldDate date) => throw new NotImplementedException();
}
