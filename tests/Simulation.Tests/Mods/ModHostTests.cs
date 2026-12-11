using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Mods;

public class ModHostTests
{
    private const int StepSeconds = 60;
    private const int MaxStepsPerSecond = 2_400;
    private const int DaysPerSeason = 15;
    private const int StepsPerDay = 1_440;

    // Games of these tests start at midnight, so day 1 is a whole day.
    private const long CloseOfDayOne = StepsPerDay;
    private const long CloseOfYearOne = 4L * DaysPerSeason * StepsPerDay;

    private static readonly Announcement[] AllKinds =
        [Announcement.Step, Announcement.DayClosed, Announcement.SeasonClosed, Announcement.YearClosed];

    // CA-B023-1: "b" before "a" on delivery, "a" before "b" on every call.
    [Theory]
    [InlineData("b", "a", "a", "b")]
    [InlineData("a", "b", "a", "b")]
    [InlineData("a", "Z", "Z", "a")]
    public void Initialize_AndAnnouncements_FollowTheOrdinalIdOrder(
        string firstGiven, string secondGiven, string firstRun, string secondRun)
    {
        var calls = new List<string>();
        var game = new FakeGame(
            CloseOfDayOne - 1,
            Recorder(firstGiven, calls),
            Recorder(secondGiven, calls));

        game.Host.Initialize(game.Step.StepCount);
        game.Step.Run();

        Assert.Equal(
            [
                $"{firstRun} Initialize",
                $"{secondRun} Initialize",
                $"{firstRun} Step",
                $"{secondRun} Step",
                $"{firstRun} DayClosed",
                $"{secondRun} DayClosed",
            ],
            calls);
    }

    // CA-B023-1 and determinism: the order of delivery does not reach the hash, and two runs agree.
    [Fact]
    public void Run_SameModsInEitherOrder_GiveTheSameHash()
    {
        var first = HashAfterTwoDays(["a", "b"]);
        var again = HashAfterTwoDays(["a", "b"]);
        var reversed = HashAfterTwoDays(["b", "a"]);

        Assert.Equal(first, again);
        Assert.Equal(first, reversed);
        Assert.NotEqual(first, HashAfterTwoDays(["a"]));
    }

    // CA-B023-2: the step that closes the year makes the four announcements, each with its subject.
    [Fact]
    public void Run_StepThatClosesTheYear_DeliversTheFourAnnouncementsInOrder()
    {
        var received = new List<AnnouncementInfo>();
        var game = new FakeGame(
            CloseOfYearOne - 1,
            Mod("a", setup => SubscribeAll(setup, received.Add)));
        game.Host.Initialize(game.Step.StepCount);

        game.Step.Run();

        Assert.Equal(
            [
                new AnnouncementInfo(Announcement.Step, CloseOfYearOne, 0),
                new AnnouncementInfo(Announcement.DayClosed, CloseOfYearOne, 4 * DaysPerSeason),
                new AnnouncementInfo(Announcement.SeasonClosed, CloseOfYearOne, 3),
                new AnnouncementInfo(Announcement.YearClosed, CloseOfYearOne, 1),
            ],
            received);
    }

    [Fact]
    public void Run_StepThatClosesNoDay_AnnouncesOnlyTheStep()
    {
        var received = new List<AnnouncementInfo>();
        var game = new FakeGame(7, Mod("a", setup => SubscribeAll(setup, received.Add)));
        game.Host.Initialize(game.Step.StepCount);

        game.Step.Run();

        Assert.Equal([new AnnouncementInfo(Announcement.Step, 8, 0)], received);
    }

    // CA-B023-2: after the daily steps.
    [Fact]
    public void Run_DayClose_IsDeliveredAfterTheDailySteps()
    {
        var level = 0;
        var read = 0;
        var daily = new Probe("fake.daily", StepPhase.Daily, Cadence.DayClose, () => level = 7);
        var game = new FakeGame(
            CloseOfDayOne - 1,
            [daily],
            Mod("a", setup => setup.Subscribe(Announcement.DayClosed, _ => read = level)));
        game.Host.Initialize(game.Step.StepCount);

        game.Step.Run();

        Assert.Equal(7, read);
    }

