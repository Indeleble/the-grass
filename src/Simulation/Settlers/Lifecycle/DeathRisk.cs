using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Yearly risk of death and the chance of dying in a day (ciclo-de-vida, F2 and F3).</summary>
public sealed class DeathRisk
{
    // Universal constants: the mean natural year is 1,461 / 4 days (as in SettlerAge) and health moves in per cent.
    private static readonly Ratio NaturalDaysPerYear = new(1_461, 4);
    private static readonly Ratio PerCent = new(100, 1);
    private static readonly Ratio One = new(1, 1);
    private static readonly Ratio Zero = new(0, 1);

    private readonly LifecycleDefinition _definition;
    private readonly IHealthInputs _inputs;

    public DeathRisk(LifecycleDefinition definition, IHealthInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(inputs);
        _definition = definition;
        _inputs = inputs;
    }

    /// <summary>
    /// F2: table risk times the health factor and the conditions factor, plus the extra risk; nothing at all
    /// below the mortality-free age.
    /// </summary>
    public Ratio YearlyRisk(SettlerId settler, Ratio ageYears)
    {
        if (ageYears < _definition.MortalityFreeUntilAgeYears)
        {
            return Zero;
        }

        var scaled = RatioMath.Multiply(
            AgeTable.ValueAt(_definition.MortalityByAge, ageYears),
            RatioMath.Multiply(HealthFactor(settler), ConditionsFactor(settler)));
        return RatioMath.Add(scaled, _inputs.ExtraYearlyRisk(settler));
    }

    /// <summary>F3: the chance of dying in a day of <paramref name="naturalDaysOfTheDay"/> natural days, at most 1.</summary>
    public Ratio DailyChance(SettlerId settler, Ratio ageYears, Ratio naturalDaysOfTheDay)
    {
        var chance = RatioMath.Divide(
            RatioMath.Multiply(YearlyRisk(settler, ageYears), naturalDaysOfTheDay), NaturalDaysPerYear);
        return chance > One ? One : chance;
    }

    private Ratio HealthFactor(SettlerId settler)
    {
        var health = _definition.Health;
        var shortfall = RatioMath.Subtract(health.ReferencePoints, _inputs.EffectiveHealth(settler));
        var extra = RatioMath.Divide(RatioMath.Multiply(health.Slope, shortfall), PerCent);
        return RatioMath.Clamp(RatioMath.Add(One, extra), health.FactorMin, health.FactorMax);
    }

    private Ratio ConditionsFactor(SettlerId settler) =>
        _inputs.IsInDeprivation(settler) ? _definition.DeprivationRiskFactor : One;
}
