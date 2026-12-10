using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

public class AnnouncementTests
{
    private const int StepSeconds = 60;
    private const int DaysPerSeason = 15;
    private const int StepsPerDay = 1_440;
    private const int StepsPerYear = 4 * DaysPerSeason * StepsPerDay;

    // The step that closes day 15 of winter of year 3, in a game that starts at midnight.
    private const long CloseOfYearThree = 3L * StepsPerYear;

    // The step that closes day 5 of summer of year 1, which changes neither season nor year.
    private const long CloseOfDayFiveOfSummer = (DaysPerSeason + 5) * StepsPerDay;

    // 6.0875 natural days a day of the game (partida/tiempo, F2).
    private static readonly Ratio WholeDay = new(1_461, 240);

    [Theory]
    [InlineData(5 * StepsPerDay, new[] { CalendarChange.Day })]
    [InlineData(DaysPerSeason * StepsPerDay, new[] { CalendarChange.Day, CalendarChange.Season })]
    [InlineData(StepsPerYear, new[] { CalendarChange.Day, CalendarChange.Season, CalendarChange.Year })]
    public void Run_StepThatClosesADay_AnnouncesItsChangesInOrderAndOnce(
        long closingStep, CalendarChange[] expected)
    {
        var spy = new List<CalendarChange>();
        var step = Build(
            closingStep - 2,
            new Probe(StepPhase.Subscribers, context => spy.AddRange(context.Announcement?.Changes ?? [])));

        step.Run();
        step.Run();
        step.Run();

        Assert.Equal(expected, spy);
    }

    [Fact]
    public void Run_LastDayOfAYear_AnnouncesTheDateBeingClosed()
    {
        var date = CloseTheYear().ClosedDate;

        Assert.Equal((3L, Season.Winter, 15), (date.Year, date.Season, date.Day));
    }

    [Fact]
    public void Run_LastDayOfAYear_AnnouncesTheOutgoingAndIncomingSeasonAndYear()
    {
        var announcement = CloseTheYear();

        Assert.Equal(new SeasonChange(Season.Winter, Season.Spring), announcement.SeasonChange);
        Assert.Equal(new YearChange(3, 4), announcement.YearChange);
    }

    [Fact]
    public void Run_DayInTheMiddleOfASeason_AnnouncesNoSeasonNorYearChange()
    {
        var announcement = AnnouncedOn(CloseOfDayFiveOfSummer);

        Assert.Null(announcement.SeasonChange);
        Assert.Null(announcement.YearChange);
    }

    [Fact]
    public void Run_WholeDay_AnnouncesTheNaturalDaysItAdded()
    {
        Assert.Equal(WholeDay, CloseTheYear().NaturalDays);
    }

    [Fact]
    public void Run_Subscribers_ReadTheDateOfTheDayBeingClosed()
    {
        var read = ReadOnClose(StepPhase.Subscribers, CloseOfYearThree).Date;

        Assert.Equal((3L, Season.Winter, 15, 23, 59), (read.Year, read.Season, read.Day, read.Hour, read.Minute));
    }

    [Fact]
    public void Run_AfterTheStepThatClosesTheYear_TheDateIsTheFirstMidnightOfTheNext()
    {
        var read = ReadOnClose(StepPhase.Alerts, CloseOfYearThree).Date;

        Assert.Equal((4L, Season.Spring, 1, 0), (read.Year, read.Season, read.Day, read.SecondOfDay));
    }

    [Theory]
    [InlineData(StepPhase.Daily)]
    [InlineData(StepPhase.Subscribers)]
    [InlineData(StepPhase.ClockAndClimate)]
    [InlineData(StepPhase.Alerts)]
    public void Run_PhasesThreeToSix_ReadTheAnnouncement(StepPhase phase)
    {
        Assert.NotNull(ReadOnClose(phase, CloseOfDayFiveOfSummer).Announcement);
    }

    [Theory]
    [InlineData(StepPhase.Commands)]
    [InlineData(StepPhase.PerStep)]
    public void Run_PhasesOneAndTwo_ReadNoAnnouncement(StepPhase phase)
    {
        Assert.Null(ReadOnClose(phase, CloseOfDayFiveOfSummer).Announcement);
    }

    [Fact]
    public void Run_StepThatClosesNoDay_CarriesNoAnnouncement()
    {
        Assert.Null(ReadOnClose(StepPhase.Alerts, CloseOfDayFiveOfSummer - 1).Announcement);
    }

    [Theory]
    [InlineData(6 * 3_600, 1_080, 320)] // 4.565625 natural days.
    [InlineData(9 * 3_600, 900, 384)] // 3.8046875 natural days.
    public void Run_NewGame_FirstAnnouncesTheDayChangeAtItsFirstMidnight(
        int startSecondOfDay, int steps, long denominator)
    {
        var announced = new List<(long Step, DayAnnouncement Announcement)>();
        var step = Build(
            0,
            startSecondOfDay,
            new Probe(StepPhase.Alerts, context =>
            {
                if (context.Announcement is { } announcement)
                {
                    announced.Add((context.Step, announcement));
                }
            }));

        for (var i = 0; i < steps; i++)
        {
            step.Run();
        }

        var first = Assert.Single(announced);
        var date = first.Announcement.ClosedDate;
        Assert.Equal(steps, first.Step);
        Assert.Equal((1L, Season.Spring, 1), (date.Year, date.Season, date.Day));
        Assert.Equal(new Ratio(1_461, denominator), first.Announcement.NaturalDays);
    }

