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

public class DailyDeathRollTests
{
    private const ulong Seed = 20_261_208;
    private const int Crowd = 200;

    // Steps of 60 seconds from 06:00: the first day closes after 18 hours and the second one 24 hours later.
    private const long FirstDayClose = 1_080;
    private const long SecondDayClose = 2_520;

    // With no table risk, p = extra / 80 on the partial first day: these give 0, 1/2 and 1.
    private const long NoRisk = 0;
    private const long HalfOnTheFirstDay = 40;
    private const long SureDeath = 1_000;

    // CA-11: u = bits / 2^64, and only a roll strictly below p = 0.25 is fatal.
    [Theory]
    [InlineData(4_609_841_344_020_016_949UL, true)] // 0.2499
    [InlineData((1UL << 62) - 1, true)]
    [InlineData(1UL << 62, false)] // 0.25 exactly
    [InlineData(4_613_530_692_834_758_859UL, false)] // 0.2501
    public void IsFatal_WithAChanceOfAQuarter_IsTrueOnlyStrictlyBelowIt(ulong bits, bool expected)
    {
        Assert.Equal(expected, DailyDeathRoll.IsFatal(bits, new Ratio(1, 4)));
    }

    [Fact]
    public void Dies_RollsByThePurposeTheSettlerAndTheDay()
    {
        var random = new KeyedRandom(new WorldSeed(Seed));
        var purposes = Purposes();
        var roll = new DailyDeathRoll(random, purposes);
        var purpose = purposes.Get("lifecycle.death");
        var half = new Ratio(1, 2);

        foreach (var day in new long[] { 1, 2, 61 })
        {
            foreach (var settler in Ids(Crowd))
            {
                var bits = random.Bits(new RollKey(purpose, (ulong)settler.Value, (ulong)day));

                Assert.Equal(DailyDeathRoll.IsFatal(bits, half), roll.Dies(settler, day, half));
            }
        }
    }

    // CA-12: the order in which the settlers are rolled does not change who dies.
    [Fact]
    public void Dies_WithTheSettlersInReverseOrder_PicksTheSameOnes()
    {
        var roll = new DailyDeathRoll(new KeyedRandom(new WorldSeed(Seed)), Purposes());
        var half = new Ratio(1, 2);

        var forward = Ids(Crowd).Where(settler => roll.Dies(settler, 1, half)).ToList();
        var backward = Ids(Crowd).Reverse().Where(settler => roll.Dies(settler, 1, half)).Reverse().ToList();

        Assert.Equal(forward, backward);
        Assert.InRange(forward.Count, 1, Crowd - 1);
    }

    // CA-11 (emission): the death is sent as lifecycle.die with the cause "natural_causes".
    [Fact]
    public void Run_WithASureDeath_SendsDieWithTheNaturalCausesCause()
    {
        var world = new World(settlers: 1, extraYearlyRisk: SureDeath);

        world.Run(FirstDayClose);
        world.ApplyPhaseOne(FirstDayClose);

        var record = world.Settlers.Get(new SettlerId(1));
        Assert.Equal(LifecycleState.Deceased, record.State);
        Assert.Equal(DeathCauses.CodeOf(DeathCauses.NaturalCauses), record.Death.CauseCode);
    }

    [Fact]
    public void Run_WithNoRisk_SendsNothing()
    {
        var world = new World(settlers: 3, extraYearlyRisk: NoRisk);

        var drawn = world.Run(FirstDayClose);
        world.ApplyPhaseOne(FirstDayClose);

        Assert.Empty(drawn);
        Assert.Empty(world.Deaths);
        Assert.Equal(3, world.Settlers.AliveCount);
    }

    // CA-96: below the mortality-free age not even the extra risk is rolled; at it, the death is sure.
    [Theory]
    [InlineData(20, 0)]
    [InlineData(30, 1)]
    public void Run_WithAMortalityFreeAgeOf30_OnlyKillsFromThatAge(int ageYears, int expectedDeaths)
    {
        var world = new World(settlers: 1, extraYearlyRisk: SureDeath, ageYears: ageYears, mortalityFreeUntil: 30);

        var drawn = world.Run(FirstDayClose);
        world.ApplyPhaseOne(FirstDayClose);

        Assert.Equal(Ids(expectedDeaths), drawn);
        Assert.Equal(Ids(expectedDeaths), world.Deaths);
        Assert.All(
            world.Deaths,
            settler => Assert.Equal(
                DeathCauses.CodeOf(DeathCauses.NaturalCauses), world.Settlers.Get(settler).Death.CauseCode));
    }

