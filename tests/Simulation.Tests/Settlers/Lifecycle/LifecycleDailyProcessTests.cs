using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class LifecycleDailyProcessTests
{
    private const ulong Seed = 20_261_212;
    private const int StartSecondOfDay = 21_600;
    private const int StepsPerDay = 1_440;
    private const long FirstDayClose = 1_080;
    private const long SecondDayClose = FirstDayClose + StepsPerDay;

    // Yearly rates that make every roll certain: 60 on a whole day, 80 on the first one of three quarters.
    private const long CertainOnAWholeDay = 60;
    private const long CertainOnTheFirstDay = 80;

    private static readonly Calendar Calendar = new(worldStepSeconds: 60, daysPerSeason: 15, StartSecondOfDay);

    [Fact]
    public void Descriptor_IsThatOfLifecycleDaily()
    {
        var chain = new World(CertainOnAWholeDay, gestationDays: 274).Chain(new RecordingSink());

        Assert.Equal(LifecycleDailyProcess.Descriptor, chain.Descriptor);
    }

    [Fact]
    public void Run_GivesTheFourPartsTheStepsFinished()
    {
        var world = new World(CertainOnAWholeDay, gestationDays: 274);
        var (mother, father) = world.Couple();
        var (due, dueFather) = world.Couple();
        world.Pregnancies.Start(due, new Pregnancy(dueFather, new Ratio(0, 1)));
        var sink = new RecordingSink();

        // A step number that no part may read: only the steps finished count.
        world.Chain(sink).Run(Context(step: SecondDayClose + StepsPerDay, completedSteps: SecondDayClose));

        var counter = NaturalDays.At(Calendar, SecondDayClose);
        Assert.Equal([new GiveBirthCommand(dueFather, due, counter)], sink.Births);
        Assert.True(world.Pregnancies.TryGet(mother, out var pregnancy));
        Assert.Equal(new Pregnancy(father, RatioMath.Add(counter, new Ratio(274, 1))), pregnancy);
    }

    [Fact]
    public void Run_ADayCloseWithRiskACoupleAndATermPregnancy_ChainsDeathsPairsConceptionsAndBirths()
    {
        var world = new World(CertainOnAWholeDay, gestationDays: 0);
        var (doomedMother, widower) = world.Couple();
        world.Pregnancies.Start(doomedMother, new Pregnancy(widower, new Ratio(0, 1)));
        var woman = world.Add(Sex.Female);
        var man = world.Add(Sex.Male);
        var doomedMan = world.Add(Sex.Male);
        var (termMother, termFather) = world.Couple();
        world.Pregnancies.Start(termMother, new Pregnancy(termFather, new Ratio(0, 1)));
        var (notPregnant, doomedFather) = world.Couple();
        world.Doom(doomedMother, doomedMan, doomedFather);

        var pairedWhenSent = new List<bool>();
        var sink = new RecordingSink(() => pairedWhenSent.Add(world.PartnerOf(woman) != default));
        world.Chain(sink).Run(Context(SecondDayClose, SecondDayClose));

        var counter = NaturalDays.At(Calendar, SecondDayClose);
        Assert.Equal(
            [
                Die(doomedMother), Die(doomedMan), Die(doomedFather),
                new GiveBirthCommand(man, woman, counter),
                new GiveBirthCommand(termFather, termMother, counter),
            ],
            sink.Sent);
        Assert.Equal([false, false, false, true, true], pairedWhenSent);
        Assert.Equal(man, world.PartnerOf(woman));
        Assert.Equal(default, world.PartnerOf(doomedMan));
        Assert.False(world.Pregnancies.IsPregnant(doomedMother));
        Assert.False(world.Pregnancies.IsPregnant(notPregnant));
    }

    // CA-MON026-1 and CA-MON026-2: needs has already sent their deaths, in this same step.
    [Fact]
    public void Run_WithSettlersAlreadyDying_RollsNoDeathForThemAndKeepsThemOutOfPairsAndConceptions()
    {
        var world = new World(CertainOnAWholeDay, gestationDays: 274);
        var (wife, dyingHusband) = world.Couple();
        var woman = world.Add(Sex.Female);
        var dyingMan = world.Add(Sex.Male);
        world.Doom(dyingHusband, dyingMan);
        var sink = new RecordingSink();

        world.Chain(sink, id => id == dyingHusband || id == dyingMan)
            .Run(Context(SecondDayClose, SecondDayClose));

        Assert.Empty(sink.Sent);
        Assert.Equal(default, world.PartnerOf(woman));
        Assert.False(world.Pregnancies.IsPregnant(wife));
    }

    [Fact]
    public void Run_TheFirstPartialDay_CountsOnlyItsPart()
    {
        var world = new World(CertainOnTheFirstDay, gestationDays: 0);
        var (mother, father) = world.Couple();
        var doomed = world.Add(Sex.Female);
        world.Doom(doomed);
        var sink = new RecordingSink();

        world.Chain(sink).Run(Context(FirstDayClose, FirstDayClose));

        // Three quarters of a day of 6.0875 natural days.
        var counter = new Ratio(1_461, 320);
        Assert.Equal([Die(doomed), new GiveBirthCommand(father, mother, counter)], sink.Sent);
        Assert.Equal(
            SettlerAge.YearsAt(counter, World.Birth),
            new SettlerAges(world.Settlers, Calendar, () => FirstDayClose).AgeYearsOf(mother));
    }

    // needs.shelter reads it in the same step (story montaje-008b).
    [Fact]
    public void Drawn_AfterADayClose_HoldsThoseDrawnToDie()
    {
        var world = new World(CertainOnAWholeDay, gestationDays: 274);
        world.Add(Sex.Female);
        var doomed = world.Add(Sex.Female);
        world.Doom(doomed);
        var deaths = world.Deaths();
        Assert.Empty(deaths.Drawn);

        deaths.Run(SecondDayClose, new RecordingSink());

        Assert.Equal([doomed], deaths.Drawn);
    }

    [Fact]
    public void Schedule_WithAttributesDaily_RunsItBeforeLifecycle()
    {
        var order = new List<string>();
        var world = new World(CertainOnTheFirstDay, gestationDays: 274);
        var doomed = world.Add(Sex.Female);
        world.Doom(doomed);
        var sink = new RecordingSink(() => order.Add("lifecycle.daily"));
        var step = new SimulationStep(
            Time(), Queue(world), [world.Chain(sink), new Attributes(() => order.Add("attributes.daily"))]);

        for (var i = 0; i < FirstDayClose; i++)
        {
            step.Run();
        }

        Assert.Equal(["attributes.daily", "lifecycle.daily"], order);
    }

    [Fact]
    public void ThirtyDays_WithTheSamePeopleEnteredInAnotherOrder_GiveTheSameHash()
    {
        var first = PlayThirtyDays(reversed: false);
        var second = PlayThirtyDays(reversed: true);

        Assert.Equal(first.Hash, second.Hash);
        Assert.InRange(first.Deaths, 1, 11);
        Assert.NotEqual(0, first.Births);
    }

    // Ids are given in the order settlers are added, so what can be entered in another order is what hangs from
    // them: the pairs, the pregnancies, the risks and the processes of the step.
    private static (ulong Hash, int Deaths, int Births) PlayThirtyDays(bool reversed)
    {
        var world = new World(rate: 6, gestationDays: 30, extraRisk: 1);
        var settlers = Enumerable.Range(0, 12).Select(i => world.Add(i % 2 == 0 ? Sex.Female : Sex.Male)).ToList();
        var entries = new List<Action>
        {
            () => world.Join(settlers[0], settlers[1]),
            () => world.Join(settlers[2], settlers[3]),
            () => world.Pregnancies.Start(settlers[0], new Pregnancy(settlers[1], new Ratio(20, 1))),
            () => world.Pregnancies.Start(settlers[2], new Pregnancy(settlers[3], new Ratio(40, 1))),
            () => world.Doom(settlers[4]),
            () => world.Doom(settlers[5]),
        };
        if (reversed)
        {
            entries.Reverse();
        }

        entries.ForEach(entry => entry());
        var births = new BirthCounter();
        var queue = Queue(world, births);
        IStepProcess[] processes =
            [new Attributes(() => { }), world.Chain(queue.SinkForSystem(World.Lifecycle))];
        if (reversed)
        {
            Array.Reverse(processes);
        }

        var step = new SimulationStep(Time(), queue, processes);
        for (var i = 0L; i < FirstDayClose + (29 * StepsPerDay) + 1; i++)
        {
            step.Run();
        }

        var hash = new StateHasher([world.Settlers, world.Pregnancies]).Compute().Total;
        return (hash, world.Settlers.Count - world.Settlers.AliveCount, births.Count);
    }

    private static WorldTimeParameters Time() => new(60, 50, 15, StartSecondOfDay);

    private static CommandQueue Queue(World world, ICommandHandler<GiveBirthCommand>? births = null)
    {
        var types = new CommandTypeRegistry();
        types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
        types.Register<GiveBirthCommand, SettlerTable>(GiveBirthCommand.Declaration, GiveBirthCommand.CheckShape);
        var queue = new CommandQueue(types, new EmitterTable([World.Lifecycle], []));
        queue.RegisterHandler(new DieHandler(world.Settlers, Calendar, new NoDeathEvents()));
        queue.RegisterHandler(births ?? new BirthCounter());
        return queue;
    }

    private static StepContext Context(long step, long completedSteps) =>
        new(step, 60, default, default, completedSteps, default, ClosesDay: true);

    private static DieCommand Die(SettlerId settler) =>
        new(settler, DeathCauses.CodeOf(DeathCauses.NaturalCauses));

    private sealed class Attributes(Action run) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("attributes.daily", StepPhase.Daily, Cadence.DayClose, [], []);

        public void Run(in StepContext context) => run();
    }

    private sealed class NoDeathEvents : IDeathEvents
    {
        public void SettlerDied(SettlerId settler)
        {
        }
    }

    // Stands for the handler of the root: it only counts, so no child is added.
    private sealed class BirthCounter : ICommandHandler<GiveBirthCommand>
    {
        public int Count { get; private set; }

        public CommandResult Validate(in GiveBirthCommand command, in CommandContext context) =>
            new(IsValid: true, ReasonCode.None);

        public long Apply(in GiveBirthCommand command, in CommandContext context)
        {
            Count++;
            return 0;
        }
    }

    private sealed class RecordingSink(Action? onEmit = null) : ICommandSink
    {
        public List<object> Sent { get; } = [];

        public IEnumerable<GiveBirthCommand> Births => Sent.OfType<GiveBirthCommand>();

        public CommandTicket Emit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            Sent.Add(command);
            onEmit?.Invoke();
            return default;
        }
    }

    private sealed class World : IHealthInputs, IHomeCapacity
    {
        public const string Lifecycle = "settlers.lifecycle";

        // Born 25 natural years (1,461 / 4 days each) before the start of the game.
        public static readonly Ratio Birth = new(-1_461 * 25, 4);

        private readonly HashSet<SettlerId> _doomed = [];
        private readonly LifecycleDefinition _definition;
        private readonly long _risk;

        public World(long rate, long gestationDays, long? extraRisk = null)
        {
            _risk = extraRisk is null ? rate : CertainOnAWholeDay;
            _definition = new LifecycleDefinition(
                [], new Ratio(14, 1), new Ratio(17, 1),
                [new AgePoint(new Ratio(0, 1), new Ratio(0, 1))],
                new HealthRisk(new Ratio(50, 1), new Ratio(1, 1), new Ratio(1, 2), new Ratio(2, 1)),
                new Ratio(1, 1),
                new PairRules(new Ratio(rate, 1), new Ratio(16, 1), new Ratio(10, 1), new Ratio(1, 1)),
                new ConceptionRules(new Ratio(rate, 1), new Ratio(gestationDays, 1), new Ratio(1, 2)),
                Fertility(), Fertility(), new Ratio(1, 2), null!, null!, MortalityFreeUntilAgeYears: default);
        }

        public SettlerTable Settlers { get; } = new();

        public PregnancyTable Pregnancies { get; } = new();

        public SettlerId Add(Sex sex) => Settlers.Add(new NewSettler(
            sex, Orientation.Heterosexual, new NameRef(NameList.Neutral, 0), Birth));

        public (SettlerId Woman, SettlerId Man) Couple()
        {
            var (woman, man) = (Add(Sex.Female), Add(Sex.Male));
            Join(woman, man);
            return (woman, man);
        }

        public void Join(SettlerId one, SettlerId other)
        {
            Settlers.SetPartner(one, other);
            Settlers.SetPartner(other, one);
        }

        public void Doom(params SettlerId[] settlers) => _doomed.UnionWith(settlers);

        public SettlerId PartnerOf(SettlerId settler) => Settlers.Get(settler).Partner;

        public LifecycleDailyProcess Deaths()
        {
            var random = new KeyedRandom(new WorldSeed(Seed));
            var purposes = RollPurposeRegistry.Validate([DailyDeathRoll.PurposeId]);
            return new LifecycleDailyProcess(
                Settlers, Calendar, new DeathRisk(_definition, this), new DailyDeathRoll(random, purposes));
        }

        public LifecycleDailyChain Chain(ICommandSink commands, Func<SettlerId, bool>? dying = null)
        {
            var random = new KeyedRandom(new WorldSeed(Seed));
            var purposes = RollPurposeRegistry.Validate(
                [DailyDeathRoll.PurposeId, PartnerRoll.PurposeId, PartnerRoll.PickPurposeId, ConceptionRoll.PurposeId]);
            return new LifecycleDailyChain(
                new LifecycleDailyProcess(
                    Settlers, Calendar, new DeathRisk(_definition, this), new DailyDeathRoll(random, purposes))
                {
                    IsAlreadyDying = dying ?? (static _ => false),
                },
                new PartnerFormation(Settlers, Calendar, _definition.Pairs, new PartnerRoll(random, purposes)),
                new ConceptionStep(
                    Settlers,
                    Pregnancies,
                    Calendar,
                    _definition,
                    new ConceptionConditions(Pregnancies, _definition.Conception, this, this),
                    new ConceptionRoll(random, purposes)),
                new BirthEmitter(Settlers, Pregnancies, Calendar),
                commands);
        }

        public Ratio EffectiveHealth(SettlerId settler) => new(50, 1);

        public Ratio ExtraYearlyRisk(SettlerId settler) => new(_doomed.Contains(settler) ? _risk : 0, 1);

        public bool IsInDeprivation(SettlerId settler) => false;

        public int FreePlacesAtHome(SettlerId settler) => 1;

        // Full fertility through all the ages of these tests.
        private static List<AgePoint> Fertility() =>
        [
            new(new Ratio(0, 1), new Ratio(1, 1)),
            new(new Ratio(100, 1), new Ratio(1, 1)),
        ];
    }
}
