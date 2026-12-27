using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 112: the hours of preparing stockpiles depend on their room at each moment, so what was
// seen of a road is compared without them (trace tools, rule 4).
public sealed class RoadStockpilePreparationTests
{
    private const long HourMs = 3_600_000;

    private static readonly RoadPlan Plan = new([Line(100_000)]);

    // Two parts, each with its own hours, to add up.
    private static readonly RoadPlan TwoSections = new([Line(100_000), Line(140_000)]);

    // The second crosses the first, so that each is split into two pieces.
    private static readonly RoadPlan CrossingSections = new([Line(100_000), Across(60_000)]);

    private static RoadPlan PlanNamed(string name) => name switch
    {
        "two_sections" => TwoSections,
        "crossing_sections" => CrossingSections,
        _ => Plan,
    };

    [Theory]
    [InlineData("one_section", 0, 8)]
    [InlineData("one_section", 8, 16)]
    [InlineData("one_section", 8, 0)]
    [InlineData("two_sections", 8, 16)]
    [InlineData("crossing_sections", 8, 16)]
    public void Build_SeenWithAnotherForecastOfStockpiles_IsAccepted(string planName, int seenHours, int hours)
    {
        var (game, orders) = Game();
        var plan = PlanNamed(planName);
        orders.StockpilePreparation = new Duration(seenHours * HourMs);
        var seen = game.Preview(plan).Fingerprint();
        orders.StockpilePreparation = new Duration(hours * HourMs);

        var outcome = Assert.Single(game.ConfirmInOneStep((plan, seen)));

        Assert.True(outcome.Applied);
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(8, 16)]
    public void MoveNode_SeenWithAnotherForecastOfStockpiles_IsAccepted(int seenHours, int hours)
    {
        var (game, orders) = Game();
        Assert.True(game.Build(Plan).Applied);
        var node = game.NodeAt(new(80_000, 100_000));
        var to = new Mm2(90_000, 110_000);
        orders.StockpilePreparation = new Duration(seenHours * HourMs);
        var seen = game.PreviewMove(node, to).Fingerprint();
        orders.StockpilePreparation = new Duration(hours * HourMs);

        var outcome = game.Move(node, to, seen);

        Assert.True(outcome.Applied);
    }

    [Fact]
    public void Build_SeenWithOtherEarthworks_IsRejectedAsChanged()
    {
        var (game, orders) = Game();
        orders.StockpilePreparation = new Duration(8 * HourMs);
        var seen = game.Preview(Plan).Fingerprint();
        orders.Earthworks += new Duration(1);

        var outcome = Assert.Single(game.ConfirmInOneStep((Plan, seen)));

        Assert.False(outcome.Applied);
        Assert.Equal(RejectionReasons.ResultChanged, outcome.Reason);
    }

    [Fact]
    public void Preview_WithStockpilesToPrepare_ShowsTheirHoursInTheCost()
    {
        var (game, orders) = Game();
        var without = WorkOf(game);
        orders.StockpilePreparation = new Duration(8 * HourMs);

        Assert.Equal(without + (8 * HourMs), WorkOf(game));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void AddCost_WithAPartNotComparedOutsideTheAmount_Throws(long notCompared) => Assert.Throws<ArgumentOutOfRangeException>(
        () => new PlanEvaluation().AddCost(RoadPlanCosts.Work, 10, notCompared));

    private static RoadPlanSection Line(int z) => Section(new(40_000, z), new(80_000, z));

    private static RoadPlanSection Across(int x) => Section(new(x, 80_000), new(x, 120_000));

    private static RoadPlanSection Section(Mm2 from, Mm2 to) =>
        new(new Stroke([new(from), new(to)], [default(Primitive)]), 4_000);

    private static long WorkOf(CurveNodeGame game) =>
        game.Preview(Plan).Costs.Single(cost => cost.ItemId == RoadPlanCosts.Work).Amount;

    private static (CurveNodeGame Game, CurveNodeGame.AcceptingOrders Orders) Game()
    {
        var orders = new CurveNodeGame.AcceptingOrders();

        return (new CurveNodeGame(ordersOn: _ => orders), orders);
    }
}
