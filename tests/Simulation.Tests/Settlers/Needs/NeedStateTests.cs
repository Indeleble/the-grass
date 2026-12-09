using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>States, lowest need and work efficiency (story necesidades-004: CA-12, CA-13, CA-56, CA-94, CA-97).</summary>
public sealed class NeedStateTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int Warmth = 3;

    [Theory]
    [InlineData("30.001", NeedState.Covered)]
    [InlineData("30", NeedState.Urgent)]
    [InlineData("15.001", NeedState.Urgent)]
    [InlineData("15", NeedState.Deprived)]
    [InlineData("0.001", NeedState.Deprived)]
    [InlineData("0", NeedState.Exhausted)]
    public void StateOf_LevelsAroundTheThresholds_GiveTheStateOfTheBoundary(string level, NeedState expected)
    {
        Assert.Equal(expected, States().StateOf(Water, Ratio.ParseDecimal(level)));
    }

    [Fact]
    public void StateOf_EachNeedUsesItsOwnThresholds()
    {
        var states = new NeedStates(Needs() with
        {
            Needs = [Level(0, "20", "10", "0.6"), Level(1, "40", "5", "0.6")],
        });

        Assert.Equal(
            (NeedState.Covered, NeedState.Urgent),
            (states.StateOf(0, Ratio.ParseDecimal("25")), states.StateOf(1, Ratio.ParseDecimal("25"))));
    }

    [Theory]
    [InlineData("15", "10", "5", "100", "0.6")]
    [InlineData("100", "100", "10", "100", "0.7")]
    [InlineData("100", "100", "100", "15", "0.7")]
    [InlineData("100", "100", "100", "100", "1")]
    [InlineData("16", "30", "100", "100", "1")]
    [InlineData("0", "0", "0", "0", "0.6")]
    public void FactorOf_TheWorstOfTheNeedsInShortage_IsTheEfficiency(
        string water, string food, string rest, string warmth, string expected)
    {
        var factor = Efficiency().FactorOf(Levels(water, food, rest, warmth));

        Assert.Equal(Ratio.ParseDecimal(expected), factor);
    }

    [Fact]
    public void FactorOf_WaterInShortageAndFoodCovered_IsSixTenths()
    {
        Assert.Equal(Ratio.ParseDecimal("0.6"), Efficiency().FactorOf(Levels("15", "100", "100", "100")));
    }

    [Fact]
    public void FactorOf_IsPublishedThroughTheReadPort()
    {
        IWorkEfficiencySource port = new FixedEfficiency(Ratio.ParseDecimal("0.6"));

        Assert.Equal(Ratio.ParseDecimal("0.6"), port.FactorOf(new SettlerId(1)));
    }

    [Theory]
    [InlineData("100", "20", "100", "100", Food)]
    [InlineData("100", "100", "0", "10", Rest)]
    [InlineData("100", "10", "5", "100", Rest)]
    [InlineData("100", "0", "0", "100", Food)]
    [InlineData("100", "10", "10", "10", Food)]
    [InlineData("100", "100", "100", "100", Water)]
    [InlineData("10", "10", "10", "10", Water)]
    public void Lowest_MostSeriousStateThenLowestLevelThenDeclarationOrder_Wins(
        string water, string food, string rest, string warmth, int expected)
    {
        Assert.Equal(expected, States().Lowest(Levels(water, food, rest, warmth)));
    }

    [Fact]
    public void Lowest_ASeriousStateBeatsALowerLevelInALessSeriousState_OfDifferentThresholds()
    {
        var states = new NeedStates(Needs() with
        {
            Needs = [Level(0, "30", "15", "0.6"), Level(1, "80", "40", "0.6")],
        });

        Assert.Equal(1, states.Lowest(Levels("20", "35")));
    }

    [Fact]
    public void Lowest_IgnoresConditions()
    {
        var states = new NeedStates(Needs() with { Needs = [Level(0, "30", "15", "0.6"), Condition(1)] });

        Assert.Equal(0, states.Lowest(Levels("100", "0")));
    }

    private static NeedStates States() => new(Needs());

    private static WorkEfficiency Efficiency() => new(Needs());

    private static Ratio[] Levels(params string[] levels) =>
        levels.Select(level => Ratio.ParseDecimal(level)).ToArray();

    private static NeedsDefinition Needs() => new(
        [
            Level(Water, "30", "15", "0.6"),
            Level(Food, "30", "15", "0.6"),
            Level(Rest, "30", "15", "0.7"),
            Level(Warmth, "30", "15", "0.7"),
        ],
        InitialLevel: Ratio.ParseDecimal("100"),
        RestRecoveryPerHour: default,
        WorkdayMaxHours: default,
        WorkdayDefaultStartSecond: 0,
        WorkdayDefaultEndSecond: 0,
        MealFractionBeforeBreak: default);

    private static NeedDefinition Level(int id, string urgent, string shortage, string factor) => new(
        id, "need" + id, NeedKind.Level, default, default, Ratio.ParseDecimal(urgent), Ratio.ParseDecimal(shortage),
        Ratio.ParseDecimal(factor), null, new NeedSource(NeedSourceKind.None, string.Empty), default);

    private static NeedDefinition Condition(int id) => new(
        id, "condition" + id, NeedKind.Condition, default, default, default, default, default, null,
        new NeedSource(NeedSourceKind.None, string.Empty), default);

    private sealed class FixedEfficiency(Ratio factor) : IWorkEfficiencySource
    {
        public Ratio FactorOf(SettlerId settler) => factor;
    }
}
