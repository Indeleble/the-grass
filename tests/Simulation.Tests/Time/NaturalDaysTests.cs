using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Time;

public class NaturalDaysTests
{
    private const int StepSeconds = 60;
    private const int StepsPerDay = 1_440;
    private const int Midnight = 0;
    private const int SixInTheMorning = 6 * 3_600;
    private const int NineInTheMorning = 9 * 3_600;
    private const double Tolerance = 1e-6;

    // CA-06: the factor is the exact fraction 1461 / (16 x days per season).
    [Theory]
    [InlineData(15, 1_461, 240, 6.0875)]
    [InlineData(10, 1_461, 160, 9.13125)]
    [InlineData(90, 1_461, 1_440, 1.0145833)]
    public void Factor_IsAnExactRatio(int daysPerSeason, long numerator, long denominator, double expected)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason, Midnight);

        Ratio factor = calendar.Factor;

        Assert.Equal(new Ratio(numerator, denominator), factor);
        Assert.Equal(expected, ToDouble(factor), Tolerance);
    }

    // CA-09.
    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(60, 1_461, 4)]
    [InlineData(6_000, 36_525, 1)]
    public void DaysFromMidnight_GiveTheExactNaturalDays(long days, long numerator, long denominator)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, Midnight);

        Ratio naturalDays = NaturalDays.At(calendar, StepsFor(days));

        Assert.Equal(new Ratio(numerator, denominator), naturalDays);
    }

    // CA-09: every year adds exactly 1461/4 natural days, so year by year and at once never differ.
    [Fact]
    public void EveryYear_AddsExactly1461Quarters_AndTheyMatchTheValueAtOnce()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, Midnight);
        const int years = 100;
        const long quarterDaysPerYear = 1_461;
        long stepsPerYear = StepsFor(60);

        for (int year = 0; year < years; year++)
        {
            long added = QuarterDays(NaturalDays.At(calendar, (year + 1) * stepsPerYear))
                - QuarterDays(NaturalDays.At(calendar, year * stepsPerYear));

            Assert.Equal(quarterDaysPerYear, added);
        }

        Assert.Equal(new Ratio(36_525, 1), NaturalDays.At(calendar, years * stepsPerYear));
    }

    // Rule 3 and F2: the counter advances with every step, not only at the close of a day.
    [Fact]
    public void OneStep_AddsItsShareOfTheFactor()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);

        Assert.Equal(new Ratio(487, 115_200), NaturalDays.At(calendar, 1));
    }

    // CA-46 (values).
    [Theory]
    [InlineData(SixInTheMorning, 1_080, 1_461, 320, 4.565625)]
    [InlineData(NineInTheMorning, 900, 487, 128, 3.8046875)]
    public void ClosingDay1_CountsOnlyThePartialDay(
        int startSecondOfDay, long steps, long numerator, long denominator, double expected)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, startSecondOfDay);

        Ratio naturalDays = NaturalDays.At(calendar, steps);

        Assert.Equal((2, 0), (calendar.DateAt(steps).Day, calendar.DateAt(steps).SecondOfDay));
        Assert.Equal(new Ratio(numerator, denominator), naturalDays);
        Assert.Equal(expected, ToDouble(naturalDays), Tolerance);
    }

    // F2: natural days depend on the world time elapsed, whatever the length of a step.
    [Theory]
    [InlineData(30, Midnight, 5_184_000L, 1_461, 4)]
    [InlineData(1_800, Midnight, 5_184_000L, 1_461, 4)]
    [InlineData(30, SixInTheMorning, 64_800L, 1_461, 320)]
    [InlineData(1_800, SixInTheMorning, 64_800L, 1_461, 320)]
    public void SameWorldTime_GivesTheSameNaturalDays_WhateverTheWorldStep(
        int worldStepSeconds, int startSecondOfDay, long worldSeconds, long numerator, long denominator)
    {
        var calendar = new Calendar(worldStepSeconds, daysPerSeason: 15, startSecondOfDay);

        Ratio naturalDays = NaturalDays.At(calendar, worldSeconds / worldStepSeconds);

        Assert.Equal(new Ratio(numerator, denominator), naturalDays);
    }

    // CA-46 (values).
    [Theory]
    [InlineData(SixInTheMorning, 86_040, 116_393, 320, 363.728125)]
    [InlineData(NineInTheMorning, 85_860, 232_299, 640, 362.9671875)]
    public void StartingYear2_YearOneIsShortByThePartialDay(
        int startSecondOfDay, long steps, long numerator, long denominator, double expected)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, startSecondOfDay);

        Ratio naturalDays = NaturalDays.At(calendar, steps);

        Assert.Equal(1, calendar.DateAt(steps - 1).Year);
        Assert.Equal(2, calendar.DateAt(steps).Year);
        Assert.Equal(new Ratio(numerator, denominator), naturalDays);
        Assert.Equal(expected, ToDouble(naturalDays), Tolerance);
    }

    // CA-48.
    [Theory]
    [InlineData(15, 60)]
    [InlineData(90, 360)]
    public void ACalendarYearOfDays_RaisesExactlyOneNaturalYear(int daysPerSeason, long days)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason, Midnight);

        Ratio naturalDays = NaturalDays.At(calendar, StepsFor(days));

        Assert.Equal(new Ratio(1_461, 4), naturalDays);
    }

    // CA-48 and CA-39.
    [Fact]
    public void SixMillionDays_Give36525000NaturalDays()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);

        Ratio naturalDays = NaturalDays.At(calendar, StepsFor(6_000_000));

        Assert.Equal(new Ratio(36_525_000, 1), naturalDays);
    }

    // ADR-0002 D1: the intermediate product exceeds a long although the reduced result fits.
    [Fact]
    public void LargeCounter_WhoseIntermediateProductExceedsALong_IsStillExact()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, Midnight);
        const long blocks = 10_000_000_000_000L;
        const long stepsPerBlock = 115_200; // 80 days of the game, worth 487 natural days.

        Ratio naturalDays = NaturalDays.At(calendar, blocks * stepsPerBlock);

        Assert.Equal(new Ratio(blocks * 487, 1), naturalDays);
    }

    // ADR-0004 D2: a result that does not fit stops, it never wraps around.
    [Fact]
    public void ResultThatDoesNotFitInARatio_Throws()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, Midnight);

        Assert.Throws<OverflowException>(() => NaturalDays.At(calendar, long.MaxValue));
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void NegativeStepCounter_IsRejected(long stepCount)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);

        Assert.Throws<ArgumentOutOfRangeException>(() => NaturalDays.At(calendar, stepCount));
    }

    private static long StepsFor(long days) => days * StepsPerDay;

    private static double ToDouble(Ratio ratio) => (double)ratio.Numerator / ratio.Denominator;

    private static long QuarterDays(Ratio naturalDays)
    {
        Assert.Equal(0, 4 % naturalDays.Denominator);
        return naturalDays.Numerator * (4 / naturalDays.Denominator);
    }
}
