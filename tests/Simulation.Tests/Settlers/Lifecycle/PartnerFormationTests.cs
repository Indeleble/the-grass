using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class PartnerFormationTests
{
    private const ulong Seed = 20_261_208;
    private const int Crowd = 200;

    // Steps of 60 seconds from 06:00: the first day closes after 18 hours and each later one 24 hours after.
    private const long FirstDayClose = 1_080;
    private const long StepsPerDay = 1_440;
    private const long SecondDayClose = FirstDayClose + StepsPerDay;

    // A rate of 60 a year gives a chance of exactly 1 on a whole day, so every available settler rolls.
    private const long Certain = 60;

    // CA-19: u = bits / 2^64, and only a roll strictly below p = 0.01 comes out.
    [Theory]
    [InlineData(182_622_766_329_724_561UL, true)] // 0.0099
    [InlineData(184_467_440_737_095_516UL, true)] // the last roll below 0.01
    [InlineData(184_467_440_737_095_517UL, false)] // 0.01, as exactly as 64 bits can say it
    public void IsBelow_WithAChanceOfOnePerCent_IsTrueOnlyStrictlyBelowIt(ulong bits, bool expected)
    {
        Assert.Equal(expected, PartnerRoll.IsBelow(bits, new Ratio(1, 100)));
    }

    [Fact]
    public void ComesOutAndPick_RollByTheirPurposeTheSettlerAndTheDay()
    {
        var random = new KeyedRandom(new WorldSeed(Seed));
        var purposes = Purposes();
        var roll = new PartnerRoll(random, purposes);
        var half = new Ratio(1, 2);

        foreach (var day in new long[] { 1, 2, 61 })
        {
            foreach (var settler in Ids(Crowd))
            {
                var draw = new RollKey(purposes.Get("lifecycle.partner"), (ulong)settler.Value, (ulong)day);
                var pick = new RollKey(purposes.Get("lifecycle.partner_pick"), (ulong)settler.Value, (ulong)day);

                Assert.Equal(PartnerRoll.IsBelow(random.Bits(draw), half), roll.ComesOut(settler, day, half));
                Assert.Equal((int)random.Below(pick, 7), roll.Pick(settler, day, 7));
            }
        }
    }

    // CA-20 and CA-50 (pairing): 0.6 a year is 0.01 on a whole day and 0.0075 on the partial first one.
    [Theory]
    [InlineData(FirstDayClose, 3, 400)]
    [InlineData(SecondDayClose, 1, 100)]
    public void DailyChance_WithARateOfSixTenthsAYear_FollowsTheLengthOfTheDay(
        long completedSteps, long numerator, long denominator)
    {
        var world = new World(rate: new Ratio(3, 5));

        var chance = world.Formation.DailyChance(ClosingDay.Of(Calendar(), completedSteps).NaturalDays);

        Assert.Equal(new Ratio(numerator, denominator), chance);
    }

    [Fact]
    public void DailyChance_WithARateAboveOnePerDay_IsAtMostOne()
    {
        var world = new World(rate: new Ratio(1_000, 1));

        Assert.Equal(new Ratio(1, 1), world.Formation.DailyChance(Calendar().Factor));
    }

    // CA-19: the two end up paired with each other.
    [Fact]
    public void Run_WithTwoCompatibleSettlersWhoseRollComesOut_PairsThemBothWays()
    {
        var world = new World(rate: new Ratio(Certain, 1));
        var woman = world.Woman();
        var man = world.Man();

        world.Pair(SecondDayClose);

        Assert.Equal(man, world.PartnerOf(woman));
        Assert.Equal(woman, world.PartnerOf(man));
    }

    [Fact]
    public void Run_WithNoRate_PairsNobody()
    {
        var world = new World(rate: new Ratio(0, 1));
        var woman = world.Woman();
        world.Man();

        world.Pair(SecondDayClose);

        Assert.Equal(default, world.PartnerOf(woman));
    }

    // With the chance of the day and its number, only those whose own roll comes out start a pair.
    [Fact]
    public void Run_UsesTheRollOfTheDayThatCloses()
    {
        var world = new World(rate: new Ratio(30, 1));
        var woman = world.Woman();
        var man = world.Man();
        var roll = new PartnerRoll(new KeyedRandom(new WorldSeed(Seed)), Purposes());
        var chance = world.Formation.DailyChance(Calendar().Factor);
        var pairedOn = new List<long>();
        var expected = new List<long>();

        for (long day = 2; day <= 40; day++)
        {
            world.Separate(woman, man);
            world.Pair(FirstDayClose + ((day - 1) * StepsPerDay));
            if (world.PartnerOf(woman) == man)
            {
                pairedOn.Add(day);
            }

            if (roll.ComesOut(woman, day, chance) || roll.ComesOut(man, day, chance))
            {
                expected.Add(day);
            }
        }

        Assert.Equal(expected, pairedOn);
        Assert.InRange(pairedOn.Count, 1, 38);
    }

    // CA-23: the lowest id picks first, among the others, with the pick roll.
    [Fact]
    public void Run_WithThreeWhoAllRoll_LetsTheLowestIdPickFirst()
    {
        var world = new World(rate: new Ratio(Certain, 1));
        var first = world.Bisexual(Sex.Female);
        var second = world.Bisexual(Sex.Female);
        var third = world.Bisexual(Sex.Female);
        var roll = new PartnerRoll(new KeyedRandom(new WorldSeed(Seed)), Purposes());

        world.Pair(SecondDayClose);

        SettlerId[] others = [second, third];
        var picked = others[roll.Pick(first, 2, others.Length)];
        var leftOut = picked == second ? third : second;
        Assert.Equal(picked, world.PartnerOf(first));
        Assert.Equal(first, world.PartnerOf(picked));
        Assert.Equal(default, world.PartnerOf(leftOut));
    }

    [Fact]
    public void Run_WithACrowd_GivesNobodyMoreThanOnePartner()
    {
        var world = World.OfBisexuals(Crowd + 1, rate: new Ratio(Certain, 1));

        world.Pair(SecondDayClose);

        var paired = Ids(Crowd + 1).Where(settler => world.PartnerOf(settler) != default).ToList();
        Assert.Equal(Crowd, paired.Count);
        Assert.All(paired, settler => Assert.Equal(settler, world.PartnerOf(world.PartnerOf(settler))));
    }

    // CA-23: the order of the list the step receives does not change who pairs with whom.
    [Fact]
    public void Run_WithTheListOfTheDrawnReversed_GivesTheSameState()
    {
        var forward = World.OfBisexuals(Crowd, rate: new Ratio(Certain, 1));
        var backward = World.OfBisexuals(Crowd, rate: new Ratio(Certain, 1));
        SettlerId[] drawn = [new(1), new(5), new(9)];

        forward.Pair(SecondDayClose, drawn);
        backward.Pair(SecondDayClose, drawn.Reverse().ToArray());

        Assert.Equal(forward.Hash(), backward.Hash());
    }

    [Fact]
    public void Run_WithAnotherSeed_GivesOtherPairs()
    {
        var first = World.OfBisexuals(Crowd, rate: new Ratio(Certain, 1));
        var other = World.OfBisexuals(Crowd, rate: new Ratio(Certain, 1), seed: Seed + 1);

        first.Pair(SecondDayClose);
        other.Pair(SecondDayClose);

        Assert.NotEqual(first.Hash(), other.Hash());
    }

    // CA-86: the roll comes out and there is nobody to pick.
    [Fact]
    public void Run_WithNoCompatibleCandidate_PairsNobody()
    {
        var world = new World(rate: new Ratio(Certain, 1));
        var woman = world.Woman();
        var other = world.Woman();

        world.Pair(SecondDayClose);

        Assert.Equal(default, world.PartnerOf(woman));
        Assert.Equal(default, world.PartnerOf(other));
    }

    // The one who rolls must be as available as a candidate: here the only one is too young.
    [Fact]
    public void Run_WithASettlerBelowTheMinimumAge_DoesNotLetThemRoll()
    {
        var world = new World(rate: new Ratio(Certain, 1));
        var child = world.Add(Sex.Female, Orientation.Heterosexual, ageYears: 16);
        var man = world.Add(Sex.Male, Orientation.Heterosexual, ageYears: 20);

        world.Pair(SecondDayClose);

        Assert.Equal(default, world.PartnerOf(child));
        Assert.Equal(default, world.PartnerOf(man));
    }

    [Fact]
    public void Run_WithASettlerAlreadyPaired_KeepsTheirPartner()
    {
        var world = new World(rate: new Ratio(Certain, 1));
        var woman = world.Woman();
        var man = world.Man();
        world.Pair(SecondDayClose);
        var latecomer = world.Man();

        world.Pair(SecondDayClose + StepsPerDay);

        Assert.Equal(man, world.PartnerOf(woman));
        Assert.Equal(default, world.PartnerOf(latecomer));
    }

    // CA-80 (pairing): drawn to die, they are still alive but neither roll nor are picked.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Run_WithASettlerDrawnToDie_LeavesThemOut(long drawn)
    {
        var world = new World(rate: new Ratio(Certain, 1));
        var woman = world.Woman();
        var man = world.Man();

        world.Pair(SecondDayClose, new SettlerId(drawn));

        Assert.Equal(default, world.PartnerOf(woman));
        Assert.Equal(default, world.PartnerOf(man));
    }

    // CA-24: with the death applied at c, 59 days later (c + 359.1625) the mourning goes on and 60 days later
    // (c + 365.25) it is over.
    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public void Run_AfterTheDeathOfThePartner_WaitsOneYearBeforePairingAgain(int daysLater, bool pairs)
    {
        var world = new World(rate: new Ratio(Certain, 1));
        var woman = world.Woman();
        var late = world.Man();
        world.Pair(SecondDayClose);
        world.Die(late, SecondDayClose);
        var suitor = world.Man();

        world.Pair(SecondDayClose + (daysLater * StepsPerDay));

        Assert.Equal(pairs ? suitor : late, world.PartnerOf(woman));
        Assert.Equal(pairs ? woman : default, world.PartnerOf(suitor));
        Assert.Equal(woman, world.PartnerOf(late));
    }

    private static IEnumerable<SettlerId> Ids(int count) =>
        Enumerable.Range(1, count).Select(value => new SettlerId(value));

    private static RollPurposeRegistry Purposes() =>
        RollPurposeRegistry.Validate([PartnerRoll.PurposeId, PartnerRoll.PickPurposeId]);

    private static Calendar Calendar() => new(worldStepSeconds: 60, daysPerSeason: 15, startSecondOfDay: 21_600);

    private sealed class World : IDeathEvents
    {
        private const string LifecycleSystem = "settlers.lifecycle";

        private readonly SettlerTable _settlers = new();
        private readonly CommandQueue _queue;

        public World(Ratio rate, ulong seed = Seed)
        {
            var types = new CommandTypeRegistry();
            types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([LifecycleSystem], []));
            _queue.RegisterHandler(new DieHandler(_settlers, Calendar(), this));
            var rules = new PairRules(
                FormationRatePerYear: rate,
                MinAgeYears: new Ratio(17, 1),
                MaxAgeGapYears: new Ratio(15, 1),
                WidowhoodWaitYears: new Ratio(1, 1));
            var roll = new PartnerRoll(new KeyedRandom(new WorldSeed(seed)), Purposes());
            Formation = new PartnerFormation(_settlers, Calendar(), rules, roll);
        }

        public PartnerFormation Formation { get; }

        public static World OfBisexuals(int count, Ratio rate, ulong seed = Seed)
        {
            var world = new World(rate, seed);
            for (var index = 0; index < count; index++)
            {
                world.Bisexual(Sex.Female);
            }

            return world;
        }

        public SettlerId Woman() => Add(Sex.Female, Orientation.Heterosexual);

        public SettlerId Man() => Add(Sex.Male, Orientation.Heterosexual);

        public SettlerId Bisexual(Sex sex) => Add(sex, Orientation.Bisexual);

        // Born that many natural years (1,461 / 4 days each) before the start of the game.
        public SettlerId Add(Sex sex, Orientation orientation, int ageYears = 30) =>
            _settlers.Add(new NewSettler(
                sex, orientation, new NameRef(NameList.Neutral, 0), new Ratio(-1_461 * ageYears, 4)));

        public void Pair(long completedSteps, params SettlerId[] drawnToDie) =>
            Formation.Run(completedSteps, drawnToDie);

        public void Separate(SettlerId one, SettlerId other)
        {
            _settlers.SetPartner(one, default);
            _settlers.SetPartner(other, default);
        }

        public SettlerId PartnerOf(SettlerId settler) => _settlers.Get(settler).Partner;

        public void Die(SettlerId settler, long step)
        {
            _queue.SinkForSystem(LifecycleSystem).Emit(new DieCommand(settler, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
            _queue.ApplyPending(step);
        }

        public ulong Hash() => new StateHasher([_settlers]).Compute().Total;

        public void SettlerDied(SettlerId settler)
        {
        }
    }
}