    [Fact]
    public void Run_ClimateOverADay_ChangesOnlyOnTheStepThatClosesIt()
    {
        var climate = new ClimateDouble();

        RunDayFiveOfSummer(climate, []);

        Assert.Equal([(CloseOfDayFiveOfSummer, true)], climate.Changes);
    }

    [Fact]
    public void Run_Climate_IsReadByPhasesOneToFourOfTheClosedDayAndPhaseSixOfTheNext()
    {
        var climate = new ClimateDouble();
        var read = new List<(StepPhase, int)>();
        Probe Reading(StepPhase phase, Cadence cadence = Cadence.EveryStep) => new(
            phase,
            context =>
            {
                if (context.ClosesDay)
                {
                    read.Add((phase, climate.Day));
                }
            },
            cadence);

        RunDayFiveOfSummer(
            climate,
            [
                Reading(StepPhase.Commands),
                Reading(StepPhase.PerStep),
                Reading(StepPhase.Daily, Cadence.DayClose),
                Reading(StepPhase.Subscribers),
                Reading(StepPhase.Alerts),
            ]);

        Assert.Equal(
            [
                (StepPhase.Commands, 5),
                (StepPhase.PerStep, 5),
                (StepPhase.Daily, 5),
                (StepPhase.Subscribers, 5),
                (StepPhase.Alerts, 6),
            ],
            read);
    }

    [Fact]
    public void Run_Climate_ChangesAtTheSameTimeAsTheDate()
    {
        var climate = new ClimateDouble();

        RunDayFiveOfSummer(climate, []);

        Assert.Equal((6, 0), (climate.Day, climate.SecondOfDay));
    }

    // Control of the test above: it would not see a climate that changes outside phase 5 if it could not fail.
    [Theory]
    [InlineData(StepPhase.PerStep, Cadence.EveryStep)]
    [InlineData(StepPhase.Daily, Cadence.DayClose)]
    public void Run_ClimateRegisteredAsAProcess_DoesNotChangeOnlyInPhaseFive(StepPhase phase, Cadence cadence)
    {
        var climate = new ClimateDouble();
        var probe = new Probe(phase, context => climate.StartNewDay(in context), cadence);
        var step = Build(CloseOfDayFiveOfSummer - StepsPerDay, probe);

        for (var i = 0; i < StepsPerDay; i++)
        {
            step.Run();
        }

        Assert.NotEqual([(CloseOfDayFiveOfSummer, true)], climate.Changes);
    }

    private static void RunDayFiveOfSummer(ClimateDouble climate, Probe[] probes)
    {
        var step = new SimulationStep(Time(0), Queue(), probes)
        {
            StepCount = CloseOfDayFiveOfSummer - StepsPerDay,
            Climate = climate,
        };

        for (var i = 0; i < StepsPerDay; i++)
        {
            step.Run();
        }
    }

    private static DayAnnouncement CloseTheYear() => AnnouncedOn(CloseOfYearThree);

    private static DayAnnouncement AnnouncedOn(long closingStep) =>
        Assert.NotNull(ReadOnClose(StepPhase.Subscribers, closingStep).Announcement);

    private static StepContext ReadOnClose(StepPhase phase, long closingStep)
    {
        var read = default(StepContext);
        var cadence = phase == StepPhase.Daily ? Cadence.DayClose : Cadence.EveryStep;

        Build(closingStep - 1, new Probe(phase, context => read = context, cadence)).Run();

        return read;
    }

    private static SimulationStep Build(long completedSteps, Probe probe) => Build(completedSteps, 0, probe);

    private static SimulationStep Build(long completedSteps, int startSecondOfDay, Probe probe) =>
        new(Time(startSecondOfDay), Queue(), [probe]) { StepCount = completedSteps };

    private static WorldTimeParameters Time(int startSecondOfDay) =>
        new(StepSeconds, 2_400, DaysPerSeason, startSecondOfDay);

    private static CommandQueue Queue()
    {
        var types = new CommandTypeRegistry();
        types.Close();
        return new CommandQueue(types, new EmitterTable([], []));
    }

    // Its weather is the day it belongs to; every move to another day is noted.
    private sealed class ClimateDouble : IClockAndClimatePhase
    {
        public int Day { get; private set; } = 5;

        public int SecondOfDay { get; private set; } = -1;

        // The step of each change and whether the date had already advanced, as it has from phase 5.
        public List<(long Step, bool DateAdvanced)> Changes { get; } = [];

        public void StartNewDay(in StepContext context)
        {
            Day = context.Date.Day;
            SecondOfDay = context.Date.SecondOfDay;
            Changes.Add((context.Step, context.Date != context.StartDate));
        }
    }

    private sealed class Probe(StepPhase phase, Action<StepContext> body, Cadence cadence = Cadence.EveryStep)
        : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new($"probe.{(char)('a' + (int)phase)}", phase, cadence, [], []);

        public void Run(in StepContext context) => body(context);
    }
}
