using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class DeathRiskTests
{
    private const double Tolerance = 1e-9;
    private static readonly SettlerId Someone = new(1);

    [Theory]
    [InlineData("30", 0.003)]
    [InlineData("40", 0.006333333333)]
    [InlineData("3", 0.007)]
    [InlineData("0", 0.030)]
    [InlineData("100", 1.0)]
    [InlineData("120", 1.0)]
    public void YearlyRisk_AverageHealthNoDeprivation_FollowsTheTable(string age, double expected)
    {
        var risk = Build(health: "50");

        Assert.Equal(expected, ToDouble(risk.YearlyRisk(Someone, Ratio.ParseDecimal(age))), 9);
    }

    [Fact]
    public void YearlyRisk_At65WithHealth31Point5_RaisesTheRiskByTheHealthFactor()
    {
        var risk = Build(health: "31.5");

        Assert.Equal(0.08295, ToDouble(risk.YearlyRisk(Someone, new Ratio(65, 1))), Tolerance);
    }

    [Fact]
    public void YearlyRisk_InDeprivation_MultipliesByTheDeprivationFactor()
    {
        var risk = Build(health: "31.5", deprivation: true);

        Assert.Equal(0.24885, ToDouble(risk.YearlyRisk(Someone, new Ratio(65, 1))), Tolerance);
    }

    [Theory]
    [InlineData("50", 0.003)]
    [InlineData("100", 0.0015)]
    [InlineData("1", 0.00447)]
    [InlineData("-500", 0.006)]
    public void YearlyRisk_HealthFactor_IsClampedToItsLimits(string health, double expected)
    {
        var risk = Build(health: health);

        Assert.Equal(expected, ToDouble(risk.YearlyRisk(Someone, new Ratio(30, 1))), Tolerance);
    }

    [Fact]
    public void YearlyRisk_ExtraRisk_IsAddedNotMultiplied()
    {
        var risk = Build(health: "50", extra: "0.5");

        Assert.Equal(0.503, ToDouble(risk.YearlyRisk(Someone, new Ratio(30, 1))), Tolerance);
    }

    [Fact]
    public void DailyChance_FullDay_IsTheYearlyRiskOver365Point25DaysTimesTheDay()
    {
        var chance = Build(health: "50").DailyChance(Someone, new Ratio(30, 1), new Ratio(487, 80));

        Assert.Equal(0.00005, ToDouble(chance), Tolerance);
    }

    [Fact]
    public void DailyChance_PartialFirstDay_ScalesWithItsNaturalDays()
    {
        var chance = Build(health: "50").DailyChance(Someone, new Ratio(30, 1), new Ratio(1_461, 320));

        Assert.Equal(0.0000375, ToDouble(chance), Tolerance);
    }

    [Fact]
    public void DailyChance_RiskOf100_IsCappedAtOne()
    {
        var chance = Build(health: "50", extra: "100").DailyChance(Someone, new Ratio(30, 1), new Ratio(487, 80));

        Assert.Equal(new Ratio(1, 1), chance);
    }

    // CA-95: below the threshold neither health, deprivation nor the extra risk count.
    [Theory]
    [InlineData("0", "0")]
    [InlineData("14", "0")]
    [InlineData("29.99", "0")]
    [InlineData("29.99", "100")]
    public void YearlyRisk_BelowTheMortalityFreeAge_IsExactlyZero(string age, string extra)
    {
        var risk = Build(health: "1", extra, deprivation: true, freeUntil: "30");

        Assert.Equal(new Ratio(0, 1), risk.YearlyRisk(Someone, Ratio.ParseDecimal(age)));
    }

    // CA-95: a hard cut, with no ramp.
    [Fact]
    public void YearlyRisk_AtTheMortalityFreeAge_IsTheWholeFormula()
    {
        var risk = Build(health: "1", deprivation: true, freeUntil: "30");

        Assert.Equal(0.01341, ToDouble(risk.YearlyRisk(Someone, new Ratio(30, 1))), Tolerance);
    }

    // CA-97: 0 turns the threshold off; one between two points keeps the interpolation of the table.
    [Theory]
    [InlineData("0", "0", 0.030)]
    [InlineData("0", "3", 0.007)]
    [InlineData("20", "19.999", 0)]
    [InlineData("20", "20", 0.002375)]
    public void YearlyRisk_WithAnotherMortalityFreeAge_CutsThereAndNowhereElse(
        string freeUntil, string age, double expected)
    {
        var risk = Build(health: "50", freeUntil: freeUntil);

        Assert.Equal(expected, ToDouble(risk.YearlyRisk(Someone, Ratio.ParseDecimal(age))), Tolerance);
    }

    internal static LifecycleDefinition DefinitionWith(Ratio femaleProbability) =>
        Definition() with
        {
            FemaleProbability = femaleProbability,
            Orientation = new OrientationWeights(new Ratio(1, 1), new Ratio(0, 1), new Ratio(0, 1)),
        };

    // Healthy settlers under a table with the same yearly risk at every age.
    internal static DeathRisk RiskFor(string yearlyRisk) =>
        new(
            Definition() with
            {
                MortalityByAge =
                    [new AgePoint(new Ratio(0, 1), Ratio.ParseDecimal(yearlyRisk)), new AgePoint(new Ratio(100, 1), Ratio.ParseDecimal(yearlyRisk))],
            },
            new FakeInputs(new Ratio(50, 1), new Ratio(0, 1), false));

    private static double ToDouble(Ratio value) => (double)value.Numerator / value.Denominator;

    private static DeathRisk Build(string health, string extra = "0", bool deprivation = false, string freeUntil = "0") =>
        new(
            Definition() with { MortalityFreeUntilAgeYears = Ratio.ParseDecimal(freeUntil) },
            new FakeInputs(Signed(health), Ratio.ParseDecimal(extra), deprivation));

    // Ratio.ParseDecimal reads unsigned digits only.
    private static Ratio Signed(string text)
    {
        var magnitude = Ratio.ParseDecimal(text.TrimStart('-'));
        return text.StartsWith('-') ? new Ratio(-magnitude.Numerator, magnitude.Denominator) : magnitude;
    }

    private static LifecycleDefinition Definition()
    {
        AgePoint P(long age, string rate) => new(new Ratio(age, 1), Ratio.ParseDecimal(rate));
        var mortality = new List<AgePoint>
        {
            P(0, "0.030"), P(1, "0.010"), P(5, "0.004"), P(14, "0.002"), P(30, "0.003"), P(45, "0.008"),
            P(55, "0.025"), P(65, "0.070"), P(75, "0.180"), P(85, "0.400"), P(100, "1.000"),
        };
        return new LifecycleDefinition(
            new List<LifeStage>(), new Ratio(14, 1), new Ratio(17, 1), mortality,
            new HealthRisk(new Ratio(50, 1), new Ratio(1, 1), new Ratio(1, 2), new Ratio(2, 1)),
            new Ratio(3, 1), null!, null!, new List<AgePoint>(), new List<AgePoint>(), new Ratio(1, 2),
            null!, null!, MortalityFreeUntilAgeYears: default);
    }

    private sealed class FakeInputs(Ratio health, Ratio extra, bool deprivation) : IHealthInputs
    {
        public Ratio EffectiveHealth(SettlerId settler) => health;

        public Ratio ExtraYearlyRisk(SettlerId settler) => extra;

        public bool IsInDeprivation(SettlerId settler) => deprivation;
    }
}
