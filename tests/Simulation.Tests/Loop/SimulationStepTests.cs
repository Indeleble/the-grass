using System;
using System.Collections.Generic;
using System.Globalization;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

public class SimulationStepTests
{
    private const int StepSeconds = 60;
    private const int DaysPerSeason = 15;
    private const int StepsPerDay = 1_440;
    private const int SixAm = 6 * 3_600;
    private const int OnePm = 13 * 3_600;

    // 23:59 of day 15 of spring in a game that starts at midnight.
    private const long LastStepOfSpring = (DaysPerSeason * StepsPerDay) - 1;

    // 13:00 of day 2 in a game that starts at 6:00: 31 hours.
    private const long OnePmOfDayTwo = 31 * 60;

    [Fact]
    public void Run_PerStepProcesses_RunInTheDeclaredOrder()
    {
        var world = new FakeWorld();
        var order = new List<string>();

        // Declared water, river, rescue; registered the other way round.
        world.Build(
            new FakeProcess("roads.rescue", StepPhase.PerStep, _ => order.Add("rescue"), anchor: Anchor.Last),
            new FakeProcess("river.inflow", StepPhase.PerStep, _ => order.Add("river"), after: "water.flow"),
            new FakeProcess("water.flow", StepPhase.PerStep, _ => order.Add("water"))).Run();

        Assert.Equal(["water", "river", "rescue"], order);
    }

    [Fact]
    public void Run_Order_IsReadByThePerStepProcessesOfTheSameStep()
    {
        var world = new FakeWorld();
        var read = 0;
        var step = world.Build(
            new FakeProcess("roads.rescue", StepPhase.PerStep, _ => read = world.Hydrology.Level));
        world.Queue.PlayerInbox.Submit(new SetLevel(7));

        step.Run();

        Assert.Equal(7, read);
    }

    [Fact]
    public void Run_WriteOfAnEarlierProcess_IsReadByALaterOneInTheSameStep()
    {
        var world = new FakeWorld();
        var flow = 0;
        var read = 0;

        world.Build(
            new FakeProcess("roads.rescue", StepPhase.PerStep, _ => read = flow, anchor: Anchor.Last),
            new FakeProcess("water.flow", StepPhase.PerStep, _ => flow = 3)).Run();

        Assert.Equal(3, read);
    }

    [Theory]
    [InlineData(0, LastStepOfSpring, 15, 23, 59)]
    [InlineData(SixAm, OnePmOfDayTwo, 2, 13, 0)]
    public void Run_PhasesOneToFour_ReadTheDateOfTheStartOfTheStep(
        int startSecondOfDay, long completedSteps, int day, int hour, int minute)
    {
        var world = new FakeWorld(startSecondOfDay);
        var read = new List<(Season, int, int, int)>();
        void Note(StepContext context)
        {
            read.Add((context.Date.Season, context.Date.Day, context.Date.Hour, context.Date.Minute));
            read.Add((context.StartDate.Season, context.StartDate.Day, context.StartDate.Hour, context.StartDate.Minute));
        }

        world.Build(
            completedSteps,
            new FakeProcess("water.flow", StepPhase.PerStep, Note),
            new FakeProcess("mods.watch", StepPhase.Subscribers, Note)).Run();

        Assert.Equal(4, read.Count);
        Assert.All(read, entry => Assert.Equal((Season.Spring, day, hour, minute), entry));
    }

    [Theory]
    [InlineData(StepPhase.PerStep, 0)]
    [InlineData(StepPhase.Subscribers, 1)]
    [InlineData(StepPhase.ClockAndClimate, 1)]
    [InlineData(StepPhase.Alerts, 1)]
    public void Run_Counter_CountsTheStepFromPhaseThree(StepPhase phase, int stepsCounted)
    {
        var world = new FakeWorld(SixAm);
        var read = default(StepContext);
        var step = world.Build(OnePmOfDayTwo, new FakeProcess("probe.read", phase, context => read = context));

        step.Run();

        var counter = OnePmOfDayTwo + stepsCounted;
        Assert.Equal(OnePmOfDayTwo + 1, read.Step);
        Assert.Equal(StepSeconds, read.StepSeconds);
        Assert.Equal(counter, read.CompletedSteps);

        // 6.0875 natural days a day of the game: 7.86302083 at 13:00 and 7.86724826 at 13:01.
        Assert.Equal(new Ratio(counter * 1_461, 240L * StepsPerDay), read.NaturalDays);
    }

