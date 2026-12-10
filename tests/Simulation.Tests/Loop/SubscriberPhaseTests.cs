using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

public class SubscriberPhaseTests
{
    private const int StepSeconds = 60;
    private const int DaysPerSeason = 15;
    private const int StepsPerDay = 1_440;

    // The step that closes day 15 of winter of year 1: day, season and year change.
    private const long CloseOfYearOne = 4L * DaysPerSeason * StepsPerDay;

    // The step that closes day 1 of spring, which changes neither season nor year.
    private const long CloseOfDayOne = StepsPerDay;

    [Theory]
    [InlineData("b", "a", "a", "b")]
    [InlineData("a", "Z", "Z", "a")]
    public void Run_Subscribers_RunInOrdinalIdOrderAndNotInLoadOrder(
        string firstLoaded, string secondLoaded, string firstRun, string secondRun)
    {
        var world = new FakeWorld();
        var order = new List<string>();
        var step = world.Build(
            CloseOfDayOne,
            Mod(firstLoaded, (_, _, _) => order.Add(firstLoaded)),
            Mod(secondLoaded, (_, _, _) => order.Add(secondLoaded)));

        step.Run();

        Assert.Equal([firstRun, secondRun], order);
    }

    [Fact]
    public void Run_Subscribers_ReadWhatTheDailyStepLeft()
    {
        var world = new FakeWorld();
        var level = 0;
        var read = 0;
        var daily = new Probe(StepPhase.Daily, Cadence.DayClose, _ => level = 7);
        var step = world.Build(CloseOfDayOne, [daily], Mod("a", (_, _, _) => read = level));

        step.Run();

        Assert.Equal(7, read);
    }

    [Fact]
    public void Run_YearClose_DeliversAnnouncementByAnnouncement()
    {
        var world = new FakeWorld();
        var deliveries = new List<(string, CalendarChange)>();
        var step = world.Build(
            CloseOfYearOne,
            Mod("b", (change, _, _) => deliveries.Add(("b", change))),
            Mod("a", (change, _, _) => deliveries.Add(("a", change))));

        step.Run();

        Assert.Equal(
            [
                ("a", CalendarChange.Day),
                ("b", CalendarChange.Day),
                ("a", CalendarChange.Season),
                ("b", CalendarChange.Season),
                ("a", CalendarChange.Year),
                ("b", CalendarChange.Year),
            ],
            deliveries);
    }

    [Fact]
    public void Run_StepThatClosesNoDay_DeliversNothing()
    {
        var world = new FakeWorld();
        var deliveries = 0;
        var step = world.Build(CloseOfDayOne - 1, Mod("a", (_, _, _) => deliveries++));

        step.Run();

        Assert.Equal(0, deliveries);
    }

    // The queue orders by emitter before sequence (ADR-0003 D4), so each emitter's commands stay together.
    [Fact]
    public void Run_CommandsOfEveryDelivery_ApplyInTheNextStepByEmitterAndDelivery()
    {
        var world = new FakeWorld();
        var step = world.Build(
            CloseOfYearOne,
            Mod("b", (change, _, commands) => commands.Emit(new Note("b", change))),
            Mod("a", (change, _, commands) => commands.Emit(new Note("a", change))));

        step.Run();
        Assert.Empty(world.Journal.Applied);
        step.Run();

        Assert.Equal(
            [
                new Applied("a", CalendarChange.Day, CommandOrigin.Mod, CloseOfYearOne + 1),
                new Applied("a", CalendarChange.Season, CommandOrigin.Mod, CloseOfYearOne + 1),
                new Applied("a", CalendarChange.Year, CommandOrigin.Mod, CloseOfYearOne + 1),
                new Applied("b", CalendarChange.Day, CommandOrigin.Mod, CloseOfYearOne + 1),
                new Applied("b", CalendarChange.Season, CommandOrigin.Mod, CloseOfYearOne + 1),
                new Applied("b", CalendarChange.Year, CommandOrigin.Mod, CloseOfYearOne + 1),
            ],
            world.Journal.Applied);
    }

    [Fact]
    public void Run_SubscriberThatIsNotAMod_EmitsAsSystemInTheNextStep()
    {
        var world = new FakeWorld();
        var step = world.Build(
            CloseOfDayOne,
            Mod("a", (change, _, commands) => commands.Emit(new Note("a", change))),
            GameSystem("roads", (change, _, commands) => commands.Emit(new Note("roads", change))));

        step.Run();
        Assert.Empty(world.Journal.Applied);
        step.Run();

        Assert.Equal(
            [
                new Applied("roads", CalendarChange.Day, CommandOrigin.System, CloseOfDayOne + 1),
                new Applied("a", CalendarChange.Day, CommandOrigin.Mod, CloseOfDayOne + 1),
            ],
            world.Journal.Applied);
    }

    [Fact]
    public void Run_ModThatThrows_IsReportedOnceWithItsId()
    {
        var world = new FakeWorld();
        var failure = new InvalidOperationException("broken");
        var step = world.Build(
            CloseOfDayOne,
            Mod("a", (_, _, _) => throw failure),
            Mod("b", (_, _, _) => { }));

        step.Run();

        Assert.Equal([("a", (Exception)failure)], world.Errors.Reported);
    }

