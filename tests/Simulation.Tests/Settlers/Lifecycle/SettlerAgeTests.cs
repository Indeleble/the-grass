using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class SettlerAgeTests
{
    private const double Tolerance = 1e-9;
    private const int StepSeconds = 60;
    private const int DaysPerSeason = 15;

    // A founder of 30 years: -30 * 365.25 natural days.
    private static readonly Ratio FounderBirth = new(-21_915, 2);

    private static readonly Calendar Calendar = new(StepSeconds, DaysPerSeason, startSecondOfDay: 0);

    [Fact]
    public void YearsAt_AFullYearLater_AddsOneYear()
    {
        var age = SettlerAge.YearsAt(new Ratio(1461, 4), FounderBirth);

        Assert.Equal(new Ratio(31, 1), age);
    }

    [Fact]
    public void YearsAt_HalfAYearLater_AddsHalfAYear()
    {
        var age = SettlerAge.YearsAt(new Ratio(182_625, 1000), FounderBirth);

        Assert.Equal(new Ratio(61, 2), age);
    }

    [Fact]
    public void YearsAt_OneStepOf60Seconds_AddsTheExpectedFractionAndIsContinuous()
    {
        var before = SettlerAge.YearsAt(NaturalDays.At(Calendar, 0), FounderBirth);
        var after = SettlerAge.YearsAt(NaturalDays.At(Calendar, 1), FounderBirth);
        var afterTwo = SettlerAge.YearsAt(NaturalDays.At(Calendar, 2), FounderBirth);

        // The story rounds it to 1.157e-5, which is 4e-9 away from the exact 60 / 86,400 * 6.0875 / 365.25.
        Assert.Equal(1.1574e-5, AsDouble(after) - AsDouble(before), Tolerance);
        Assert.Equal(AsDouble(after) - AsDouble(before), AsDouble(afterTwo) - AsDouble(after), Tolerance);
    }

    [Fact]
    public void YearsAt_TheCountersOfTwoPhasesOfTheSameStep_DifferByExactlyOneStep()
    {
        var atStart = SettlerAge.YearsAt(NaturalDays.At(Calendar, 1_440), FounderBirth);
        var atEnd = SettlerAge.YearsAt(NaturalDays.At(Calendar, 1_441), FounderBirth);

        // paso_mundo_s / 86,400 * calendar factor / 365.25, with the factor 6.0875 of 15 days per season.
        var stepYears = StepSeconds / 86_400.0 * AsDouble(Calendar.Factor) / 365.25;
        Assert.Equal(stepYears, AsDouble(atEnd) - AsDouble(atStart), Tolerance);
    }

    [Fact]
    public void YearsAt_ABirthAfterTheCounter_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SettlerAge.YearsAt(new Ratio(10, 1), new Ratio(11, 1)));
    }

    [Fact]
    public void YearsAt_BornAtTheCounter_IsZero()
    {
        Assert.Equal(new Ratio(0, 1), SettlerAge.YearsAt(new Ratio(7, 1), new Ratio(7, 1)));
    }

    [Theory]
    [InlineData("13.999", LifeStageId.Childhood, "0")]
    [InlineData("14", LifeStageId.Adolescence, "0.7")]
    [InlineData("16.999", LifeStageId.Adolescence, "0.7")]
    [InlineData("17", LifeStageId.Adulthood, "1")]
    [InlineData("45.999", LifeStageId.Adulthood, "1")]
    [InlineData("46", LifeStageId.Maturity, "1")]
    [InlineData("55.999", LifeStageId.Maturity, "1")]
    [InlineData("56", LifeStageId.OldAge, "1")]
    public void StageAt_TheEdgesOfEveryStage_BelongToTheRightStageAndCapacity(
        string age, LifeStageId stage, string capacity)
    {
        var resolver = ResolverWith("14", "17", "46", "56");

        Assert.Equal(stage, resolver.StageAt(Ratio.ParseDecimal(age)));
        Assert.Equal(Ratio.ParseDecimal(capacity), resolver.WorkCapacityAt(Ratio.ParseDecimal(age)));
    }

    [Theory]
    [InlineData("39.999", LifeStageId.Adulthood)]
    [InlineData("40", LifeStageId.Maturity)]
    [InlineData("49.999", LifeStageId.Maturity)]
    [InlineData("50", LifeStageId.OldAge)]
    public void StageAt_ChangedDeclineLimits_MoveTheStartOfMaturityAndOldAge(string age, LifeStageId stage)
    {
        var resolver = ResolverWith("14", "17", "40", "50");

        Assert.Equal(stage, resolver.StageAt(Ratio.ParseDecimal(age)));
    }

    [Theory]
    [InlineData("11.999", LifeStageId.Childhood)]
    [InlineData("12", LifeStageId.Adolescence)]
    public void StageAt_ChildhoodEndOf12_IsTheOnlyOwnerOfThatNumber(string age, LifeStageId stage)
    {
        var resolver = ResolverWith("12", "17", "46", "56");

        Assert.Equal(stage, resolver.StageAt(Ratio.ParseDecimal(age)));
    }

    [Theory]
    [InlineData("14")]
    [InlineData("15.5")]
    [InlineData("16")]
    public void WorkCapacityAt_AnAdolescent_Is0Point7(string age)
    {
        var resolver = ResolverWith("14", "17", "46", "56");

        Assert.Equal(Ratio.ParseDecimal("0.7"), resolver.WorkCapacityAt(Ratio.ParseDecimal(age)));
    }

    private static double AsDouble(Ratio value) => (double)value.Numerator / value.Denominator;

    private static LifeStageResolver ResolverWith(
        string childhoodEnd, string adolescenceEnd, string declineStart, string strongDecline) =>
        new(
            Definition(childhoodEnd, adolescenceEnd),
            new FakeDeclineAges(Ratio.ParseDecimal(declineStart), Ratio.ParseDecimal(strongDecline)));

    private static LifecycleDefinition Definition(string childhoodEnd, string adolescenceEnd) =>
        new(
            Stages:
            [
                new LifeStage(LifeStageId.Childhood, Ratio.ParseDecimal("0")),
                new LifeStage(LifeStageId.Adolescence, Ratio.ParseDecimal("0.7")),
                new LifeStage(LifeStageId.Adulthood, Ratio.ParseDecimal("1")),
                new LifeStage(LifeStageId.Maturity, Ratio.ParseDecimal("1")),
                new LifeStage(LifeStageId.OldAge, Ratio.ParseDecimal("1")),
            ],
            ChildhoodEndAgeYears: Ratio.ParseDecimal(childhoodEnd),
            AdolescenceEndAgeYears: Ratio.ParseDecimal(adolescenceEnd),
            MortalityByAge: [],
            Health: new HealthRisk(default, default, default, default),
            DeprivationRiskFactor: default,
            Pairs: new PairRules(default, default, default, default),
            Conception: new ConceptionRules(default, default, default),
            FemaleFertilityByAge: [],
            MaleFertilityByAge: [],
            FemaleProbability: default,
            Orientation: new OrientationWeights(default, default, default),
            Funerary: new FuneraryRules(default, []), MortalityFreeUntilAgeYears: default);

    private sealed class FakeDeclineAges(Ratio start, Ratio strong) : IDeclineAges
    {
        public Ratio DeclineStartAgeYears { get; } = start;

        public Ratio StrongDeclineAgeYears { get; } = strong;
    }
}
