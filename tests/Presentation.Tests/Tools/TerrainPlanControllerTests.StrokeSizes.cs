using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 100b: the trench is evaluated and sent with the width and depth of each stroke.</summary>
public partial class TerrainPlanControllerTests
{
    private const int CellsPerRow = 4 * TerrainHarness.ChunkSide;
    private const int RowOfTheTrench = 20;
    private const int ColumnOfTheJunction = 25;

    // The last one of the first stroke, which the axis of the second also touches at the junction.
    private const int SharedColumn = 24;
    private const int Ground = TerrainHarness.Ground;
    private const int Metre = TerrainHarness.Metre;

    // CA-H100b-1: a stroke of a single point does not come into the plan.
    [Fact]
    public void AStrokeWidenedHalfway_KeepsItsWidthUpToTheJunction()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Widen(2);
        _game.Plan.PlacePoint(60, 41);
        _game.Plan.FinishStroke();
        _game.Plan.PlacePoint(40, 81);

        var cells = Sent();

        Assert.Equal([RowOfTheTrench], RowsOf(cells, column => column < ColumnOfTheJunction - 1));
        Assert.Equal([19, 20, 21], RowsOf(cells, column => column > ColumnOfTheJunction + 1));
        Assert.DoesNotContain(cells, cell => cell.Cell.Value / CellsPerRow == 40);
    }

    // CA-H100b-2
    [Fact]
    public void ChangingAnOptionWithoutANewPoint_LeavesTheStrokeInProgressAsItWas()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Controller.Frame();
        var version = Controller.View!.Version;

        Widen(2);
        _game.Trench.Deepen();
        Controller.Frame();

        Assert.NotEqual(version, Controller.View!.Version);
        var cells = Sent();
        Assert.Equal([RowOfTheTrench], RowsOf(cells, _ => true));
        Assert.All(cells, cell => Assert.Equal(Ground - Metre, cell.Target.Units));
    }

    // CA-H100b-3 (rule 19, on the flat)
    [Fact]
    public void ADeeperStretch_DigsTheSharedCellsAtTheLowerBottom_EachOnce()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Deepen(4);
        _game.Plan.PlacePoint(60, 41);

        var cells = Sent();

        Assert.All(cells, cell => Assert.Equal(
            ColumnOf(cell) < SharedColumn ? Ground - Metre : Ground - (2 * Metre), cell.Target.Units));
        Assert.Equal(cells.Count, cells.Select(cell => cell.Cell).Distinct().Count());
        Assert.Contains(cells, cell => ColumnOf(cell) < SharedColumn);
        Assert.Contains(cells, cell => ColumnOf(cell) > ColumnOfTheJunction);
    }

    // CA-H100b-4 (rule 19, on a slope): the bottom is measured again from the ground of the junction.
    [Fact]
    public void WideningOnASlope_MeasuresTheBottomFromTheGroundOfTheJunction()
    {
        for (var x = ColumnOfTheJunction; x < 40; x++)
        {
            for (var z = 15; z < 25; z++)
            {
                _game.Hollow.Add((x, z));
            }
        }

        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Widen(1);
        _game.Plan.PlacePoint(60, 41);

        var cells = Sent();

        Assert.All(cells, cell => Assert.Equal(
            ColumnOf(cell) < SharedColumn ? Ground - Metre : Ground - (3 * Metre), cell.Target.Units));
        Assert.Contains(cells, cell => ColumnOf(cell) < SharedColumn);
        Assert.Contains(cells, cell => ColumnOf(cell) >= ColumnOfTheJunction);
    }

    // CA-H100b-5: the outer wedge of the corner is not asked for.
    [Fact]
    public void ACornerAtTheJunction_DigsBothAxes_AndNoCellTwice()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Widen(2);
        _game.Plan.PlacePoint(50, 31);

        var cells = Sent().Select(cell => cell.Cell.Value).ToList();

        var axes = Enumerable.Range(20, 6).Select(x => (RowOfTheTrench * CellsPerRow) + x)
            .Concat(Enumerable.Range(15, 6).Select(z => (z * CellsPerRow) + ColumnOfTheJunction));
        Assert.All(axes, cell => Assert.Contains(cell, cells));
        Assert.Equal(cells.Count, cells.Distinct().Count());
    }

    // CA-H100b-6 (rule 8): the plan that comes back keeps the size each stroke was sent with.
    [Fact]
    public void APlanRejected_ComesBackWithTheSizeOfEachStroke()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Widen(2);
        Deepen(4);
        _game.Plan.PlacePoint(60, 41);
        var sent = Send();
        var ticket = Assert.Single(_game.Orders.Queued).Ticket;
        Widen(1);
        _game.Trench.Shallow();

        _game.Outcomes.Add(new CommandOutcome(ticket, false, WorkOrderRejections.OverlapsWorkOrder, 0));
        _game.Publish();
        Controller.Frame();
        var again = Send();

        Assert.Equal(2, _game.Inbox.Submitted.Count);
        Assert.Equal(sent.Area.AsEnumerable(), again.Area.AsEnumerable());
        Assert.Equal(sent.Fingerprint, again.Fingerprint);
    }

    // CA-H100b-7: the region holds the widest stroke of the plan, although the option is narrow again.
    [Fact]
    public void TheDeclaredRegion_HoldsAStrokeWiderThanTheOption()
    {
        var (plan, trench, controller) = RegionScene();
        for (var i = 0; i < 9; i++)
        {
            trench.Widen();
        }

        plan.PlacePoint(40, 58);
        plan.PlacePoint(50, 58);
        plan.FinishStroke();
        for (var i = 0; i < 9; i++)
        {
            trench.Narrow();
        }

        Assert.Contains(9, controller.DeclareRegion());
    }

    // CA-H100b-7: the region also holds the current width, for what is about to be drawn.
    [Fact]
    public void TheDeclaredRegion_HoldsTheCurrentWidth_WiderThanEveryStroke()
    {
        var (plan, trench, controller) = RegionScene();
        plan.PlacePoint(40, 58);
        plan.PlacePoint(50, 58);
        plan.FinishStroke();

        for (var i = 0; i < 9; i++)
        {
            trench.Widen();
        }

        Assert.Contains(9, controller.DeclareRegion());
    }

    private static (ToolPlan Plan, TrenchOptions Trench, TerrainPlanController Controller) RegionScene()
    {
        var plan = new ToolPlan(1000);
        var selector = new ToolSelector(new ToolPlan(1000), plan, RoadToolInputTests.Profiles());
        selector.Select(ToolKind.Terrain);
        var trench = new TrenchOptions(plan, TrenchOptionsTests.Limits);
        var tool = new TerrainTool(plan, trench, selector.Options(ToolKind.Terrain));
        var world = new TerrainToolWorld(
            new TerraformingPlanEvaluator(new SubstrateCatalogue([], [])), _ => null!, TerrainHarness.Shape, 0)
        {
            NewExecutor = () => new InlinePreviewExecutor(),
        };
        var controller = new TerrainPlanController(
            tool, new CaptureBuilder(TerrainHarness.Shape, marginChunks: 0, fillDepths: 2),
            new OrderTracker(new TerrainHarness.FakeInbox()), world);
        return (plan, trench, controller);
    }

    // CA-H100b-9
    [Fact]
    public void AStrokeCutByTheOption_IsAnsweredInTwoParts()
    {
        _game.Publish();
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Widen(1);
        _game.Plan.PlacePoint(60, 41);

        Controller.Frame();

        Assert.Equal(2, Controller.View!.Evaluation!.Parts.Count);
    }

    private static int ColumnOf(TargetCell cell) => cell.Cell.Value % CellsPerRow;

    private static int[] RowsOf(IEnumerable<TargetCell> cells, System.Func<int, bool> column) =>
        [.. cells.Where(cell => column(ColumnOf(cell))).Select(cell => cell.Cell.Value / CellsPerRow).Distinct().Order()];

    private void Widen(int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            _game.Trench.Widen();
        }
    }

    private void Deepen(int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            _game.Trench.Deepen();
        }
    }

    private ConfirmWorkOrderCommand Send()
    {
        Controller.Frame();
        Controller.Confirm();
        Controller.Frame();
        return (ConfirmWorkOrderCommand)_game.Inbox.Submitted[^1];
    }

    private List<TargetCell> Sent() => [.. Send().Area];
}
