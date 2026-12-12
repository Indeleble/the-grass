using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Water;

/// <summary>The days of the spring flood of each year (hydrology rule 3).</summary>
public sealed class FloodPeak
{
    public FloodPeak(
        KeyedRandom random, HydrologyRollPurposes purposes, HydrologyFloodParameters flood, int daysPerSeason) =>
        throw new NotImplementedException();

    /// <summary>Extra inflow of the peak, in times the natural spring inflow of the year.</summary>
    public Ratio InflowFactor => throw new NotImplementedException();

    public bool Includes(WorldDate date) => throw new NotImplementedException();
}