    [Fact]
    public void Run_ModThatThrows_LosesOnlyWhatThatCallSent()
    {
        var world = new FakeWorld();
        var step = world.Build(
            CloseOfYearOne,
            Mod("a", (change, _, commands) =>
            {
                commands.Emit(new Note("a", change));
                if (change == CalendarChange.Season)
                {
                    throw new InvalidOperationException("broken");
                }
            }),
            Mod("b", (change, _, commands) => commands.Emit(new Note("b", change))));

        step.Run();
        step.Run();

        Assert.Equal(
            [
                ("a", CalendarChange.Day),
                ("a", CalendarChange.Year),
                ("b", CalendarChange.Day),
                ("b", CalendarChange.Season),
                ("b", CalendarChange.Year),
            ],
            world.Journal.Applied.ConvertAll(applied => (applied.Emitter, applied.Change)));
    }

    // A failing system is a defect of the game, as a failing process is.
    [Fact]
    public void Run_SystemSubscriberThatThrows_PropagatesTheDefect()
    {
        var world = new FakeWorld();
        var step = world.Build(
            CloseOfDayOne, GameSystem("roads", (_, _, _) => throw new InvalidOperationException("broken")));

        Assert.Throws<InvalidOperationException>(step.Run);
        Assert.Empty(world.Errors.Reported);
    }

    [Fact]
    public void Constructor_PlayerSubscriber_Throws()
    {
        var world = new FakeWorld();
        var player = new FakeSubscriber("a", CommandOrigin.Player, (_, _, _) => { });

        Assert.Throws<ArgumentException>(() => world.Build(CloseOfDayOne, player));
    }

    [Fact]
    public void Constructor_SameSubscriberTwice_Throws()
    {
        var world = new FakeWorld();

        Assert.Throws<InvalidOperationException>(
            () => world.Build(CloseOfDayOne, Mod("a", (_, _, _) => { }), Mod("a", (_, _, _) => { })));
    }

    private static FakeSubscriber Mod(string id, Action<CalendarChange, StepContext, ICommandSink> body) =>
        new(id, CommandOrigin.Mod, body);

    private static FakeSubscriber GameSystem(string id, Action<CalendarChange, StepContext, ICommandSink> body) =>
        new(id, CommandOrigin.System, body);

    private sealed class FakeSubscriber(
        string id, CommandOrigin origin, Action<CalendarChange, StepContext, ICommandSink> body) : IStepSubscriber
    {
        public string Id => id;

        public CommandOrigin Origin => origin;

        public void OnAnnouncement(CalendarChange change, in StepContext context, ICommandSink commands) =>
            body(change, context, commands);
    }

    private sealed class Probe(StepPhase phase, Cadence cadence, Action<StepContext> body) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } = new("probe.daily", phase, cadence, [], []);

        public void Run(in StepContext context) => body(context);
    }

    private sealed class FakeOwner;

    private readonly record struct Note(string Emitter, CalendarChange Change) : ICommand<FakeOwner>;

    private readonly record struct Applied(string Emitter, CalendarChange Change, CommandOrigin Origin, long Step);

    private sealed class Journal : ICommandHandler<Note>
    {
        public List<Applied> Applied { get; } = [];

        public CommandResult Validate(in Note command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Note command, in CommandContext context)
        {
            Applied.Add(new Applied(command.Emitter, command.Change, context.Key.Origin, context.Key.Step));
            return 0;
        }
    }

    private sealed class ErrorSink : ISubscriberErrorSink
    {
        public List<(string, Exception)> Reported { get; } = [];

        public void Report(string subscriberId, Exception failure) => Reported.Add((subscriberId, failure));
    }

    private sealed class FakeWorld
    {
        private readonly CommandTypeRegistry _types = new();
        private readonly CommandQueue _queue;

        public FakeWorld()
        {
            _types.Register<Note, FakeOwner>(
                new CommandDeclaration(
                    "journal.note", 1, ApplyStage.General, [CommandOrigin.System, CommandOrigin.Mod]),
                (in Note _) => null);
            _types.Close();
            _queue = new CommandQueue(_types, new EmitterTable(["roads"], ["a", "b", "Z"]));
            _queue.RegisterHandler<Note>(Journal);
        }

        public Journal Journal { get; } = new();

        public ErrorSink Errors { get; } = new();

        public SimulationStep Build(long closingStep, params FakeSubscriber[] subscribers) =>
            Build(closingStep, [], subscribers);

        /// <summary>A game whose next step is <paramref name="nextStep"/>.</summary>
        public SimulationStep Build(long nextStep, IStepProcess[] processes, params FakeSubscriber[] subscribers)
        {
            var phase = new SubscriberPhase(_queue, _types, subscribers, Errors);
            var time = new WorldTimeParameters(StepSeconds, 2_400, DaysPerSeason, 0);
            return new SimulationStep(time, _queue, [.. processes, phase]) { StepCount = nextStep - 1 };
        }
    }
}
