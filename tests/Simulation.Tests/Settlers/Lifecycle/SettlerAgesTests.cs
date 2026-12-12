using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class SettlerAgesTests
{
    // 60 days of game of 1,440 steps each are one natural year with 15 days per season.
    private const long StepsPerNaturalYear = 86_400;

    // A founder of 30 years: -30 * 365.25 natural days.
    private static readonly Ratio FounderBirth = new(-21_915, 2);

    private static readonly Calendar Calendar = new(worldStepSeconds: 60, daysPerSeason: 15, startSecondOfDay: 0);

    private readonly SettlerTable _settlers = new();
    private long _completedSteps;

    [Theory]
    [InlineData(0, 30, 1)]
    [InlineData(StepsPerNaturalYear / 2, 61, 2)]
    [InlineData(StepsPerNaturalYear, 31, 1)]
    public void AgeYearsOf_TheStepsFinished_GivesTheAgeAtThatCounter(long completedSteps, long years, long per)
    {
        var founder = Add(FounderBirth);
        _completedSteps = completedSteps;

        Assert.Equal(new Ratio(years, per), Ages().AgeYearsOf(founder));
    }

    [Fact]
    public void AgeYearsOf_AfterTheStepsMove_FollowsThem()
    {
        var founder = Add(FounderBirth);
        var ages = Ages();
        _completedSteps = 1;

        var expected = SettlerAge.YearsAt(NaturalDays.At(Calendar, 1), FounderBirth);

        Assert.Equal(expected, ages.AgeYearsOf(founder));
    }

    [Fact]
    public void AgeYearsOf_EachSettler_ReadsTheirOwnBirth()
    {
        Add(FounderBirth);
        var newborn = Add(new Ratio(0, 1));

        Assert.Equal(new Ratio(0, 1), Ages().AgeYearsOf(newborn));
    }

    [Fact]
    public void AgeYearsOf_ASettlerThatDoesNotExist_Throws()
    {
        Assert.Throws<ArgumentException>(() => Ages().AgeYearsOf(new SettlerId(1)));
    }

    private SettlerAges Ages() => new(_settlers, Calendar, () => _completedSteps);

    private SettlerId Add(Ratio birthCounter) => _settlers.Add(new NewSettler(
        Sex.Female, Orientation.Heterosexual, new NameRef(NameList.Female, 0), birthCounter));
}
