using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Yearly risk of death and the chance of dying in a day (ciclo-de-vida, F2 and F3).</summary>
public sealed class DeathRisk
{
    public DeathRisk(LifecycleDefinition definition, IHealthInputs inputs) =>
        throw new NotImplementedException();

    public Ratio YearlyRisk(SettlerId settler, Ratio ageYears) => throw new NotImplementedException();

    public Ratio DailyChance(SettlerId settler, Ratio ageYears, Ratio naturalDaysOfTheDay) =>
        throw new NotImplementedException();
}
