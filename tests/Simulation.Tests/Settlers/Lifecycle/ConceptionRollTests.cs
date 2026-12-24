using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class ConceptionRollTests
{
    private const ulong Seed = 20_261_208;

    // Steps of 60 seconds from 06:00: the first day closes after 18 hours and each later one 24 hours after.
    private const long FirstDayClose = 1_080;
    private const long StepsPerDay = 1_440;
    private const long SecondDayClose = FirstDayClose + StepsPerDay;
    private const int DaysPerYear = 60;

    // A rate of 60 a year is a chance of exactly 1 on a whole day: any roll, 0 included, conceives.
    private const long Certain = 60;

    private static readonly Calendar Calendar = new(60, 15, 6 * 3_600);

    // CA-26: u = bits / 2^64, and only a roll strictly below p = 0.0075 conceives.
    [Theory]
    [InlineData(136_505_906_145_450_681UL, true)] // 0.0074
    [InlineData(138_350_580_552_821_637UL, true)] // the last roll below 0.0075
    [InlineData(138_350_580_552_821_638UL, false)] // 0.0075, as exactly as 64 bits can say it
    public void IsBelow_WithTheChanceOfCa26_IsTrueOnlyStrictlyBelowIt(ulong bits, bool expected)
    {
        Assert.Equal(expected, PartnerRoll.IsBelow(bits, new Ratio(3, 400)));
    }

    [Fact]
    public void Conceives_RollsByItsPurposeTheMotherAndTheDay()
    {
        var random = new KeyedRandom(new WorldSeed(Seed));
        var purposes = Purposes();
        var roll = new ConceptionRoll(random, purposes);
        var half = new Ratio(1, 2);

        foreach (var day in new long[] { 1, 2, 61 })
        {
            for (var value = 1; value <= 200; value++)
            {
                var key = new RollKey(purposes.Get("lifecycle.conception"), (ulong)value, (ulong)day);

                Assert.Equal(
                    PartnerRoll.IsBelow(random.Bits(key), half), roll.Conceives(new SettlerId(value), day, half));
            }
        }
    }

    // The man has the lower id, so the pair is walked from him and the roll is still hers.
    [Fact]
    public void Run_UsesTheRollOfTheMotherOnTheDayThatCloses()
    {
        var roll = new ConceptionRoll(new KeyedRandom(new WorldSeed(Seed)), Purposes());
        var conceivedOn = new List<long>();
        var expected = new List<long>();

        for (long day = 2; day <= 40; day++)
        {
            var world = new World(rate: 30);
            var (mother, _) = world.Couple(manFirst: true);

            world.Run(FirstDayClose + ((day - 1) * StepsPerDay));

            if (world.Pregnancies.IsPregnant(mother))
            {
                conceivedOn.Add(day);
            }

            if (roll.Conceives(mother, day, new Ratio(1, 2)))
            {
                expected.Add(day);
            }
        }

        Assert.Equal(expected, conceivedOn);
        Assert.InRange(conceivedOn.Count, 1, 38);
    }

    // CA-26: conceiving leaves her pregnant, due 274 natural days after the counter of that close.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Run_WhenTheyConceive_KeepsTheFatherAndTheDueCounter(bool manFirst)
    {
        var world = new World();
        var (mother, father) = world.Couple(manFirst);

        world.Run(SecondDayClose);

        Assert.True(world.Pregnancies.TryGet(mother, out var pregnancy));
        var closeOfTheSecondDay = new Ratio(7 * 487, 320); // 1.75 days of 6.0875 natural days
        Assert.Equal(father, pregnancy.Father);
        Assert.Equal(Plus(closeOfTheSecondDay, 274), pregnancy.DueCounter);
        Assert.False(world.Pregnancies.IsPregnant(father));
    }

    [Fact]
    public void Run_WithNoRate_NobodyConceives()
    {
        var world = new World(rate: 0);
        var (mother, _) = world.Couple();

        world.Run(SecondDayClose);

        Assert.False(world.Pregnancies.IsPregnant(mother));
    }

    [Fact]
    public void Run_WithAPregnancyUnderWay_LeavesItAsItIs()
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Run(SecondDayClose);
        world.Pregnancies.TryGet(mother, out var first);

        world.Run(SecondDayClose + StepsPerDay);

        Assert.True(world.Pregnancies.TryGet(mother, out var kept));
        Assert.Equal(first, kept);
        Assert.Equal(father, kept.Father);
    }

    // CA-27: only her needs count.
    [Fact]
    public void Run_WithTheMotherInDeprivation_SheDoesNotConceive()
    {
        var world = new World();
        var (mother, _) = world.Couple();
        world.Needs.InDeprivation.Add(mother);

        world.Run(SecondDayClose);

        Assert.False(world.Pregnancies.IsPregnant(mother));
    }

    [Fact]
    public void Run_WithOnlyTheFatherInDeprivation_SheConceives()
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Needs.InDeprivation.Add(father);

        world.Run(SecondDayClose);

        Assert.True(world.Pregnancies.IsPregnant(mother));
    }

    // CA-28: the port counts the free places of a dwelling or of the camp alike.
    [Theory]
    [InlineData(4, 4, false)] // full dwelling
    [InlineData(4, 3, true)] // one free place
    [InlineData(12, 11, true)] // camp with a free slot
    [InlineData(12, 12, false)] // full camp
    [InlineData(12, 13, false)] // overcrowded camp
    public void Run_ConceivesOnlyWithAFreePlaceAtHome(int places, int occupants, bool conceives)
    {
        var world = new World();
        var (mother, _) = world.Couple();
        world.Homes.FreePlaces[mother] = places - occupants;

        world.Run(SecondDayClose);

        Assert.Equal(conceives, world.Pregnancies.IsPregnant(mother));
    }

    // Rule 15.3, no reservation: the same single place counts for both couples.
    [Fact]
    public void Run_WithTwoCouplesSharingOnePlace_BothConceive()
    {
        var world = new World();
        var (first, _) = world.Couple();
        var (second, _) = world.Couple();
        world.Homes.FreePlaces[first] = 1;
        world.Homes.FreePlaces[second] = 1;

        world.Run(SecondDayClose);

        Assert.True(world.Pregnancies.IsPregnant(first));
        Assert.True(world.Pregnancies.IsPregnant(second));
    }

    // CA-30: 29 days after the birth (176.5375) she waits; at 30 days (182.625, half a year) she may.
    [Theory]
    [InlineData(29, false)]
    [InlineData(30, true)]
    public void Run_AfterABirth_WaitsThePostpartumTime(int daysLater, bool conceives)
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Pregnancies.Start(mother, new Pregnancy(father, new Ratio(0, 1)));
        world.Pregnancies.RecordBirth(mother, ClosingDay.Of(Calendar, SecondDayClose).Counter);

        world.Run(SecondDayClose + (daysLater * StepsPerDay));

        Assert.Equal(conceives, world.Pregnancies.IsPregnant(mother));
    }

    [Fact]
    public void RecordBirth_EndsThePregnancyAndKeepsTheLastCounter()
    {
        var pregnancies = new PregnancyTable();
        var mother = new SettlerId(3);

        Assert.False(pregnancies.TryGetLastBirth(mother, out _));
        pregnancies.Start(mother, new Pregnancy(new SettlerId(1), new Ratio(10, 1)));
        pregnancies.RecordBirth(mother, new Ratio(10, 1));
        pregnancies.RecordBirth(mother, new Ratio(900, 1));

        Assert.False(pregnancies.IsPregnant(mother));
        Assert.False(pregnancies.TryGet(mother, out _));
        Assert.True(pregnancies.TryGetLastBirth(mother, out var counter));
        Assert.Equal(new Ratio(900, 1), counter);
    }

    [Fact]
    public void Start_WithAPregnancyUnderWay_Throws()
    {
        var pregnancies = new PregnancyTable();
        var pregnancy = new Pregnancy(new SettlerId(1), new Ratio(10, 1));
        pregnancies.Start(new SettlerId(2), pregnancy);

        Assert.Throws<InvalidOperationException>(() => pregnancies.Start(new SettlerId(2), pregnancy));
    }

    [Fact]
    public void WriteState_ChangesTheHashWithAPregnancyAndWithABirth()
    {
        var pregnancies = new PregnancyTable();
        var empty = Hash(pregnancies);

        pregnancies.Start(new SettlerId(2), new Pregnancy(new SettlerId(1), new Ratio(10, 1)));
        var pregnant = Hash(pregnancies);
        pregnancies.RecordBirth(new SettlerId(2), new Ratio(10, 1));

        Assert.NotEqual(empty, pregnant);
        Assert.NotEqual(empty, Hash(pregnancies));
        Assert.NotEqual(pregnant, Hash(pregnancies));
    }

    [Fact]
    public void Run_WithTheSameSeed_GivesTheSamePregnancies()
    {
        var first = World.OfCouples(100, rate: 30);
        var same = World.OfCouples(100, rate: 30);
        var other = World.OfCouples(100, rate: 30, seed: Seed + 1);

        first.Run(SecondDayClose);
        same.Run(SecondDayClose);
        other.Run(SecondDayClose);

        Assert.Equal(Hash(first.Pregnancies), Hash(same.Pregnancies));
        Assert.NotEqual(Hash(first.Pregnancies), Hash(other.Pregnancies));
    }

    // CA-29: certain rate, yet the sexes or the ages leave the chance at zero.
    [Theory]
    [InlineData(Sex.Female, 25, Sex.Female, 30)]
    [InlineData(Sex.Male, 25, Sex.Male, 30)]
    [InlineData(Sex.Female, 45, Sex.Male, 30)]
    [InlineData(Sex.Female, 25, Sex.Male, 65)]
    public void Run_WithACoupleWithNoChance_NobodyConceives(Sex one, int oneAge, Sex other, int otherAge)
    {
        var world = new World();
        var first = world.Add(one, oneAge);
        var second = world.Add(other, otherAge);
        world.Join(first, second);

        world.Run(SecondDayClose);

        Assert.False(world.Pregnancies.IsPregnant(first));
        Assert.False(world.Pregnancies.IsPregnant(second));
    }

    [Fact]
    public void Run_WithoutAPartner_NobodyConceives()
    {
        var world = new World();
        var woman = world.Add(Sex.Female);
        world.Add(Sex.Male);

        world.Run(SecondDayClose);

        Assert.False(world.Pregnancies.IsPregnant(woman));
    }

    // A widowed sheet still points at the deceased.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Run_WithADeceasedPartner_NobodyConceives(bool theManDied)
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Die(theManDied ? father : mother);

        world.Run(SecondDayClose);

        Assert.False(world.Pregnancies.IsPregnant(mother));
    }

    // CA-94: still alive until phase 1, but out of the day.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Run_WithOneOfThemDrawnToDie_NobodyConceives(long drawn)
    {
        var world = new World();
        var (mother, _) = world.Couple();

        world.Run(SecondDayClose, new SettlerId(drawn));

        Assert.False(world.Pregnancies.IsPregnant(mother));
    }

    // CA-87
    [Fact]
    public void Run_ForTenYearsWithTwoWomen_ThereIsNoPregnancy()
    {
        var world = new World();
        var first = world.Add(Sex.Female, 20, Orientation.Bisexual);
        var second = world.Add(Sex.Female, 20, Orientation.Homosexual);
        world.Join(first, second);
        var empty = Hash(world.Pregnancies);

        world.RunDays(10 * DaysPerYear);

        Assert.Equal(empty, Hash(world.Pregnancies));
    }

    // CA-91
    [Fact]
    public void Run_ForThirtyYearsWithOnlyMen_NoPregnancyAndNoExtinctionUntilTheLastDies()
    {
        var world = new World();
        var men = Enumerable.Range(0, 4).Select(_ => world.Add(Sex.Male, 20, Orientation.Homosexual)).ToList();
        world.Join(men[0], men[1]);
        world.Join(men[2], men[3]);
        var empty = Hash(world.Pregnancies);

        world.RunDays(30 * DaysPerYear);

        Assert.Equal(empty, Hash(world.Pregnancies));
        men.Take(3).ToList().ForEach(world.Die);
        Assert.False(world.IsExtinct);
        world.Die(men[3]);
        Assert.True(world.IsExtinct);
    }

    private static RollPurposeRegistry Purposes() => RollPurposeRegistry.Validate([ConceptionRoll.PurposeId]);

    private static ulong Hash(PregnancyTable pregnancies) => new StateHasher([pregnancies]).Compute().Total;

    private static Ratio Plus(Ratio counter, long days) =>
        new(counter.Numerator + (days * counter.Denominator), counter.Denominator);

    private sealed class NeedsDouble : IHealthInputs
    {
        public HashSet<SettlerId> InDeprivation { get; } = [];

        public bool IsInDeprivation(SettlerId settler) => InDeprivation.Contains(settler);

        public Ratio EffectiveHealth(SettlerId settler) => throw new NotSupportedException();

        public Ratio ExtraYearlyRisk(SettlerId settler) => throw new NotSupportedException();
    }

    // Every home has room unless a test says otherwise.
    private sealed class HomesDouble : IHomeCapacity
    {
        public Dictionary<SettlerId, int> FreePlaces { get; } = [];

        public int FreePlacesAtHome(SettlerId settler) => FreePlaces.GetValueOrDefault(settler, 1);
    }

    private sealed class World
    {
        private readonly SettlerTable _settlers = new();
        private readonly ConceptionStep _step;

        public World(long rate = Certain, ulong seed = Seed)
        {
            var definition = new LifecycleDefinition(
                [], default, default, [], null!, default, null!,
                new ConceptionRules(new Ratio(rate, 1), new Ratio(274, 1), new Ratio(1, 2)),
                Table(16, 18, 35, 45), Table(16, 18, 50, 65), default, null!, null!, MortalityFreeUntilAgeYears: default);
            var conditions = new ConceptionConditions(Pregnancies, definition.Conception, Needs, Homes);
            var roll = new ConceptionRoll(new KeyedRandom(new WorldSeed(seed)), Purposes());
            _step = new ConceptionStep(_settlers, Pregnancies, Calendar, definition, conditions, roll);
        }

        public PregnancyTable Pregnancies { get; } = new();

        public NeedsDouble Needs { get; } = new();

        public HomesDouble Homes { get; } = new();

        public bool IsExtinct => new ExtinctionState(_settlers).IsExtinct;

        public static World OfCouples(int count, long rate, ulong seed = Seed)
        {
            var world = new World(rate, seed);
            for (var index = 0; index < count; index++)
            {
                world.Couple();
            }

            return world;
        }

        // Born that many natural years (1,461 / 4 days each) before the start of the game.
        public SettlerId Add(Sex sex, int ageYears = 25, Orientation orientation = Orientation.Heterosexual) =>
            _settlers.Add(new NewSettler(
                sex, orientation, new NameRef(NameList.Neutral, 0), new Ratio(-1_461 * ageYears, 4)));

        public (SettlerId Mother, SettlerId Father) Couple(bool manFirst = false)
        {
            var first = Add(manFirst ? Sex.Male : Sex.Female);
            var second = Add(manFirst ? Sex.Female : Sex.Male);
            Join(first, second);
            return manFirst ? (second, first) : (first, second);
        }

        public void Join(SettlerId one, SettlerId other)
        {
            _settlers.SetPartner(one, other);
            _settlers.SetPartner(other, one);
        }

        public void Die(SettlerId settler) =>
            _settlers.MarkDeceased(settler, new Death(new Ratio(0, 1), new Ratio(25, 1), 0));

        public void Run(long completedSteps, params SettlerId[] drawnToDie) => _step.Run(completedSteps, drawnToDie);

        public void RunDays(int days)
        {
            for (var day = 0; day < days; day++)
            {
                Run(FirstDayClose + (day * StepsPerDay));
            }
        }

        private static List<AgePoint> Table(long start, long full, long decline, long end) =>
        [
            new(new Ratio(start, 1), new Ratio(0, 1)),
            new(new Ratio(full, 1), new Ratio(1, 1)),
            new(new Ratio(decline, 1), new Ratio(1, 1)),
            new(new Ratio(end, 1), new Ratio(0, 1)),
        ];
    }
}
