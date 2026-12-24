using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary><c>needs.step</c> as the loop runs it (story montaje-008a), with the values of data/.</summary>
public sealed class NeedsStepProcessTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int Warmth = 3;
    private const int StepSeconds = 60;
    private const int StartSecondOfDay = 21_600;
    private const int Noon = 43_200;
    private const int TenOClock = 36_000;
    private const int TenAtNight = 79_200;

    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly NeedsRules Data =
        new(Needs, Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName));

    private static readonly Ratio Full = new(100, 1);

    [Fact]
    public void Descriptor_IsAPerStepProcessAfterWorkAssign()
    {
        var descriptor = new Colony(1).Process.Descriptor;

        Assert.Equal(
            new ProcessDescriptor("needs.step", StepPhase.PerStep, Cadence.EveryStep, ["work.assign"], []),
            descriptor);
    }

    [Fact]
    public void Schedule_WithWorkAssign_RunsItBeforeTheNeeds()
    {
        var colony = new Colony(1);
        var waterWhenAssigning = new List<Ratio>();
        var work = new Work(() => waterWhenAssigning.Add(colony.Level(1, Water)));
        var step = colony.Loop(colony.Process, work);

        step.Run();
        step.Run();

        Assert.Equal([Full, Worn(Full, 4)], waterWhenAssigning);
    }

    [Fact]
    public void Run_OneStep_WearsEveryLivingSettlerOnce()
    {
        var colony = new Colony(3);

        colony.Run(Noon);

        foreach (var id in Enumerable.Range(1, 3))
        {
            Assert.Equal(Worn(Full, 4), colony.Level(id, Water));
            Assert.Equal(Worn(Full, 2), colony.Level(id, Food));
            Assert.Equal(Worn(Full, 4), colony.Level(id, Rest));
        }
    }

    // CA-19: whether to go is decided with the level the step starts with, before its wear.
    [Fact]
    public void Run_WithAFoodJustAboveTheServiceThreshold_GoesToEatInTheNextStep()
    {
        var world = new Stocked();
        var colony = new Colony(1, world);
        colony.SetLevel(1, Food, new Ratio(90_001, 1_000));

        colony.Run(Noon);
        Assert.Empty(world.Reserved);
        colony.Run(Noon + StepSeconds);

        Assert.Equal((new SettlerId(1), Food), Assert.Single(world.Reserved).Key);
    }

    [Fact]
    public void Run_OnceTheFoodIsReserved_ServesItAndSendsWhatIsDrunkByTheOthers()
    {
        var world = new Stocked();
        var colony = new Colony(2, world);
        colony.SetLevel(1, Food, new Ratio(50, 1));
        colony.SetLevel(2, Water, new Ratio(50, 1));

        colony.Run(Noon);
        colony.Run(Noon + StepSeconds);

        Assert.Equal(new SettlerId(1), Assert.Single(world.Consumed).Settler);
        Assert.Equal(new SettlerId(2), Assert.Single(world.Withdrawn).Settler);
    }

    // CA-17: at the camp the rest comes back at 0.6 of 12.5 points an hour, and it does not wear.
    [Fact]
    public void Run_AsleepAtHome_RecoversTheRestInsteadOfWearingIt()
    {
        var colony = new Colony(1, new Stocked());
        colony.SetLevel(1, Rest, new Ratio(36, 1));

        colony.Run(TenAtNight);

        Assert.Equal(RatioMath.Add(new Ratio(36, 1), new Ratio(1, 8)), colony.Level(1, Rest));
    }

    [Fact]
    public void Run_InTheNightSlotWithoutHavingArrivedHome_WearsTheRest()
    {
        var colony = new Colony(1);
        colony.SetLevel(1, Rest, new Ratio(36, 1));

        colony.Run(TenAtNight);

        Assert.Equal(Worn(new Ratio(36, 1), 4), colony.Level(1, Rest));
    }

    [Fact]
    public void Run_ExhaustedInAWorkSlot_SleepsAtHomeAndRecovers()
    {
        var colony = new Colony(1, new Stocked());
        colony.SetLevel(1, Rest, new Ratio(0, 1));

        colony.Run(TenOClock);

        Assert.Equal(new Ratio(1, 8), colony.Level(1, Rest));
    }

    [Fact]
    public void Run_WithAnUrgentNeedAndNoSource_PublishesThatThereIsNone()
    {
        var colony = new Colony(1);
        colony.SetLevel(1, Water, new Ratio(20, 1));

        colony.Run(Noon);

        Assert.Contains(new NeedAlertKey(NeedAlertKind.OutOfStock, Water), colony.Alerts);
    }

    // CA-H018-3: a mod without sleep has nothing to force, and the game still starts.
    [Fact]
    public void Run_WithoutANeedServedByAnActivity_StepsWithoutAForcedRest()
    {
        var colony = new Colony(1, new Stocked(), data: WithoutSleep());
        colony.SetLevel(1, Rest, new Ratio(0, 1));

        colony.Run(TenOClock);

        Assert.False(colony.Parts.Rest.IsResting(new SettlerId(1)));
        Assert.Equal(new Ratio(0, 1), colony.Level(1, Rest));
    }

    // A save keeps who was resting; a mod that takes sleep away must not leave them held for ever.
    [Fact]
    public void Import_ARestingSettlerIntoDataWithoutSleep_DoesNotHoldIt()
    {
        var resting = new ExhaustedRest(Needs);
        var levels = new Ratio[Needs.Needs.Count];
        resting.Override(new SettlerId(1), default, levels);
        var writer = new CanonicalWriter();
        resting.WriteState(writer);
        var loaded = new ExhaustedRest(WithoutSleep().Needs);

        loaded.Import(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.False(loaded.IsResting(new SettlerId(1)));
    }

    // CA-34: water reaches 0 in step 1,500 and the 72 hours are passed 4,320 steps later.
    [Fact]
    public void WithoutAnySource_TheSettlerDiesOfThirstWhenTheHoursSay()
    {
        var colony = new Colony(1);
        var step = colony.Loop(colony.Process, new Work(() => { }));

        Repeat(step, 5_820);
        Assert.True(colony.Settlers.IsAlive(new SettlerId(1)));
        Assert.Equal(new Ratio(0, 1), colony.Level(1, Water));
        step.Run();

        var settler = colony.Settlers.Get(new SettlerId(1));
        Assert.Equal(LifecycleState.Deceased, settler.State);
        Assert.Equal(DeathCauses.CodeOf(DeathCauses.WaterDeprivation), settler.Death.CauseCode);
    }

    // TD-285: the dead keep their levels, frozen, and nothing else.
    [Fact]
    public void AfterADeath_NoPieceStepsItOrKeepsAnythingOfIt()
    {
        var colony = new Colony(1);
        colony.SetLevel(1, Water, new Ratio(0, 1));
        var step = colony.Loop(colony.Process, new Work(() => { }));
        step.Run();
        var levels = Enumerable.Range(0, 4).Select(need => colony.Level(1, need)).ToArray();

        colony.Die(1);
        step.Run();
        step.Run();

        Assert.Equal(levels, Enumerable.Range(0, 4).Select(need => colony.Level(1, need)));
        Assert.Equal(Hash(new Colony(0).Counters()), Hash(colony.Counters()));
    }

    // ADR-0029 D7: the cold at home and the night fire wait for climate and buildings.
    [Fact]
    public void WithoutAColdAtHome_TheWarmthDoesNotWear()
    {
        var colony = new Colony(1);
        var step = colony.Loop(colony.Process, new Work(() => { }));

        Repeat(step, 1_000);

        Assert.Equal(Full, colony.Level(1, Warmth));
        Assert.True(colony.Level(1, Water) < Full);
    }

    [Fact]
    public void AHundredSteps_WithThePeopleEnteredInAnotherOrder_GiveTheSameHash()
    {
        var first = PlayHundredSteps(reversed: false);
        var second = PlayHundredSteps(reversed: true);

        Assert.Equal(first, second);
    }

    // Ids are given in the order settlers are added, so what is entered in another order is what hangs from them.
    private static ulong PlayHundredSteps(bool reversed)
    {
        var world = new Stocked();
        var colony = new Colony(10, world, reversed);
        foreach (var id in Enumerable.Range(1, 10))
        {
            colony.SetLevel(id, Water, new Ratio(25 + (id * 7), 1));
            colony.SetLevel(id, Food, new Ratio(95 - (id * 7), 1));
        }

        IStepProcess[] processes = [new Work(() => { }), colony.Process];
        if (reversed)
        {
            Array.Reverse(processes);
        }

        Repeat(colony.Loop(processes), 100);

        Assert.NotEmpty(world.Consumed);
        return Hash([colony.State, colony.Parts.Levels]);
    }

    private static NeedsRules WithoutSleep() => Data with
    {
        Needs = Needs with
        {
            Needs = [.. Needs.Needs.Select(need => need.Id == Rest
                ? need with { Source = new NeedSource(NeedSourceKind.None, string.Empty) }
                : need)],
        },
    };

    private static Ratio Worn(Ratio level, long perHour) => RatioMath.Subtract(level, new Ratio(perHour, 60));

    private static void Repeat(SimulationStep step, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            step.Run();
        }
    }

    private static ulong Hash(IHashableState[] states) => new StateHasher(states).Compute().Total;

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private sealed class Work(Action run) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("work.assign", StepPhase.PerStep, Cadence.EveryStep, [], []);

        public void Run(in StepContext context) => run();
    }

    private sealed class NoDecline : IDeclineAges
    {
        public Ratio DeclineStartAgeYears => new(46, 1);

        public Ratio StrongDeclineAgeYears => new(56, 1);
    }

    // Food in a store and water in a cell, both a step away, and everybody is where they head at once.
    private sealed class Stocked : INeedSources, INeedReservations, ISettlerMovement, IWaterSource, IServiceSupply
    {
        private static readonly SupplyPoint[] Wells = [new(10, Water: WaterState.Wet)];
        private static readonly SupplyPoint[] Stores = [new(20, Free: new Ratio(1_000, 1))];

        public Dictionary<(SettlerId, int), StockReservation> Reserved { get; } = [];

        public List<NeedConsumption> Consumed { get; } = [];

        public List<WaterWithdrawal> Withdrawn { get; } = [];

        public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId) => needId switch
        {
            NeedsStepProcessTests.Water => Wells,
            NeedsStepProcessTests.Food => Stores,
            _ => [],
        };

        public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs)
        {
            costMs = sourceId;
            return true;
        }

        public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => [];

        public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs)
        {
            costMs = 0;
            return false;
        }

        public void Reserve(in StockReservation reservation) =>
            Reserved[(reservation.Settler, reservation.NeedId)] = reservation;

        public void Release(SettlerId settler)
        {
        }

        public bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation) =>
            Reserved.TryGetValue((settler, needId), out reservation);

        public void HeadTo(SettlerId settler, Destination destination)
        {
        }

        public bool HasArrived(SettlerId settler, Destination destination) => true;

        public void Withdraw(in WaterWithdrawal withdrawal) => Withdrawn.Add(withdrawal);

        public void Deposit(long cell, long units)
        {
        }

        public void Consume(in NeedConsumption consumption) => Consumed.Add(consumption);
    }

    // Needs wired as the root wires them: absent ports unless a stocked world takes their place.
    private sealed class Colony : INeedAlertSink, IFuelBurnSupply, IServiceSupply
    {
        private const string Emitter = "needs";

        private readonly Calendar _calendar = new(StepSeconds, daysPerSeason: 15, StartSecondOfDay);
        private readonly CommandQueue _queue;
        private readonly ICommandSink _sink;
        private SimulationStep? _step;

        public Colony(int settlers, Stocked? world = null, bool reversed = false, NeedsRules? data = null)
        {
            var needs = (data ?? Data).Needs;
            State = new NeedsSavableState(data ?? Data, rules => Build(rules, world));
            State.StartNewGame();
            foreach (var _ in Enumerable.Range(0, settlers))
            {
                Settlers.Add(new NewSettler(
                    Sex.Female,
                    Orientation.Heterosexual,
                    new NameRef(NameList.Female, 0),
                    new Ratio(-1_461 * 25, 4)));
            }

            var ids = Enumerable.Range(1, settlers).Select(value => new SettlerId(value));
            foreach (var id in reversed ? ids.Reverse() : ids)
            {
                Parts.Levels.Add(id);
            }

            var types = new CommandTypeRegistry();
            types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([Emitter], []));
            var events = new NeedsLifecycleEvents(
                Parts.Levels,
                Parts.Shelter,
                [Parts.Rest, Parts.Decision, Parts.Sources, Parts.Water, Parts.Death, Parts.Alerts]);
            _queue.RegisterHandler(new DieHandler(Settlers, _calendar, events));
            _sink = _queue.SinkForSystem(Emitter);

            var stepHours = new Ratio(1, 60);
            var movement = (ISettlerMovement?)world ?? AbsentSettlerMovement.Instance;
            var wear = new NeedsWear(
                needs,
                new LifeStageResolver(Typed<LifecycleDefinition>(LifecycleBinding.Name), new NoDecline()),
                new SettlerAges(Settlers, _calendar, () => _step?.StepCount ?? 0),
                stepHours);
            var service = new NeedService(needs, new FlowScale(new Ratio(1, 1)), this, stepHours);
            Process = new NeedsStepProcess(
                needs, Settlers, () => State.Parts, new NeedsStepPorts(wear, service, movement, _sink, this));
        }

        public NeedsSavableState State { get; }

        public NeedsParts Parts => State.Parts;

        public SettlerTable Settlers { get; } = new();

        public NeedsStepProcess Process { get; }

        public List<NeedAlertKey> Alerts { get; } = [];

        public Ratio Level(int settler, int need) => Parts.Levels.LevelsOf(new SettlerId(settler))[need];

        public void SetLevel(int settler, int need, Ratio level) =>
            Parts.Levels.LevelsOf(new SettlerId(settler))[need] = level;

        // Everything of needs that counts something of a living settler.
        public IHashableState[] Counters() =>
            [Parts.Rest, Parts.Decision, Parts.Sources, Parts.Water, Parts.Death, Parts.Alerts];

        public SimulationStep Loop(params IStepProcess[] processes) =>
            _step = new SimulationStep(
                new WorldTimeParameters(StepSeconds, 50, 15, StartSecondOfDay), _queue, processes);

        // One step of the process alone, at a second of the day of the test.
        public void Run(int secondOfDay)
        {
            var date = _calendar.DateAt((secondOfDay - StartSecondOfDay) / StepSeconds);
            Process.Run(new StepContext(1, StepSeconds, date, date, 0, default, ClosesDay: false));
        }

        public void Die(int settler) =>
            _sink.Emit(new DieCommand(new SettlerId(settler), DeathCauses.CodeOf(DeathCauses.NaturalCauses)));

        public void Appear(in NeedAlertKey key, ReadOnlySpan<SettlerId> settlers, bool lacksWater) =>
            Alerts.Add(key);

        public void Resolve(in NeedAlertKey key)
        {
        }

        public void Burn(in FuelBurn burn)
        {
        }

        public void Consume(in NeedConsumption consumption)
        {
        }

        private NeedsParts Build(NeedsRules rules, Stocked? world)
        {
            var scale = new FlowScale(new Ratio(1, 1));
            var stepHours = new Ratio(1, 60);
            var water = new WaterExtraction(
                rules.Needs,
                new WaterPorts(
                    (IWaterSource?)world ?? AbsentWaterSource.Instance,
                    AbsentHomeCellSource.Instance,
                    (IServiceSupply?)world ?? this));
            var service = new NeedService(rules.Needs, scale, water, stepHours);
            var burning = new FuelBurning(rules.Needs, scale, this);
            var sources = new SourceSelection(
                rules.Needs,
                new ServiceAmounts(service, burning, scale),
                (INeedSources?)world ?? AbsentNeedSources.Instance,
                (INeedReservations?)world ?? AbsentNeedReservations.Instance);
            var rest = new ExhaustedRest(rules.Needs);
            var movement = (ISettlerMovement?)world ?? AbsentSettlerMovement.Instance;
            var decision = new ServiceDecision(
                rules.Needs, rules.Schedule,
                new ServiceDecisionPorts(service, burning, movement, sources, rest), StepSeconds);
            return new NeedsParts(
                new NeedLevels(rules.Needs), rest, decision, sources, water,
                new ShelterAssignment(AbsentHousingPlaces.Instance),
                new DeprivationDeath(rules.Needs, stepHours), new NeedAlerts(rules.Needs, sources),
                new DayScheduleBook(new WorkdayDerivation(rules.Schedule, rules.Needs, StepSeconds)));
        }
    }
}
