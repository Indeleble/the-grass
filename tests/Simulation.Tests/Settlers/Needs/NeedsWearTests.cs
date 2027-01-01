using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>Wear of water, food and rest per step (story necesidades-002: CA-02, CA-03, CA-04, CA-05, CA-14).</summary>
public sealed class NeedsWearTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int Warmth = 3;
    private const int StepsPerHour = 60;

    private static readonly SettlerId Settler = new(1);

    [Theory]
    [InlineData(Water, "4")]
    [InlineData(Food, "52")]
    public void Worn_AnAdultForADayWithoutServing_LosesTheDailyWear(int need, string expected)
    {
        var wear = WearFor("30");

        Assert.Equal(Ratio.ParseDecimal(expected), AfterSteps(wear, need, "100", 24 * StepsPerHour, asleep: false));
    }

    [Fact]
    public void Worn_OneStepOfSixtySeconds_LosesAFifteenthOfAPointOfWater()
    {
        var wear = WearFor("30");

        var level = wear.Worn(Water, Ratio.ParseDecimal("100"), Settler, asleep: false);

        Assert.Equal(new Ratio(1499, 15), level);
    }

    [Fact]
    public void Worn_SixtyStepsOfSixtySeconds_LoseExactlyAnHourOfWear()
    {
        var wear = WearFor("30");

        Assert.Equal(Ratio.ParseDecimal("96"), AfterSteps(wear, Water, "100", StepsPerHour, asleep: false));
    }

    [Theory]
    [InlineData("13", "76")]
    [InlineData("14", "52")]
    public void Worn_FoodForADay_DependsOnTheStageOfTheAge(string age, string expected)
    {
        var wear = WearFor(age);

        Assert.Equal(Ratio.ParseDecimal(expected), AfterSteps(wear, Food, "100", 24 * StepsPerHour, asleep: false));
    }

    // pruebas.md CA-04 says 0.033333 and 0.066667, which is twice F1 for food (2 points/h: 1/30 and 1/60 per
    // step, as its own 24 h figures 76 and 52 need). [PREGUNTA: aplicada la recomendada: F1 manda.]
    [Theory]
    [InlineData("13.999", 5999, 60)]
    [InlineData("14", 2999, 30)]
    public void Worn_OneStepAroundTheEndOfChildhood_LosesTheWearOfItsStage(string age, long numerator, long denominator)
    {
        var wear = WearFor(age);

        Assert.Equal(new Ratio(numerator, denominator), wear.Worn(Food, Ratio.ParseDecimal("100"), Settler, asleep: false));
    }

    [Theory]
    [InlineData("13")]
    [InlineData("30")]
    public void Worn_RestForSixteenHoursAwake_IsTheSameForAChildAndAnAdult(string age)
    {
        var wear = WearFor(age);

        Assert.Equal(Ratio.ParseDecimal("36"), AfterSteps(wear, Rest, "100", 16 * StepsPerHour, asleep: false));
    }

    [Fact]
    public void Worn_RestWhileAsleep_DoesNotWear()
    {
        var wear = WearFor("30");

        Assert.Equal(Ratio.ParseDecimal("36"), AfterSteps(wear, Rest, "36", 8 * StepsPerHour, asleep: true));
    }

    [Fact]
    public void Worn_WarmthWithoutFixedWear_IsLeftToTheColdOfTheDay()
    {
        var wear = WearFor("30");

        Assert.Equal(Ratio.ParseDecimal("100"), AfterSteps(wear, Warmth, "100", StepsPerHour, asleep: false));
    }

    [Fact]
    public void Worn_ALevelBelowTheWearOfAStep_StopsAtZero()
    {
        var wear = WearFor("30");

        Assert.Equal(Ratio.ParseDecimal("0"), wear.Worn(Water, Ratio.ParseDecimal("0.01"), Settler, asleep: false));
    }

    [Fact]
    public void Worn_TwoSettlersOfDifferentAge_DoNotDependOnTheOrderOfTheCalls()
    {
        var ages = new FixedAges(Ratio.ParseDecimal("13"));
        ages.Set(new SettlerId(2), Ratio.ParseDecimal("30"));
        var wear = WearWith(ages);
        var level = Ratio.ParseDecimal("100");

        var childFirst = (wear.Worn(Food, level, Settler, false), wear.Worn(Food, level, new SettlerId(2), false));
        var adultFirst = (wear.Worn(Food, level, new SettlerId(2), false), wear.Worn(Food, level, Settler, false));

        Assert.Equal(childFirst, (adultFirst.Item2, adultFirst.Item1));
    }

    private static Ratio AfterSteps(NeedsWear wear, int need, string start, int steps, bool asleep)
    {
        var level = Ratio.ParseDecimal(start);
        for (var step = 0; step < steps; step++)
        {
            level = wear.Worn(need, level, Settler, asleep);
        }

        return level;
    }

    private static NeedsWear WearFor(string ageYears) => WearWith(new FixedAges(Ratio.ParseDecimal(ageYears)));

    private static NeedsWear WearWith(FixedAges ages) =>
        new(Needs(), new LifeStageResolver(Lifecycle(), new FakeDeclineAges()), ages, new Ratio(1, StepsPerHour));

    private static NeedsDefinition Needs() => new(
        [
            Level(0, "water", "4", scales: true),
            Level(1, "food", "2", scales: true),
            Level(2, "rest", "4", scales: false) with { Source = new NeedSource(NeedSourceKind.Activity, "sleep") },
            Level(3, "warmth", "0", scales: false),
            new NeedDefinition(
                4, "shelter", NeedKind.Condition, default, default, default, default, default, null,
                new NeedSource(NeedSourceKind.None, string.Empty), default),
        ],
        InitialLevel: Ratio.ParseDecimal("100"),
        RestRecoveryPerHour: Ratio.ParseDecimal("12.5"),
        WorkdayMaxHours: Ratio.ParseDecimal("10"),
        WorkdayDefaultStartSecond: 0,
        WorkdayDefaultEndSecond: 0,
        MealFractionBeforeBreak: Ratio.ParseDecimal("0.5625"),
        ChildConsumptionFactor: Ratio.ParseDecimal("0.5"));

    private static NeedDefinition Level(int id, string textId, string wearPerHour, bool scales) => new(
        id, textId, NeedKind.Level, Ratio.ParseDecimal(wearPerHour), default, default, default, default, null,
        new NeedSource(NeedSourceKind.None, string.Empty), default, scales);

    private static LifecycleDefinition Lifecycle() => new(
        Stages:
        [
            new LifeStage(LifeStageId.Childhood, Ratio.ParseDecimal("0")),
            new LifeStage(LifeStageId.Adolescence, Ratio.ParseDecimal("0.7")),
            new LifeStage(LifeStageId.Adulthood, Ratio.ParseDecimal("1")),
            new LifeStage(LifeStageId.Maturity, Ratio.ParseDecimal("1")),
            new LifeStage(LifeStageId.OldAge, Ratio.ParseDecimal("1")),
        ],
        ChildhoodEndAgeYears: Ratio.ParseDecimal("14"),
        AdolescenceEndAgeYears: Ratio.ParseDecimal("17"),
        MortalityByAge: [],
        Health: new HealthRisk(default, default, default, default),
        DeprivationRiskFactor: default,
        Pairs: new PairRules(default, default, default, default),
        Conception: new ConceptionRules(default, default, default),
        FemaleFertilityByAge: [],
        MaleFertilityByAge: [],
        FemaleProbability: default,
        Orientation: new OrientationWeights(default, default, default),
        Funerary: new FuneraryRules(default, []), MortalityFreeUntilAgeYears: default);

    private sealed class FakeDeclineAges : IDeclineAges
    {
        public Ratio DeclineStartAgeYears { get; } = Ratio.ParseDecimal("46");

        public Ratio StrongDeclineAgeYears { get; } = Ratio.ParseDecimal("56");
    }

    private sealed class FixedAges(Ratio defaultAge) : ISettlerAgeSource
    {
        private readonly Dictionary<SettlerId, Ratio> _byId = [];

        public void Set(SettlerId settler, Ratio age) => _byId[settler] = age;

        public Ratio AgeYearsOf(SettlerId settler) => _byId.GetValueOrDefault(settler, defaultAge);
    }
}