    [Theory]
    [InlineData(StepPhase.ClockAndClimate)]
    [InlineData(StepPhase.Alerts)]
    public void Run_PhasesFiveAndSix_ReadTheDateOfTheEndOfTheStep(StepPhase phase)
    {
        var world = new FakeWorld();
        var read = default(StepContext);
        var step = world.Build(LastStepOfSpring, new FakeProcess("probe.read", phase, context => read = context));

        step.Run();

        Assert.Equal((Season.Summer, 1, 0), (read.Date.Season, read.Date.Day, read.Date.SecondOfDay));
        Assert.Equal((Season.Spring, 15), (read.StartDate.Season, read.StartDate.Day));
    }

    [Fact]
    public void Run_EachStep_AddsOneToTheCounter()
    {
        var step = new FakeWorld().Build(5);

        step.Run();
        step.Run();

        Assert.Equal(7, step.StepCount);
    }

    [Fact]
    public void StepCount_Negative_Throws()
    {
        var world = new FakeWorld();

        Assert.Throws<ArgumentOutOfRangeException>(() => world.Build(-1));
    }

    [Theory]
    [InlineData(StepPhase.PerStep)]
    [InlineData(StepPhase.Subscribers)]
    public void Run_CommandOfAProcess_AppliesInPhaseOneOfTheNextStep(StepPhase phase)
    {
        var world = new FakeWorld();
        var roads = world.Queue.SinkForSystem("roads");
        var step = world.Build(new FakeProcess("roads.use", phase, context =>
        {
            if (context.Step == 1)
            {
                roads.Emit(new SetLevel(4));
            }
        }));

        step.Run();
        Assert.Equal(0, world.Hydrology.Level);

        step.Run();
        Assert.Equal(4, world.Hydrology.Level);
        Assert.Equal(2, world.Hydrology.AppliedAtStep);
    }

    // The rest of a process is given as a read only interface, so a command is its only way to change it.
    [Fact]
    public void Run_ProcessOfAnotherSystem_ChangesItOnlyThroughACommandOfTheNextStep()
    {
        var world = new FakeWorld();
        var roads = world.Queue.SinkForSystem("roads");
        IReadOnlyLevel hydrology = world.Hydrology;
        var seen = new List<int>();
        var step = world.Build(new FakeProcess("roads.use", StepPhase.PerStep, _ =>
        {
            seen.Add(hydrology.Level);
            roads.Emit(new SetLevel(hydrology.Level + 1));
        }));

        step.Run();
        step.Run();
        step.Run();

        Assert.Equal([0, 1, 2], seen);
    }

    [Fact]
    public void Run_DayCloseProcess_RunsOnlyOnTheStepThatEndsAtMidnight()
    {
        var world = new FakeWorld();
        var closed = new List<long>();
        var flags = new List<bool>();
        var step = world.Build(
            LastStepOfSpring - 1,
            new FakeProcess("soil.close", StepPhase.Daily, context => closed.Add(context.Step), Cadence.DayClose),
            new FakeProcess("probe.read", StepPhase.PerStep, context => flags.Add(context.ClosesDay)));

        step.Run();
        step.Run();
        step.Run();

        Assert.Equal([LastStepOfSpring + 1], closed);
        Assert.Equal([false, true, false], flags);
    }

