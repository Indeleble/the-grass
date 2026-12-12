using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public sealed class RiverInflowTests
{
    private const int StepSeconds = 60;
    private const int StepsPerDay = 1440;

    private static readonly Ratio One = new(1, 1);
    private static readonly Ratio FifteenDayFactor = new(1461, 240);

    // CA-03a.
    [Fact]
    public void TakeStep_ClimatePublishesNormalThenDry_UsesTheFactorOfEachYear()
    {
        var years = new YearTypes { CurrentYearType = YearType.Normal };
        var river = River(years, One);

        var firstSummer = DayUnits(river, year: 1, Season.Summer, day: 1);
        years.CurrentYearType = YearType.Dry;
        var secondSummer = DayUnits(river, year: 2, Season.Summer, day: 1);
        var secondAutumn = DayUnits(river, year: 2, Season.Autumn, day: 1);

        Assert.Equal(25_920_000, firstSummer);
        Assert.Equal(0, secondSummer);
        Assert.Equal(43_200_000, secondAutumn);
    }

    // CA-03a: the year type is read, never rolled, so it cannot move any roll of hydrology.
    [Fact]
    public void TakeStep_WhateverTheYearType_PeakFallsOnTheSameDays()
    {
        var normal = River(new YearTypes { CurrentYearType = YearType.Normal }, One);
        var dry = River(new YearTypes { CurrentYearType = YearType.Dry }, One);

        var daysOfNormal = DaysAboveTheFirst(normal, year: 2);

        Assert.Equal(3, daysOfNormal.Count);
        Assert.Equal(daysOfNormal, DaysAboveTheFirst(dry, year: 2));
    }

    // The first day of spring is never of the peak, so the days that bring more are those of the peak.
    private static List<int> DaysAboveTheFirst(RiverInflow river, int year)
    {
        var baseUnits = DayUnits(river, year, Season.Spring, day: 1);
        return Enumerable.Range(2, 14).Where(day => DayUnits(river, year, Season.Spring, day) > baseUnits).ToList();
    }

    // CA-03b.
    [Theory]
    [InlineData(Season.Spring, 129_600_000)]
    [InlineData(Season.Summer, 0)]
    [InlineData(Season.Autumn, 43_200_000)]
    [InlineData(Season.Winter, 64_800_000)]
    public void TakeStep_DryYear_HalvesEverySeasonAndStopsSummer(Season season, long expected)
    {
        var river = River(new YearTypes { CurrentYearType = YearType.Dry }, One);

        Assert.Equal(expected, DayUnits(river, year: 1, season, OffPeakDay(season)));
    }

    // CA-03c.
    [Theory]
    [InlineData(Season.Spring, 414_720_000)]
    [InlineData(Season.Summer, 41_472_000)]
    [InlineData(Season.Autumn, 138_240_000)]
    [InlineData(Season.Winter, 207_360_000)]
    public void TakeStep_WetYearOutsideThePeak_AppliesTheWetFactor(Season season, long expected)
    {
        var river = River(new YearTypes { CurrentYearType = YearType.Wet }, One);

        Assert.Equal(expected, DayUnits(river, year: 1, season, OffPeakDay(season)));
    }

    // CA-05a.
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(12345UL)]
    public void Includes_ASpring_HasExactlyThePeakDaysInARowAfterTheFirstDay(ulong seed)
    {
        var days = PeakDays(Peak(seed), year: 1);

        Assert.Equal(3, days.Count);
        Assert.Equal(Enumerable.Range(days[0], 3), days);
        Assert.InRange(days[0], 2, 13);
        Assert.Equal(days, PeakDays(Peak(seed), year: 1));
    }

    // CA-05a: with 14 of 15 days the only possible start is day 2.
    [Fact]
    public void Includes_PeakOfFourteenDaysOfFifteen_AlwaysStartsOnTheSecondDay()
    {
        for (var seed = 0UL; seed < 100; seed++)
        {
            Assert.Equal(Enumerable.Range(2, 14), PeakDays(Peak(seed, peakDays: 14), year: 1));
        }
    }

    [Fact]
    public void Includes_ManySeedsAndYears_DrawsEveryPossibleStart()
    {
        var starts = new SortedSet<int>();
        for (var seed = 0UL; seed < 100; seed++)
        {
            starts.Add(PeakDays(Peak(seed), year: 1)[0]);
        }

        var peak = Peak(seed: 7);
        var startsOfYears = Enumerable.Range(1, 20).Select(year => PeakDays(peak, year)[0]).Distinct();

        Assert.Equal(Enumerable.Range(2, 12), starts);
        Assert.True(startsOfYears.Count() > 1);
    }

    [Theory]
    [InlineData(Season.Summer)]
    [InlineData(Season.Autumn)]
    [InlineData(Season.Winter)]
    public void Includes_OutsideSpring_IsNeverThePeak(Season season)
    {
        var peak = Peak(seed: 7);

        Assert.DoesNotContain(Enumerable.Range(1, 15), day => peak.Includes(DateOf(1, season, day, 15)));
    }

    // CA-05b: 1.92 m3/s of peak over 0.48 of base flow.
    [Fact]
    public void TakeStep_WetPeakDayWithoutCalendarFactor_AddsThePeakToTheBaseFlow()
    {
        var river = River(new YearTypes { CurrentYearType = YearType.Wet }, One);
        var peakDay = PeakDays(Peak(seed: 7), year: 1)[0];

        Assert.Equal(2_073_600_000, DayUnits(river, year: 1, Season.Spring, peakDay));
        Assert.Equal(414_720_000, DayUnits(river, year: 1, Season.Spring, OffPeakDay(Season.Spring)));
    }

    // CA-05c: the peak (1.2 m3/s normal, 0.6 dry) does not carry the calendar factor; the base flow does.
    [Theory]
    [InlineData(10, YearType.Normal, 2_366_820_000L, 1_036_800_000)]
    [InlineData(10, YearType.Dry, 1_183_410_000, 518_400_000)]
    [InlineData(15, YearType.Normal, 1_577_880_000, 1_036_800_000)]
    [InlineData(15, YearType.Dry, 788_940_000, 518_400_000)]
    [InlineData(90, YearType.Normal, 262_980_000, 1_036_800_000)]
    [InlineData(90, YearType.Dry, 131_490_000, 518_400_000)]
    public void TakeStep_PeakDayWithCalendarFactor_DoesNotScaleThePeak(
        int daysPerSeason, YearType type, long baseUnits, long peakUnits)
    {
        var factor = new Calendar(StepSeconds, daysPerSeason, 0).Factor;
        var river = River(new YearTypes { CurrentYearType = type }, factor, daysPerSeason);
        var peakDay = PeakDays(Peak(seed: 7, daysPerSeason: daysPerSeason), year: 1, daysPerSeason)[0];

        Assert.Equal(baseUnits + peakUnits, DayUnits(river, 1, Season.Spring, peakDay, daysPerSeason));
    }

    // CA-30: 15,778.8 m3 and 2,592 m3.
    [Theory]
    [InlineData(true, 157_788_000)]
    [InlineData(false, 25_920_000)]
    public void TakeStep_ASummerDay_LetsInTheWholeVolume(bool scaled, long expected)
    {
        var river = River(new YearTypes(), scaled ? FifteenDayFactor : One);

        Assert.Equal(expected, DayUnits(river, year: 1, Season.Summer, day: 1));
    }

    // CA-30: a flow below one unit per step is carried, not lost.
    [Fact]
    public void TakeStep_FlowBelowOneUnitPerStep_CarriesTheRemainder()
    {
        // 0.6 units per step.
        var river = River(new YearTypes(), One, summer: "0.000001");

        var first = river.TakeStep(DateOf(1, Season.Summer, 1, 15)).TenthsOfLitre;
        var total = first;
        for (var step = 1; step < StepsPerDay; step++)
        {
            total += river.TakeStep(DateOf(1, Season.Summer, 1, 15)).TenthsOfLitre;
        }

        Assert.Equal(0, first);
        Assert.Equal(864, total);
    }

    [Fact]
    public void Restore_TheRemainderReadBefore_ContinuesTheSameSequence()
    {
        var original = River(new YearTypes(), One, summer: "0.000001");
        var date = DateOf(1, Season.Summer, 1, 15);
        original.TakeStep(date);
        var restored = River(new YearTypes(), One, summer: "0.000001");

        restored.Restore(original.Remainder);

        Assert.NotEqual(0, original.Remainder);
        Assert.Equal(original.TakeStep(date), restored.TakeStep(date));
        Assert.Equal(original.Remainder, restored.Remainder);
    }

    [Fact]
    public void TextIds_DeclareTheFloodPeakDay()
    {
        Assert.Equal(["hydrology.flood_peak_day"], HydrologyRollPurposes.TextIds);
    }

    private static FloodPeak Peak(ulong seed, int peakDays = 3, int daysPerSeason = 15)
    {
        var registry = RollPurposeRegistry.Validate(HydrologyRollPurposes.TextIds);
        var flood = new HydrologyFloodParameters
        {
            PeakInflowFactor = new Ratio(4, 1),
            PeakDays = peakDays,
            MarginM = 0.2,
            HysteresisM = 0.05,
            BankToleranceM = 60,
            MudStripDays = 10,
        };

        return new FloodPeak(
            new KeyedRandom(new WorldSeed(seed)), new HydrologyRollPurposes(registry), flood, daysPerSeason);
    }

    private static RiverInflow River(
        YearTypes years, Ratio calendarFactor, int daysPerSeason = 15, string summer = "0.03")
    {
        var inflow = new HydrologyInflowParameters
        {
            SpringM3PerS = Ratio.ParseDecimal("0.3"),
            SummerM3PerS = Ratio.ParseDecimal(summer),
            AutumnM3PerS = Ratio.ParseDecimal("0.1"),
            WinterM3PerS = Ratio.ParseDecimal("0.15"),
            DryYearFactor = Ratio.ParseDecimal("0.5"),
            WetYearFactor = Ratio.ParseDecimal("1.6"),
        };

        return new RiverInflow(
            inflow, Peak(seed: 7, daysPerSeason: daysPerSeason), new RiverClock(calendarFactor, StepSeconds), years);
    }

    private static WorldDate DateOf(int year, Season season, int day, int daysPerSeason)
    {
        var daysElapsed = (((((year - 1) * 4) + (int)season) * daysPerSeason) + day) - 1;
        return new Calendar(StepSeconds, daysPerSeason, 0).DateAt((long)daysElapsed * StepsPerDay);
    }

    private static List<int> PeakDays(FloodPeak peak, int year, int daysPerSeason = 15) =>
        Enumerable.Range(1, daysPerSeason)
            .Where(day => peak.Includes(DateOf(year, Season.Spring, day, daysPerSeason)))
            .ToList();

    // The first day of a season is never one of the peak.
    private static int OffPeakDay(Season season) => season == Season.Spring ? 1 : 2;

    private static long DayUnits(
        RiverInflow river, int year, Season season, int day, int daysPerSeason = 15)
    {
        var date = DateOf(year, season, day, daysPerSeason);
        var total = 0L;
        for (var step = 0; step < StepsPerDay; step++)
        {
            total += river.TakeStep(date).TenthsOfLitre;
        }

        return total;
    }

    private sealed class YearTypes : IYearTypeSource
    {
        public YearType CurrentYearType { get; set; }
    }
}
