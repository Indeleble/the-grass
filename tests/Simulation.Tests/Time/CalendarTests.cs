using System;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Time;

public class CalendarTests
{
    private const int StepSeconds = 60;
    private const int SecondsPerDay = 86_400;
    private const int StepsPerDay = 1_440;
    private const int Midnight = 0;
    private const int SixInTheMorning = 6 * 3_600;

    // CA-01.
    [Fact]
    public void FullDay_FromMidnight_Takes1440StepsThatAddUpTo86400Seconds()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, Midnight);

        long steps = 0;
        long elapsedSeconds = 0;
        while (calendar.DateAt(steps).Day == 1)
        {
            steps++;
            elapsedSeconds += StepSeconds;
        }

        Assert.Equal(StepsPerDay, steps);
        Assert.Equal(SecondsPerDay, elapsedSeconds);
    }

    // CA-01.
    [Fact]
    public void LastStepOfTheDay_Reads2359_AndTheNextOneReadsMidnightOfTheNextDay()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, Midnight);

        WorldDate last = calendar.DateAt(StepsPerDay - 1);
        WorldDate next = calendar.DateAt(StepsPerDay);

        Assert.Equal((1, 23, 59), (last.Day, last.Hour, last.Minute));
        Assert.Equal((2, 0, 0), (next.Day, next.Hour, next.Minute));
        Assert.Equal(0, next.SecondOfDay);
    }

    // CA-01.
    [Fact]
    public void TimeOfDay_NeverReaches24Hours()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, Midnight);

        for (long steps = 0; steps <= 2 * StepsPerDay; steps++)
        {
            Assert.InRange(calendar.DateAt(steps).SecondOfDay, 0, SecondsPerDay - 1);
        }
    }

    // Rule 3: the start hour is part of the calendar, so the first day is shorter.
    [Fact]
    public void StartHour_IsTheTimeAtStepZero_AndShortensTheFirstDay()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);
        const int stepsToMidnight = 18 * 60;

        AssertDate(calendar.DateAt(0), 1, Season.Spring, 1, SixInTheMorning);
        AssertDate(calendar.DateAt(stepsToMidnight - 1), 1, Season.Spring, 1, SecondsPerDay - StepSeconds);
        AssertDate(calendar.DateAt(stepsToMidnight), 1, Season.Spring, 2, Midnight);
    }

    // The step that closes a day runs in it, and the days do not start again with the year.
    [Fact]
    public void DayOf_ChangesOnTheStepAfterTheClose()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);
        const int stepsToMidnight = 18 * 60;
        const int daysPerYear = 60;

        Assert.Equal(1, calendar.DayOf(1));
        Assert.Equal(1, calendar.DayOf(stepsToMidnight));
        Assert.Equal(2, calendar.DayOf(stepsToMidnight + 1));
        Assert.Equal(daysPerYear + 1, calendar.DayOf(stepsToMidnight + ((daysPerYear - 1) * StepsPerDay) + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => calendar.DayOf(0));
    }

    // CA-02.
    [Theory]
    [InlineData(15, 14, 1, Season.Spring, 15)]
    [InlineData(15, 15, 1, Season.Summer, 1)]
    [InlineData(15, 44, 1, Season.Autumn, 15)]
    [InlineData(15, 45, 1, Season.Winter, 1)]
    [InlineData(15, 59, 1, Season.Winter, 15)]
    [InlineData(15, 60, 2, Season.Spring, 1)]
    [InlineData(10, 40, 2, Season.Spring, 1)]
    [InlineData(90, 360, 2, Season.Spring, 1)]
    public void DaysLater_GivesTheExpectedDateAtTheSameHour(
        int daysPerSeason, int days, int year, Season season, int day)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason, SixInTheMorning);

        WorldDate date = calendar.DateAt(StepsFor(days));

        AssertDate(date, year, season, day, SixInTheMorning);
    }

    // CA-39 (calendar part).
    [Fact]
    public void SixMillionDaysLater_IsSpringDay1OfYear100001()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);
        long steps = StepsFor(6_000_000);

        Assert.Equal(8_640_000_000L, steps);
        AssertDate(calendar.DateAt(steps), 100_001, Season.Spring, 1, SixInTheMorning);
    }

    // CA-39 and ADR-0002 D1: only the counter limits the calendar.
    [Fact]
    public void LargestStepCounter_DoesNotOverflow()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);

        WorldDate date = calendar.DateAt(long.MaxValue);

        AssertDate(date, 106_751_991_167_301L, Season.Autumn, 10, 7 * 60);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    [InlineData(7)]
    [InlineData(64)] // Divides 86,400 but not 1,800.
    [InlineData(3_600)] // Divides 86,400 but not 1,800.
    public void WorldStep_ThatDoesNotDivideADayAndHalfAnHour_IsRejected(int worldStepSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Calendar(worldStepSeconds, daysPerSeason: 15, Midnight));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1_800)]
    public void WorldStep_AtTheLimitsOfTheDivisors_IsAccepted(int worldStepSeconds)
    {
        var calendar = new Calendar(worldStepSeconds, daysPerSeason: 15, Midnight);

        WorldDate date = calendar.DateAt(SecondsPerDay / worldStepSeconds);

        AssertDate(date, 1, Season.Spring, 2, Midnight);
    }

    // TD-122: the loader asks the calendar, so that each rule is written once.
    [Theory]
    [InlineData(1, true)]
    [InlineData(StepSeconds, true)]
    [InlineData(1_800, true)]
    [InlineData(0, false)]
    [InlineData(-StepSeconds, false)]
    [InlineData(7, false)]
    [InlineData(64, false)]
    [InlineData(3_600, false)]
    public void IsWorldStep_OnlyForTheDivisorsOfHalfAnHour(int seconds, bool expected) =>
        Assert.Equal(expected, Calendar.IsWorldStep(seconds));

    // TD-122
    [Theory]
    [InlineData(Midnight, StepSeconds, true)]
    [InlineData(SixInTheMorning, 1_800, true)]
    [InlineData(SixInTheMorning + 30, StepSeconds, false)]
    [InlineData(StepSeconds, 1_800, false)]
    public void FallsOnAStep_OnlyForTheMultiplesOfTheWorldStep(int secondOfDay, int worldStepSeconds, bool expected) =>
        Assert.Equal(expected, Calendar.FallsOnAStep(secondOfDay, worldStepSeconds));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DaysPerSeason_NotPositive_IsRejected(int daysPerSeason)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Calendar(StepSeconds, daysPerSeason, Midnight));
    }

    // TD-024: a negative start gives an impossible date; the day ends before 86,400.
    [Theory]
    [InlineData(StepSeconds, -StepSeconds)]
    [InlineData(1, -1)]
    [InlineData(StepSeconds, int.MinValue)]
    [InlineData(StepSeconds, SecondsPerDay)]
    [InlineData(1, SecondsPerDay)]
    [InlineData(StepSeconds, SixInTheMorning + SecondsPerDay)]
    [InlineData(StepSeconds, int.MaxValue)]
    public void StartSecond_OutsideTheDay_IsRejected(int worldStepSeconds, int startSecondOfDay) =>
        AssertStartSecondIsRejected(worldStepSeconds, startSecondOfDay);

    // TD-024: otherwise a step would cross midnight.
    [Theory]
    [InlineData(StepSeconds, 1)]
    [InlineData(StepSeconds, SixInTheMorning + 30)]
    [InlineData(StepSeconds, SecondsPerDay - 1)]
    [InlineData(1_800, StepSeconds)]
    public void StartSecond_ThatIsNotAMultipleOfTheWorldStep_IsRejected(int worldStepSeconds, int startSecondOfDay) =>
        AssertStartSecondIsRejected(worldStepSeconds, startSecondOfDay);

    // TD-024: the first and the last start that a day allows.
    [Theory]
    [InlineData(1, Midnight)]
    [InlineData(1, SecondsPerDay - 1)]
    [InlineData(StepSeconds, SecondsPerDay - StepSeconds)]
    [InlineData(1_800, SecondsPerDay - 1_800)]
    public void StartSecond_AtTheLimitsOfTheDay_IsAccepted(int worldStepSeconds, int startSecondOfDay)
    {
        var calendar = new Calendar(worldStepSeconds, daysPerSeason: 15, startSecondOfDay);

        AssertDate(calendar.DateAt(0), 1, Season.Spring, 1, startSecondOfDay);
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void NegativeStepCounter_IsRejected(long stepCount)
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);

        Assert.Throws<ArgumentOutOfRangeException>(() => calendar.DateAt(stepCount));
    }

    [Fact]
    public void DefaultDate_ReadsAsTheFirstMidnightOfYear1()
    {
        WorldDate date = default;

        AssertDate(date, 1, Season.Spring, 1, Midnight);
        Assert.Equal((0, 0), (date.Hour, date.Minute));
        Assert.Equal(new Calendar(StepSeconds, daysPerSeason: 15, Midnight).DateAt(0), date);
    }

    [Fact]
    public void Dates_AreCreatedOnlyByTheCalendar()
    {
        var calendar = new Calendar(StepSeconds, daysPerSeason: 15, SixInTheMorning);

        Assert.Empty(typeof(WorldDate).GetConstructors());
        AssertDate(calendar.DateAt(0), 1, Season.Spring, 1, SixInTheMorning);
    }

    private static long StepsFor(long days) => days * StepsPerDay;

    private static void AssertStartSecondIsRejected(int worldStepSeconds, int startSecondOfDay)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Calendar(worldStepSeconds, daysPerSeason: 15, startSecondOfDay));

        Assert.Equal("startSecondOfDay", error.ParamName);
    }

    private static void AssertDate(WorldDate date, long year, Season season, int day, int secondOfDay) =>
        Assert.Equal((year, season, day, secondOfDay), (date.Year, date.Season, date.Day, date.SecondOfDay));
}
