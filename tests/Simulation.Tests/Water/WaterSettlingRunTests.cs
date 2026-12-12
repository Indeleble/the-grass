using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public sealed class WaterSettlingRunTests
{
    private const long UnitsPerM3 = 10_000;
    private const long Lake = 10_000 * UnitsPerM3;

    private static readonly Ratio CalendarFactorOne = new(1, 1);
    private static readonly Ratio CalendarFactorShortSeasons = new(487, 80);

    [Fact] // CA-21a
    public void It_ends_at_the_close_of_the_day_that_completes_the_stable_days()
    {
        // Day 3 is the first one within 1 % of the day before.
        var valley = new ScriptedValley(day => day switch
        {
            1 => Lake,
            2 => Lake * 12 / 10,
            _ => Lake * 121 / 100,
        });

        var result = WaterSettlingRun.Run(valley, Parameters(stableDays: 5));

        Assert.Equal(new WaterSettlingResult(Days: 7, Converged: true), result);
        Assert.Equal(7, valley.DaysRun);
    }

    [Theory] // CA-21a: strictly under the larger of the two thresholds
    [InlineData(99_000_000L, 100_000_000L, 3)] // exactly 1 % of the volume
    [InlineData(99_000_001L, 100_000_000L, 2)]
    [InlineData(101_000_000L, 100_000_000L, 3)] // the volume going down counts the same
    [InlineData(100_999_999L, 100_000_000L, 2)]
    [InlineData(0L, 10_000L, 3)] // exactly 1 m3, far over 1 % of so little water
    [InlineData(0L, 9_999L, 2)]
    public void A_day_is_stable_only_when_it_varies_less_than_the_threshold(long first, long afterwards, int days)
    {
        var valley = new ScriptedValley(day => day == 1 ? first : afterwards);

        var result = WaterSettlingRun.Run(valley, Parameters(stableDays: 1));

        Assert.Equal(new WaterSettlingResult(days, Converged: true), result);
    }

    [Theory] // CA-21b
    [InlineData(false)]
    [InlineData(true)]
    public void A_valley_that_never_converges_stops_after_the_maximum_of_game_days(bool shortSeasons)
    {
        var factor = shortSeasons ? CalendarFactorShortSeasons : CalendarFactorOne;
        var valley = new ScriptedValley(day => day % 2 == 0 ? Lake * 2 : Lake, factor);

        var result = WaterSettlingRun.Run(valley, Parameters(stableDays: 5));

        Assert.Equal(new WaterSettlingResult(Days: 365, Converged: false), result);
        Assert.Equal(365, valley.DaysRun);
        Assert.Equal(365 * factor.Numerator, valley.NaturalDaysRun * factor.Denominator);
    }

    [Theory] // CA-21f
    [InlineData(false)]
    [InlineData(true)]
    public void A_day_over_the_threshold_puts_the_count_of_stable_days_back_to_zero(bool shortSeasons)
    {
        // Days 2 and 3 are stable, day 4 is not, and days 5 to 9 are the five that count.
        var factor = shortSeasons ? CalendarFactorShortSeasons : CalendarFactorOne;
        var valley = new ScriptedValley(day => day < 4 ? Lake : Lake * 2, factor);

        var result = WaterSettlingRun.Run(valley, Parameters(stableDays: 5));

        Assert.Equal(new WaterSettlingResult(Days: 9, Converged: true), result);
    }

    [Fact] // CA-21c
    public void A_valley_without_water_converges_by_the_absolute_minimum()
    {
        var valley = new ScriptedValley(_ => 0);

        var result = WaterSettlingRun.Run(valley, Parameters(stableDays: 5));

        // The first day has no close before it to be compared with.
        Assert.Equal(new WaterSettlingResult(Days: 6, Converged: true), result);
    }

    [Theory] // It says how many days it ran and whether it converged, also on the last day allowed
    [InlineData(6, 6, true)]
    [InlineData(5, 5, false)]
    public void Converging_on_the_last_day_allowed_counts_as_converged(int maxDays, int days, bool converged)
    {
        var valley = new ScriptedValley(_ => Lake);

        var result = WaterSettlingRun.Run(valley, Parameters(stableDays: 5, maxDays));

        Assert.Equal(new WaterSettlingResult(days, converged), result);
        Assert.Equal(days, valley.DaysRun);
    }

    private static HydrologySettlementParameters Parameters(int stableDays, int maxDays = 365) => new()
    {
        ManningN = new Ratio(35, 1000),
        InitialSoilMoisturePct = 50,
        ThresholdFractionPerDay = new Ratio(1, 100),
        MinThresholdM3PerDay = new Ratio(1, 1),
        StableDays = stableDays,
        MaxDays = maxDays,
    };

    // A double of the settling valley: the volume at the close of each day is scripted. The calendar factor only
    // tells how many natural days of slow rates each game day is worth.
    private sealed class ScriptedValley(Func<int, long> volumeAtCloseOfDay, Ratio? calendarFactor = null)
        : IWaterSettlingDay
    {
        private readonly Ratio _calendarFactor = calendarFactor ?? CalendarFactorOne;

        public int DaysRun { get; private set; }

        public double NaturalDaysRun => (double)DaysRun * _calendarFactor.Numerator / _calendarFactor.Denominator;

        public long SimulateDay() => volumeAtCloseOfDay(++DaysRun);
    }
}
