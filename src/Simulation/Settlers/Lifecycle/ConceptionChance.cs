using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The chance that a pair conceives in a day (ciclo-de-vida, F5).</summary>
public sealed class ConceptionChance(LifecycleDefinition definition)
{
    public Ratio Daily(
        in SettlerRecord first, in SettlerRecord second, Ratio counter, Ratio naturalDaysOfTheDay) =>
        throw new NotImplementedException(definition.ToString());
}
