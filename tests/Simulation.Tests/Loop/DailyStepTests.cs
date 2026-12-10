using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

public class DailyStepTests
{
    private const int StepSeconds = 60;
    private const int DaysPerSeason = 15;
    private const int StepsPerDay = 1_440;
    private const int SixAm = 6 * 3_600;
    private const int Delay = 8;

    // A game that starts at 6:00 closes its first day after 18 hours.
    private const int FirstShortDaySteps = 1_080;

    // CA-23d (a): the daily steps run in their order, in the closing step, and read what the previous ones wrote.
    [Fact]
    public void Run_ClosingStep_RunsTheDailyStepsInOrderAndEachReadsThePrevious()
    {
        var order = new List<(long Step, string Process)>();
        var level = 0;
        var read = 0;
        var step = Build(
            StepsPerDay - 1,
            new Probe("roads.daily", context => { order.Add((context.Step, "roads")); read = level; }, after: "water.daily"),
            new Probe("water.daily", context => { order.Add((context.Step, "water")); level = 3; }));

        step.Run();

        Assert.Equal([(StepsPerDay, "water"), (StepsPerDay, "roads")], order);
        Assert.Equal(3, read);
    }

    // CA-23d (f, g): the counter of the closing step in phase 3 and in phase 2.
    [Fact]
    public void Run_FirstCloseOfAGameFromSix_DailyStepsReadTheNaturalDaysUpToMidnight()
    {
        var daily = default(Ratio);
        var perStep = default(Ratio);
        var step = Build(
            FirstShortDaySteps - 1,
            SixAm,
            null,
            new Probe("water.daily", context => daily = context.NaturalDays),
            new Probe("water.flow", context => perStep = context.NaturalDays, StepPhase.PerStep, Cadence.EveryStep));

        step.Run();

        Assert.Equal(new Ratio(1_461, 320), daily); // 4.565625
        Assert.Equal(new Ratio(1_079 * 1_461, 240L * StepsPerDay), perStep); // 4.561397569
    }

    // CA-07: a slow rate of 7 mm per natural day adds up to the same over a season of any length.
    [Theory]
    [InlineData(15)]
    [InlineData(10)]
    [InlineData(90)]
    public void Run_SlowRateOverASeason_AddsUpToTheSameForAnySeasonLength(int daysPerSeason)
    {
        var millimetres = 0.0;
        var step = new SimulationStep(
            Time(0, daysPerSeason),
            Queue(),
            [new Probe("soil.daily", context => millimetres += 7 * ToDouble(context.Announcement!.Value.NaturalDays))]);

        Run(step, daysPerSeason * StepsPerDay);

        Assert.Equal(639.1875, millimetres, 0.01);
    }

    // CA-46b: the first announcement of a game from 6:00 carries less than a whole day.
    [Fact]
    public void Run_FirstYearFromSix_AnnouncesTheNaturalDaysOfEachClosedDay()
    {
        var announced = new List<Ratio>();
        var step = Build(
            0,
            SixAm,
            null,
            new Probe("soil.daily", context => announced.Add(context.Announcement!.Value.NaturalDays)));

        Run(step, (4 * DaysPerSeason * StepsPerDay) - (StepsPerDay - FirstShortDaySteps));

        Assert.Equal(4 * DaysPerSeason, announced.Count);
        Assert.Equal(new Ratio(1_461, 320), announced[0]); // 4.565625
        Assert.All(announced.GetRange(1, announced.Count - 1), days => Assert.Equal(new Ratio(1_461, 240), days));
        var total = 0.0;
        announced.ForEach(days => total += ToDouble(days));
        Assert.Equal(363.728125, total, 1e-6);
    }

    // CA-61: the deferred step runs R steps into the next day, the plain one in the closing step.
    [Theory]
    [InlineData(1)]
    [InlineData(Delay)]
    [InlineData(StepsPerDay - 1)]
    public void Run_DeferredDailyStep_RunsRStepsAfterTheCloseAndThePlainOneInTheClose(int delay)
    {
        var deferred = new List<long>();
        var plain = new List<long>();
        var step = Build(
            StepsPerDay - 1,
            0,
            State(delay),
            Deferred("water.states", context => deferred.Add(context.Step)),
            new Probe("soil.daily", context => plain.Add(context.Step)));

        Run(step, 1 + delay);

        Assert.Equal([StepsPerDay], plain);
        Assert.Equal([StepsPerDay + delay], deferred);
    }

    // CA-61: with the water photograph of the last step of d and the date of the announcement of d.
    [Fact]
    public void Run_DeferredDailyStep_ReadsThePhotographAndTheDateOfTheClosedDay()
    {
        var water = new WaterDouble(Delay);
        var read = new List<(long Photograph, int ClosedDay, Ratio NaturalDays)>();
        var step = Build(
            StepsPerDay - 1,
            0,
            State(Delay),
            new Probe("water.publish", water.Run, StepPhase.PerStep, Cadence.EveryStep),
            Deferred("water.states", context =>
            {
                var announcement = context.Announcement!.Value;
                read.Add((water.UsablePhotograph, announcement.ClosedDate.Day, announcement.NaturalDays));
            }));

        Run(step, 1 + StepsPerDay + Delay);

        var whole = new Ratio(1_461, 240);
        Assert.Equal([(StepsPerDay, 1, whole), (2 * StepsPerDay, 2, whole)], read);
    }

