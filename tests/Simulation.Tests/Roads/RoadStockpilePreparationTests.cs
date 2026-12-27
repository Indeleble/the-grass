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

    private static readonly RoadPlan Plan = new([new RoadPlanSection(
        new Stroke([new(new(40_000, 100_000)), new(new(80_000, 100_000))], [default(Primitive)]), 4_000)]);

    [Theory]
    [InlineData(0, 8)]
    [InlineData(8, 16)]
    [InlineData(8, 0)]
    public void Build_SeenWithAnotherForecastOfStockpiles_IsAccepted(int seenHours, int hours)
    {
        var (game, orders) = Game();
        orders.StockpilePreparation = new Duration(seenHours * HourMs);
        var seen = game.Preview(Plan).Fingerprint();
        orders.StockpilePreparation = new Duration(hours * HourMs);

        var outcome = Assert.Single(game.ConfirmInOneStep((Plan, seen)));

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

    private static long WorkOf(CurveNodeGame game) =>
        game.Preview(Plan).Costs.Single(cost => cost.ItemId == RoadPlanCosts.Work).Amount;

    private static (CurveNodeGame Game, CurveNodeGame.AcceptingOrders Orders) Game()
    {
        var orders = new CurveNodeGame.AcceptingOrders();

        return (new CurveNodeGame(ordersOn: _ => orders), orders);
    }
}