    [Fact]
    public void Constructor_DeferredDayCloseProcessWithoutItsState_ThrowsNamingIt()
    {
        var world = new FakeWorld();
        var deferred = new FakeProcess("water.daily", StepPhase.Daily, _ => { }, Cadence.DeferredDayClose);

        var error = Assert.Throws<ArgumentException>(() => world.Build(deferred));

        Assert.Contains("water.daily", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_Publisher_PublishesOnceAfterPhaseSix()
    {
        var world = new FakeWorld();
        var order = new List<string>();
        var publisher = new FakePublisher(context => order.Add($"publish {context.CompletedSteps}"));
        var step = world.Build(
            publisher,
            0,
            new FakeProcess("alerts.check", StepPhase.Alerts, _ => order.Add("alerts")));

        step.Run();

        Assert.Equal(["alerts", "publish 1"], order);
    }

    [Fact]
    public void Run_SameProcessesAndOrders_GiveTheSameState()
    {
        Assert.Equal(History(), History());
    }

    [Fact]
    public void Run_History_IsTheExpectedOne()
    {
        // Without this the double run would pass if nothing ran at all.
        Assert.Equal(["1:0", "2:5", "3:6"], History());
    }

    private static List<string> History()
    {
        var world = new FakeWorld();
        var history = new List<string>();
        var roads = world.Queue.SinkForSystem("roads");
        var step = world.Build(
            new FakeProcess("roads.use", StepPhase.PerStep, context =>
            {
                history.Add(string.Create(CultureInfo.InvariantCulture, $"{context.Step}:{world.Hydrology.Level}"));
                roads.Emit(new SetLevel(world.Hydrology.Level == 0 ? 5 : world.Hydrology.Level + 1));
            }));

        step.Run();
        step.Run();
        step.Run();
        return history;
    }

    private interface IReadOnlyLevel
    {
        int Level { get; }
    }

    private sealed class FakeOwner;

    private readonly record struct SetLevel(int Value) : ICommand<FakeOwner>;

    private sealed class FakeHydrology : ICommandHandler<SetLevel>, IReadOnlyLevel
    {
        public int Level { get; private set; }

        public long AppliedAtStep { get; private set; }

        public CommandResult Validate(in SetLevel command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in SetLevel command, in CommandContext context)
        {
            Level = command.Value;
            AppliedAtStep = context.Key.Step;
            return 0;
        }
    }

    private sealed class FakeProcess(
        string id,
        StepPhase phase,
        Action<StepContext> body,
        Cadence cadence = Cadence.EveryStep,
        Anchor anchor = Anchor.None,
        string? after = null) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new(id, phase, cadence, after is null ? [] : [after], [], anchor);

        public void Run(in StepContext context) => body(context);
    }

    private sealed class FakePublisher(Action<StepContext> body) : IStepPublisher
    {
        public void Publish(in StepContext context) => body(context);
    }

    private sealed class FakeWorld
    {
        private readonly WorldTimeParameters _time;

        public FakeWorld(int startSecondOfDay = 0)
        {
            _time = new WorldTimeParameters(StepSeconds, 2_400, DaysPerSeason, startSecondOfDay);
            var types = new CommandTypeRegistry();
            types.Register<SetLevel, FakeOwner>(
                new CommandDeclaration(
                    "hydrology.set_level", 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.System]),
                (in SetLevel _) => null);
            types.Close();
            Queue = new CommandQueue(types, new EmitterTable(["roads"], []));
            Queue.RegisterHandler<SetLevel>(Hydrology);
        }

        public CommandQueue Queue { get; }

        public FakeHydrology Hydrology { get; } = new();

        public SimulationStep Build(params FakeProcess[] processes) => Build(0, processes);

        public SimulationStep Build(long completedSteps, params FakeProcess[] processes) =>
            new(_time, Queue, processes) { StepCount = completedSteps };

        public SimulationStep Build(
            IStepPublisher publisher, long completedSteps, params FakeProcess[] processes) =>
            new(_time, Queue, processes, publisher) { StepCount = completedSteps };
    }
}