    [Fact]
    public void Run_DeferredStepAfterTheFirstShortDay_ReadsTheDaysThatCloseAdded()
    {
        var read = new List<(long Step, Ratio NaturalDays)>();
        var step = Build(
            0,
            SixAm,
            State(Delay),
            Deferred("water.states", context => read.Add((context.Step, context.Announcement!.Value.NaturalDays))));

        Run(step, FirstShortDaySteps + Delay);

        Assert.Equal([(FirstShortDaySteps + Delay, new Ratio(1_461, 320))], read);
    }

    [Fact]
    public void Run_DeferredStepAfterTheLastDayOfAYear_ReadsTheSeasonAndYearChangesFromTheState()
    {
        var state = State(Delay);
        var read = new List<DayAnnouncement>();
        var step = Build(
            (4L * DaysPerSeason * StepsPerDay) - 1,
            0,
            state,
            Deferred("water.states", context => read.Add(context.Announcement!.Value)));

        step.Run();
        var pending = new StateHasher([state]).Compute().Total;
        Run(step, Delay);

        var announcement = Assert.Single(read);
        Assert.Equal(new SeasonChange(Season.Winter, Season.Spring), announcement.SeasonChange);
        Assert.Equal(new YearChange(1, 2), announcement.YearChange);
        Assert.NotEqual(pending, new StateHasher([state]).Compute().Total);
    }

    // The announcement of the deferred step is for its processes only: subscribers would get the close twice.
    [Fact]
    public void Run_DeferredStep_AnnouncesNothingToTheOtherPhases()
    {
        var announced = new List<long>();
        var step = Build(
            StepsPerDay - 1,
            0,
            State(Delay),
            Deferred("water.states", _ => { }),
            new Probe(
                "probe.watch",
                context =>
                {
                    if (context.Announcement is not null)
                    {
                        announced.Add(context.Step);
                    }
                },
                StepPhase.Subscribers,
                Cadence.EveryStep));

        Run(step, 1 + Delay);

        Assert.Equal([StepsPerDay], announced);
    }

    // CA-B009-1: the pending deferred step is state.
    [Fact]
    public void WriteState_AfterTheCloseAndBeforeTheDeferredStep_HoldsThePendingDay()
    {
        var state = State(Delay);
        var hasher = new StateHasher([state]);
        var step = Build(StepsPerDay - 1, 0, state, Deferred("water.states", _ => { }));
        var nothing = hasher.Compute().Total;

        step.Run();
        var firstDay = hasher.Compute().Total;
        Run(step, Delay - 1);
        var stillWaiting = hasher.Compute().Total;
        step.Run();
        var released = hasher.Compute().Total;
        Run(step, StepsPerDay - Delay);
        var secondDay = hasher.Compute().Total;

        Assert.NotEqual(nothing, firstDay);
        Assert.Equal(firstDay, stillWaiting);
        Assert.Equal(nothing, released);
        Assert.NotEqual(firstDay, secondDay);
    }

    [Fact]
    public void WriteState_TwoRunsOfTheSameGame_GiveTheSameHash()
    {
        static ulong Hash()
        {
            var state = State(Delay);
            Build(StepsPerDay - 1, 0, state, Deferred("water.states", _ => { })).Run();
            return new StateHasher([state]).Compute().Total;
        }

        Assert.Equal(Hash(), Hash());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(StepsPerDay)]
    [InlineData(StepsPerDay + 1)]
    public void DeferredDayState_DelayOutsideTheDay_Throws(int delay)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => State(delay));
    }

    private static DeferredDayState State(int delay) => new(Time(0), delay);

    private static Probe Deferred(string id, Action<StepContext> body) =>
        new(id, body, StepPhase.Daily, Cadence.DeferredDayClose);

    private static SimulationStep Build(long completedSteps, params Probe[] probes) =>
        Build(completedSteps, 0, null, probes);

    private static SimulationStep Build(
        long completedSteps, int startSecondOfDay, DeferredDayState? deferred, params Probe[] probes) =>
        new(Time(startSecondOfDay), Queue(), probes, deferred: deferred) { StepCount = completedSteps };

    private static void Run(SimulationStep step, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            step.Run();
        }
    }

    private static double ToDouble(Ratio ratio) => (double)ratio.Numerator / ratio.Denominator;

    private static WorldTimeParameters Time(int startSecondOfDay, int daysPerSeason = DaysPerSeason) =>
        new(StepSeconds, 2_400, daysPerSeason, startSecondOfDay);

    private static CommandQueue Queue()
    {
        var types = new CommandTypeRegistry();
        types.Close();
        return new CommandQueue(types, new EmitterTable([], []));
    }

    // The photograph asked for on the last step of a day can be used R steps later (ADR-0002 D5 and D7).
    private sealed class WaterDouble(int delay)
    {
        private long _asked;

        public long UsablePhotograph { get; private set; }

        public void Run(StepContext context)
        {
            if (context.ClosesDay)
            {
                _asked = context.Step;
            }

            if (context.Step == _asked + delay)
            {
                UsablePhotograph = _asked;
            }
        }
    }

    private sealed class Probe(
        string id,
        Action<StepContext> body,
        StepPhase phase = StepPhase.Daily,
        Cadence cadence = Cadence.DayClose,
        string? after = null) : IStepProcess
    {
        public Probe(string id, Action<StepContext> body, string after)
            : this(id, body, StepPhase.Daily, Cadence.DayClose, after)
        {
        }

        public ProcessDescriptor Descriptor { get; } = new(id, phase, cadence, after is null ? [] : [after], []);

        public void Run(in StepContext context) => body(context);
    }
}