    // CA-18: three sure deaths, sent in id order and applied in phase 1 of the next step.
    [Fact]
    public void Run_WithThreeSureDeaths_SendsThemInIdOrderForTheNextStep()
    {
        var world = new World(settlers: 3, extraYearlyRisk: SureDeath);

        var drawn = world.Run(FirstDayClose);

        Assert.Equal(Ids(3), drawn);
        Assert.Equal(3, world.Settlers.AliveCount);
        Assert.Empty(world.Deaths);
        world.ApplyPhaseOne(FirstDayClose);
        Assert.Equal(Ids(3), world.Deaths);
        Assert.Empty(world.Rejections);
    }

    [Fact]
    public void Run_AfterADeathIsApplied_DoesNotRollTheDeceasedAgain()
    {
        var world = new World(settlers: 3, extraYearlyRisk: SureDeath);
        world.Die(new SettlerId(2), FirstDayClose);

        var drawn = world.Run(SecondDayClose);

        Assert.Equal([new SettlerId(1), new SettlerId(3)], drawn);
    }

    // CA-50 (death): the first day starts at 06:00 and is worth 4.565625 natural days, not 6.0875.
    [Fact]
    public void ClosingDay_OfAPartialFirstDay_IsWorthItsPartAndGivesThePartialChance()
    {
        var day = ClosingDay.Of(CalendarFromSixOClock(), FirstDayClose);

        Assert.Equal(1, day.Number);
        Assert.Equal(new Ratio(1_461, 320), day.NaturalDays);
        Assert.Equal(day.NaturalDays, day.Counter);
        var risk = new DeathRisk(Definition(tableRisk: new Ratio(3, 1_000)), new FakeInputs(NoRisk));
        Assert.Equal(
            new Ratio(3, 80_000), risk.DailyChance(new SettlerId(1), new Ratio(30, 1), day.NaturalDays));
    }

    [Fact]
    public void ClosingDay_AfterTheFirstOne_IsAWholeDay()
    {
        var day = ClosingDay.Of(CalendarFromSixOClock(), SecondDayClose);

        Assert.Equal(2, day.Number);
        Assert.Equal(new Ratio(487, 80), day.NaturalDays);
    }

    [Fact]
    public void ClosingDay_OfAGameThatStartsAtMidnight_IsAWholeFirstDay()
    {
        var calendar = new Calendar(worldStepSeconds: 60, daysPerSeason: 15, startSecondOfDay: 0);

        var day = ClosingDay.Of(calendar, 1_440);

        Assert.Equal(1, day.Number);
        Assert.Equal(new Ratio(487, 80), day.NaturalDays);
    }

    // CA-50 end to end: with p = 1/2 on the partial day, a whole day (p = 2/3) would draw others too.
    [Theory]
    [InlineData(FirstDayClose, 1, 1, 2)]
    [InlineData(SecondDayClose, 2, 2, 3)]
    public void Run_UsesTheChanceAndTheNumberOfTheDayThatCloses(
        long completedSteps, long day, long numerator, long denominator)
    {
        var world = new World(settlers: Crowd, extraYearlyRisk: HalfOnTheFirstDay);
        var roll = new DailyDeathRoll(new KeyedRandom(new WorldSeed(Seed)), Purposes());

        var drawn = world.Run(completedSteps);

        var chance = new Ratio(numerator, denominator);
        Assert.Equal(Ids(Crowd).Where(settler => roll.Dies(settler, day, chance)), drawn);
    }

    // CA-54: the same seed repeats the deaths; another one gives others.
    [Fact]
    public void Run_TwiceWithTheSameSeed_GivesTheSameDeathsAndState()
    {
        var first = PlayTwoDays(Seed);
        var second = PlayTwoDays(Seed);

        Assert.Equal(first.Deaths, second.Deaths);
        Assert.Equal(first.Hash(), second.Hash());
        Assert.NotEmpty(first.Deaths);
    }

    [Fact]
    public void Run_WithAnotherSeed_GivesOtherDeaths()
    {
        Assert.NotEqual(PlayTwoDays(Seed).Deaths, PlayTwoDays(Seed + 1).Deaths);
    }

