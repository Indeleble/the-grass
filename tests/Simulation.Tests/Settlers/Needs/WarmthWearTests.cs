using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Wear of warmth with the cold of the day (story necesidades-003: CA-05 warmth, CA-08, CA-09, CA-10, CA-44,
/// CA-74, CA-76 without wood, CA-79, CA-100). Burning wood and the night fire are story 007.
/// </summary>
public sealed class WarmthWearTests
{
    private const int StepsPerHour = 60;
    private const int StepsPerDay = 24 * StepsPerHour;
    private const int WakeStep = 6 * StepsPerHour;
    private const int SleepStep = 22 * StepsPerHour;

    private static readonly SettlerId Settler = new(1);
    private static readonly Ratio Full = Ratio.ParseDecimal("100");

    [Theory]
    [InlineData(3, "95.8")]
    [InlineData(9, "99.4")]
    [InlineData(10, "100")]
    [InlineData(12, "100")]
    public void Worn_AnHourAwakeWithAPlace_LosesTheWearOfTheColdOfTheDay(long celsius, string expected)
    {
        var level = Awake(Degrees(celsius), hasPlace: true, steps: StepsPerHour);

        Assert.Equal(Ratio.ParseDecimal(expected), level);
    }

    [Theory]
    [InlineData(3, "93.7")]
    [InlineData(-5, "86.5")]
    public void Worn_AnHourAwakeWithoutAPlace_LosesTheWearTimesTheOpenAirFactor(long celsius, string expected)
    {
        var level = Awake(Degrees(celsius), hasPlace: false, steps: StepsPerHour);

        Assert.Equal(Ratio.ParseDecimal(expected), level);
    }

    // CA-05, the part that story 002 left open: the warmth of a child wears as an adult's does.
    [Fact]
    public void Worn_SixteenHoursAwakeAtThreeDegrees_LeaveThirtyTwoPointEight()
    {
        Assert.Equal(Ratio.ParseDecimal("32.8"), Awake(Degrees(3), hasPlace: true, steps: 16 * StepsPerHour));
    }

    [Fact]
    public void Worn_MinusTenWithAPlace_ReachesZeroAtStep500()
    {
        Assert.Equal(500, StepsUntilEmpty(Degrees(-10), hasPlace: true, firstStepOfTheDay: WakeStep));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(12)]
    public void Worn_ThirtyDaysWithoutCold_KeepTheWarmthAtOneHundred(long celsius)
    {
        var wear = WearWith(Degrees(celsius));
        var cold = wear.ColdOfTheDay(Settler);
        var level = Full;

        for (var step = 0; step < 30 * StepsPerDay; step++)
        {
            level = wear.Worn(level, cold, hasPlace: false, asleep: IsAsleep(step));
        }

        Assert.Equal(Full, level);
    }

    [Fact]
    public void Worn_OpenAirAtSixPointTwoWithoutWood_ReachesZeroAtStep2235()
    {
        var source = new FixedCold(new Ratio(62, 10));

        Assert.Equal(2235, StepsUntilEmpty(source, hasPlace: false, firstStepOfTheDay: WakeStep));
    }

    [Fact]
    public void Worn_AsleepAtHome_DoesNotWear()
    {
        var wear = WearWith(Degrees(-10));

        Assert.Equal(Full, wear.Worn(Full, wear.ColdOfTheDay(Settler), hasPlace: true, asleep: true));
    }

    [Fact]
    public void ColdOfTheDay_TwoHomesInTheSameCellAndOneInTheNext_ShareTheMinimumOfTheirCell()
    {
        var wear = WearWith(TwoCells());

        Assert.Equal(wear.ColdOfTheDay(new SettlerId(1)), wear.ColdOfTheDay(new SettlerId(2)));
        Assert.Equal(new Ratio(8, 1), wear.ColdOfTheDay(new SettlerId(1)));
        Assert.Equal(new Ratio(11, 1), wear.ColdOfTheDay(new SettlerId(3)));
    }

    [Fact]
    public void ColdOfTheDay_AMinimumAboveComfort_IsZero()
    {
        Assert.Equal(Ratio.ParseDecimal("0"), WearWith(Degrees(25)).ColdOfTheDay(Settler));
    }

    [Fact]
    public void Worn_TwoSettlers_DoNotDependOnTheOrderOfTheCalls()
    {
        var wear = WearWith(TwoCells());

        var firstThenThird = (Step(wear, 1), Step(wear, 3));
        var thirdThenFirst = (Step(wear, 3), Step(wear, 1));

        Assert.Equal(firstThenThird, (thirdThenFirst.Item2, thirdThenFirst.Item1));
    }

    private static CellCold TwoCells() => new(
        new Dictionary<SettlerId, int> { [new SettlerId(1)] = 7, [new SettlerId(2)] = 7, [new SettlerId(3)] = 8 },
        new Dictionary<int, Ratio> { [7] = new Ratio(2, 1), [8] = new Ratio(-1, 1) });

    private static Ratio Step(WarmthWear wear, long settler)
    {
        var id = new SettlerId(settler);
        return wear.Worn(Full, wear.ColdOfTheDay(id), hasPlace: false, asleep: false);
    }

    private static bool IsAsleep(int stepOfTheWorld)
    {
        var step = stepOfTheWorld % StepsPerDay;
        return step >= SleepStep || step < WakeStep;
    }

    private static int StepsUntilEmpty(IHomeColdSource source, bool hasPlace, int firstStepOfTheDay)
    {
        var wear = WearWith(source);
        var cold = wear.ColdOfTheDay(Settler);
        var level = Full;
        var steps = 0;
        while (level > default(Ratio) && steps < StepsPerDay * 10)
        {
            level = wear.Worn(level, cold, hasPlace, asleep: IsAsleep(firstStepOfTheDay + steps));
            steps++;
        }

        return steps;
    }

    private static Ratio Awake(IHomeColdSource source, bool hasPlace, int steps)
    {
        var wear = WearWith(source);
        var cold = wear.ColdOfTheDay(Settler);
        var level = Full;
        for (var step = 0; step < steps; step++)
        {
            level = wear.Worn(level, cold, hasPlace, asleep: false);
        }

        return level;
    }

    private static FixedCold Degrees(long celsius) => new(new Ratio(celsius, 1));

    private static WarmthWear WearWith(IHomeColdSource source) =>
        new(Needs(), source, new Ratio(1, StepsPerHour));

    private static NeedsDefinition Needs() => new(
        [],
        InitialLevel: Full,
        RestRecoveryPerHour: Ratio.ParseDecimal("12.5"),
        WorkdayMaxHours: Ratio.ParseDecimal("10"),
        WorkdayDefaultStartSecond: 0,
        WorkdayDefaultEndSecond: 0,
        MealFractionBeforeBreak: Ratio.ParseDecimal("0.5625"),
        ChildConsumptionFactor: Ratio.ParseDecimal("0.5"),
        ComfortTemperatureCelsius: Ratio.ParseDecimal("10"),
        WarmthWearPerDegreeHour: Ratio.ParseDecimal("0.6"),
        ShelterlessWarmthFactor: Ratio.ParseDecimal("1.5"));

    private sealed class FixedCold(Ratio celsius) : IHomeColdSource
    {
        public Ratio HomeMinimumCelsiusOf(SettlerId settler) => celsius;
    }

    private sealed class CellCold(Dictionary<SettlerId, int> cellOf, Dictionary<int, Ratio> minimumOf) : IHomeColdSource
    {
        public Ratio HomeMinimumCelsiusOf(SettlerId settler) => minimumOf[cellOf[settler]];
    }
}