    [Fact]
    public void Run_TwoHandlersOfOneMod_RunInTheOrderTheySubscribed()
    {
        var calls = new List<int>();
        var game = new FakeGame(0, Mod("a", setup =>
        {
            setup.Subscribe(Announcement.Step, _ => calls.Add(1));
            setup.Subscribe(Announcement.Step, _ => calls.Add(2));
        }));
        game.Host.Initialize(0);

        game.Step.Run();

        Assert.Equal([1, 2], calls);
    }

    // CA-B023-3: during the call and as a mod sees it; the date is the one the step started with.
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(CloseOfDayOne - 1, CloseOfDayOne, 1)]
    [InlineData(CloseOfDayOne, CloseOfDayOne + 1, 2)]
    [InlineData(CloseOfYearOne, CloseOfYearOne + 1, (4 * DaysPerSeason) + 1)]
    public void Time_DuringAnAnnouncement_GivesStepDayAndParameters(long completedSteps, long step, long day)
    {
        var read = new List<(long, long, int, int)>();
        IModContext? context = null;
        var game = new FakeGame(completedSteps, Mod("a", setup =>
        {
            context = setup.Context;
            setup.Subscribe(Announcement.Step, _ => read.Add(ReadTime(context.Time)));
        }));
        game.Host.Initialize(completedSteps);

        game.Step.Run();

        Assert.Equal([(step, day, StepSeconds, MaxStepsPerSecond)], read);
    }

    [Fact]
    public void Time_DuringInitialize_GivesTheStepOfTheGame()
    {
        (long, long, int, int) read = default;
        var game = new FakeGame(CloseOfDayOne, Mod("a", setup => read = ReadTime(setup.Context.Time)));

        game.Host.Initialize(CloseOfDayOne);

        Assert.Equal((CloseOfDayOne, 2L, StepSeconds, MaxStepsPerSecond), read);
    }

    // CA-B023-4: every service of the context, outside a call of the host.
    [Fact]
    public void Services_UsedOutsideACall_Throw()
    {
        IModContext? context = null;
        var purpose = default(ModRollPurpose);
        var game = new FakeGame(0, Mod("a", setup =>
        {
            context = setup.Context;
            purpose = setup.RegisterRollPurpose("luck");
        }));
        game.Host.Initialize(0);

        Assert.Throws<InvalidOperationException>(() => context!.Time.CurrentStep);
        Assert.Throws<InvalidOperationException>(() => context!.Time.Day);
        Assert.Throws<InvalidOperationException>(() => context!.Time.WorldStepSeconds);
        Assert.Throws<InvalidOperationException>(() => context!.Time.MaxStepsPerSecond);
        Assert.Throws<InvalidOperationException>(() => context!.Results.TryGet(default, out _));
        Assert.Throws<InvalidOperationException>(() => context!.Random.Bits(purpose));
        Assert.Throws<InvalidOperationException>(() => context!.Random.Below(purpose, 6));
        Assert.Throws<InvalidOperationException>(() => context!.Random.Chance(purpose, 1, 2));
    }

    // CA-B023-4: a context kept by one mod does not work during the calls of another.
    [Fact]
    public void Services_OfAnotherMod_ThrowDuringThisModsCall()
    {
        IModContext? first = null;
        Exception? failure = null;
        var game = new FakeGame(
            0,
            Mod("a", setup => first = setup.Context),
            Mod("b", _ => failure = Record.Exception(() => first!.Time.CurrentStep)));

        game.Host.Initialize(0);

        Assert.IsType<InvalidOperationException>(failure);
    }

    [Fact]
    public void Setup_UsedAfterInitialize_Throws()
    {
        IModSetup? kept = null;
        Exception? subscribing = null;
        Exception? registering = null;
        var game = new FakeGame(0, Mod("a", setup =>
        {
            kept = setup;
            setup.Subscribe(Announcement.Step, _ =>
            {
                subscribing = Record.Exception(() => kept.Subscribe(Announcement.Step, _ => { }));
                registering = Record.Exception(() => kept.RegisterRollPurpose("late"));
            });
        }));
        game.Host.Initialize(0);

        game.Step.Run();

        Assert.IsType<InvalidOperationException>(subscribing);
        Assert.IsType<InvalidOperationException>(registering);
    }

    [Fact]
    public void Subscribe_AValueThatIsNotAnAnnouncement_Throws()
    {
        var game = new FakeGame(0, Mod("a", setup => setup.Subscribe((Announcement)99, _ => { })));

        var failure = Assert.Throws<ModStartException>(() => game.Host.Initialize(0));

        Assert.IsType<ArgumentOutOfRangeException>(failure.InnerException);
    }

    [Fact]
    public void Random_OfARegisteredPurpose_IsTheKeyedRandomOfTheGame()
    {
        ulong rolled = 0;
        IModContext? context = null;
        var purpose = default(ModRollPurpose);
        var game = new FakeGame(0, Mod("a", setup =>
        {
            context = setup.Context;
            Assert.Equal("a", setup.ModId);
            purpose = setup.RegisterRollPurpose("luck");
            setup.Subscribe(Announcement.Step, _ => rolled = context.Random.Bits(purpose, 4));
        }));
        game.Host.Initialize(0);

        game.Step.Run();

        var expected = new KeyedRandom(WorldSeed.FromText(FakeGame.Seed))
            .Bits(new RollKey(new RollPurpose(StableHash.OfText("mod:a/luck")), 4, 0, 0), 0);
        Assert.Equal(expected, rolled);
    }

    // One registry per game: a second game in the same process registers the same purposes.
    [Fact]
    public void Initialize_ASecondGameWithTheSameMods_DoesNotCollideWithTheFirst()
    {
        var mod = Mod("a", setup => setup.RegisterRollPurpose("luck"));
        new FakeGame(0, mod).Host.Initialize(0);
        var second = new FakeGame(0, mod).Host;

        Assert.Null(Record.Exception(() => second.Initialize(0)));
    }

    [Fact]
    public void Initialize_Twice_Throws()
    {
        var game = new FakeGame(0, Mod("a", _ => { }));
        game.Host.Initialize(0);

        Assert.Throws<InvalidOperationException>(() => game.Host.Initialize(0));
    }

    [Fact]
    public void Run_BeforeInitialize_Throws()
    {
        var game = new FakeGame(0, Mod("a", _ => { }));

        Assert.Throws<InvalidOperationException>(game.Step.Run);
    }

    [Fact]
    public void Constructor_AModListedTwice_Throws() =>
        Assert.Throws<InvalidOperationException>(() => new FakeGame(0, Mod("a", _ => { }), Mod("a", _ => { })));

    [Fact]
    public void Run_CommandsOfAnnouncements_ApplyAsTheModInTheNextStep()
    {
        FakeGame? game = null;
        var tickets = new List<ModCommandTicket>();
        var results = new List<ModCommandResult>();
        IModContext? context = null;
        game = new FakeGame(0, Mod("a", setup =>
        {
            context = setup.Context;
            setup.Subscribe(Announcement.Step, _ =>
            {
                if (tickets.Count > 0 && context.Results.TryGet(tickets[^1], out var result))
                {
                    results.Add(result);
                }

                tickets.Add(game!.Host.BridgeOf("a").Emit(new Order(25)));
            });
        }));
        game.Host.Initialize(0);

        game.Step.Run();
        Assert.Equal(0, game.System.Total);
        game.Step.Run();

        Assert.Equal(25, game.System.Total);
        Assert.Equal([new ModCommandResult(true, string.Empty, 25)], results);
    }

    [Fact]
    public void Descriptor_RunsEveryStepInPhaseFour()
    {
        var descriptor = new FakeGame(0, Mod("a", _ => { })).Host.Descriptor;

        Assert.Equal((StepPhase.Subscribers, Cadence.EveryStep), (descriptor.Phase, descriptor.Cadence));
    }

    private static ulong HashAfterTwoDays(string[] modIds)
    {
        FakeGame? game = null;
        var mods = modIds.Select(id => Mod(id, setup =>
        {
            var context = setup.Context;
            var purpose = setup.RegisterRollPurpose("luck");
            setup.Subscribe(Announcement.DayClosed, info => game!.Host.BridgeOf(id).Emit(
                new Order((long)context.Random.Below(purpose, 1_000, (ulong)info.Subject))));
        })).ToArray();
        game = new FakeGame(0, mods);
        game.Host.Initialize(0);

        for (var step = 0; step <= 2 * StepsPerDay; step++)
        {
            game.Step.Run();
        }

        return game.World.ComputeHash().Total;
    }

    private static (long, long, int, int) ReadTime(ITimeReader time) =>
        (time.CurrentStep, time.Day, time.WorldStepSeconds, time.MaxStepsPerSecond);

    private static void SubscribeAll(IModSetup setup, Action<AnnouncementInfo> handler)
    {
        foreach (var kind in AllKinds)
        {
            setup.Subscribe(kind, handler);
        }
    }

    private static LoadedMod Mod(string id, Action<IModSetup> initialize) => new(id, "1.0.0", new FakeMod(initialize));

    private static LoadedMod Recorder(string id, List<string> calls) => Mod(id, setup =>
    {
        calls.Add($"{id} Initialize");
        SubscribeAll(setup, info => calls.Add($"{id} {info.Kind}"));
    });

    private sealed class FakeMod(Action<IModSetup> initialize) : IMod
    {
        public void Initialize(IModSetup setup) => initialize(setup);
    }

    private sealed class Probe(string id, StepPhase phase, Cadence cadence, Action body) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } = new(id, phase, cadence, [], []);

        public void Run(in StepContext context) => body();
    }

    internal sealed class FakeOwner;

    internal readonly record struct Order(long Value) : ICommand<FakeOwner>;

    private sealed class OrderCodec : ICommandCodec<Order>
    {
        public void Write(in Order command, ICanonicalWriter writer) => writer.Write(command.Value);

        public Order Read(ICanonicalReader reader, int version) => new(reader.ReadInt64());
    }

    // Keeps a total that depends on the order of the commands, so that the hash sees it.
    internal sealed class FakeSystem : ISavableState, ICommandHandler<Order>
    {
        public long Total { get; private set; }

        public string SystemId => "fake.system";

        public int StateVersion => 1;

        public void WriteState(ICanonicalWriter writer) => writer.Write(Total);

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Copy(Total);

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
            Total = reader.ReadInt64();

        public void RebuildDerived(ILoadContext context)
        {
        }

        private sealed class Copy(long total) : ISaveSnapshot
        {
            public void WriteState(ICanonicalWriter writer) => writer.Write(total);
        }

        public CommandResult Validate(in Order command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Order command, in CommandContext context)
        {
            Total = (Total * 31) + command.Value;
            return command.Value;
        }
    }

    internal sealed class FakeFailures : IModFailureSink
    {
        public List<(string Mod, long Day)> Received { get; } = [];

        public void ModFailed(string modId, long day) => Received.Add((modId, day));
    }

    internal sealed class FakeGame
    {
        public const string Seed = "mod host";

        public FakeGame(long completedSteps, params LoadedMod[] mods)
            : this(completedSteps, [], mods)
        {
        }

        public FakeGame(long completedSteps, IStepProcess[] processes, params LoadedMod[] mods)
        {
            var types = new CommandTypeRegistry(StepSeconds);
            types.Register<Order, FakeOwner>(
                new CommandDeclaration("test.order", 1, ApplyStage.General, [CommandOrigin.Mod]),
                (in Order _) => null);
            types.Close();
            var queue = new CommandQueue(
                types,
                new EmitterTable([], mods.Select(mod => mod.Id).Distinct(StringComparer.Ordinal)));
            queue.RegisterHandler(System);
            var codecs = new CommandCodecs(types);
            codecs.Add(new OrderCodec());
            var time = new WorldTimeParameters(StepSeconds, MaxStepsPerSecond, DaysPerSeason, 0);

            Host = new ModHost(
                new ModHostGame(
                    queue,
                    types,
                    new KeyedRandom(WorldSeed.FromText(Seed)),
                    [GameRollPurposes.Founder],
                    time,
                    new Dictionary<ReasonCode, string>(),
                    Failures),
                mods);
            Step = new SimulationStep(time, queue, [.. processes, Host]) { StepCount = completedSteps };
            World = new SimulationWorld(Step, codecs, [System]);
            _codecs = codecs;
        }

        private readonly CommandCodecs _codecs;

        /// <summary>The world with the sections of the mods; only once they are initialised.</summary>
        public SimulationWorld WorldWithMods() => new(Step, _codecs, [System, .. Host.SaveSections]);

        public ModHost Host { get; }

        public FakeFailures Failures { get; } = new();

        public SimulationStep Step { get; }

        public SimulationWorld World { get; }

        public FakeSystem System { get; } = new();
    }
}