    [Fact]
    public void Descriptor_IsADayCloseProcessBetweenAttributesAndNeeds()
    {
        var schedule = ProcessSchedule.Build(
        [
            Daily("needs.daily", after: ["lifecycle.daily"]),
            LifecycleDailyProcess.Descriptor,
            Daily("attributes.daily", after: []),
        ]);

        Assert.Equal(Cadence.DayClose, LifecycleDailyProcess.Descriptor.Cadence);
        Assert.Equal(
            ["attributes.daily", "lifecycle.daily", "needs.daily"],
            schedule.InPhase(StepPhase.Daily).Select(process => process.Id));
    }

    private static World PlayTwoDays(ulong seed)
    {
        var world = new World(settlers: Crowd, extraYearlyRisk: HalfOnTheFirstDay, seed);
        world.Run(FirstDayClose);
        world.ApplyPhaseOne(FirstDayClose);
        world.Run(SecondDayClose);
        world.ApplyPhaseOne(SecondDayClose);
        return world;
    }

    private static ProcessDescriptor Daily(string id, string[] after) =>
        new(id, StepPhase.Daily, Cadence.DayClose, after, []);

    private static IEnumerable<SettlerId> Ids(int count) =>
        Enumerable.Range(1, count).Select(value => new SettlerId(value));

    private static RollPurposeRegistry Purposes() => RollPurposeRegistry.Validate([DailyDeathRoll.PurposeId]);

    private static Calendar CalendarFromSixOClock() =>
        new(worldStepSeconds: 60, daysPerSeason: 15, startSecondOfDay: 21_600);

    private static LifecycleDefinition Definition(Ratio tableRisk) =>
        new(
            new List<LifeStage>(), new Ratio(14, 1), new Ratio(17, 1),
            new List<AgePoint> { new(new Ratio(0, 1), tableRisk) },
            new HealthRisk(new Ratio(50, 1), new Ratio(1, 1), new Ratio(1, 2), new Ratio(2, 1)),
            new Ratio(3, 1), null!, null!, new List<AgePoint>(), new List<AgePoint>(), new Ratio(1, 2),
            null!, null!, MortalityFreeUntilAgeYears: default);

    private sealed class FakeInputs(long extraYearlyRisk) : IHealthInputs
    {
        public Ratio EffectiveHealth(SettlerId settler) => new(50, 1);

        public Ratio ExtraYearlyRisk(SettlerId settler) => new(extraYearlyRisk, 1);

        public bool IsInDeprivation(SettlerId settler) => false;
    }

    // The queue wired as the game wires it, noting the deaths in the order they are applied.
    private sealed class World : IDeathEvents
    {
        private const string LifecycleSystem = "settlers.lifecycle";

        private readonly CommandQueue _queue;
        private readonly ICommandSink _sink;
        private readonly LifecycleDailyProcess _process;

        public World(
            int settlers, long extraYearlyRisk, ulong seed = Seed, int ageYears = 30, int mortalityFreeUntil = 0)
        {
            var calendar = CalendarFromSixOClock();
            var types = new CommandTypeRegistry();
            types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([LifecycleSystem], []));
            _queue.RegisterHandler(new DieHandler(Settlers, calendar, this));
            _sink = _queue.SinkForSystem(LifecycleSystem);
            _process = new LifecycleDailyProcess(
                Settlers,
                calendar,
                new DeathRisk(
                    Definition(tableRisk: new Ratio(0, 1)) with
                    {
                        MortalityFreeUntilAgeYears = new Ratio(mortalityFreeUntil, 1),
                    },
                    new FakeInputs(extraYearlyRisk)),
                new DailyDeathRoll(new KeyedRandom(new WorldSeed(seed)), Purposes()));
            for (var index = 0; index < settlers; index++)
            {
                // Born that many natural years (1,461 / 4 days each) before the start of the game.
                Settlers.Add(new NewSettler(
                    Sex.Female,
                    Orientation.Heterosexual,
                    new NameRef(NameList.Female, 0),
                    new Ratio(-1_461 * ageYears, 4)));
            }
        }

        public SettlerTable Settlers { get; } = new();

        public List<SettlerId> Deaths { get; } = [];

        public IReadOnlyList<RejectionCount> Rejections => _queue.Rejections.Entries();

        public IReadOnlyList<SettlerId> Run(long completedSteps) => _process.Run(completedSteps, _sink);

        public void ApplyPhaseOne(long step) => _queue.ApplyPending(step);

        public void Die(SettlerId settler, long step)
        {
            _sink.Emit(new DieCommand(settler, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
            ApplyPhaseOne(step);
        }

        public ulong Hash() => new StateHasher([Settlers]).Compute().Total;

        public void SettlerDied(SettlerId settler) => Deaths.Add(settler);
    }
}
