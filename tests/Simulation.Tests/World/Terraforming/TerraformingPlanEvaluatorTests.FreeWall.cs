using System;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story herramientas-de-trazado 088d: the dam, a free wall with one level crown down to the ground.
public sealed partial class TerraformingPlanEvaluatorTests
{
    private const int Stone = 0;
    private const int WallUnitsPerCm3 = 1_000_000;
    private const int MillisecondsPerHour = 3_600_000;

    // CA-100, with the figures of CA-100 of terraforming: 20 m of stone, 2 m high.
    [Fact]
    public void Evaluate_AFreeWallOnFlatGround_IsOneOrderWithTheWallItsMaterialAndItsWork()
    {
        var world = new World((_, _) => Ground);
        var plan = FreeWall(2 * Metre, Stroke(Centre(10, Row), Centre(20, Row)));

        var (evaluation, command) = (world.Evaluate(plan), world.CommandOf(plan));

        Assert.Single(command.Walls);
        Assert.Empty(command.Area);
        Assert.Empty(command.Batch);
        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
        Assert.Equal(
            [
                new PlanCost("terraforming_wall:stone", 20 * WallUnitsPerCm3),
                new PlanCost(TerraformingPlanEvaluator.WorkCost, 160L * MillisecondsPerHour),
            ],
            evaluation.Costs);
    }

    // CA-H088d-1: down into a hollow and up over the crown.
    [Fact]
    public void Evaluate_AFreeWallAcrossAHollow_KeepsOneCrownAndReachesTheGround()
    {
        var world = new World((x, _) => x switch
        {
            >= 16 and <= 20 => Ground - Metre,
            >= 26 => Ground + Metre,
            _ => Ground,
        });
        var plan = FreeWall(Metre, Stroke(Centre(10, Row), Centre(30, Row)));

        var sections = Assert.Single(world.PlannedWallsOf(plan)).Sections;

        Assert.Equal(Enumerable.Range(10, 16).Select(x => Cell(x, Row)), sections.Select(section => section.Cell));
        Assert.All(sections, section => Assert.Equal(Ground + Metre, section.Crown.Units));
        Assert.All(sections, section => Assert.Equal(world.Terrain.Surface(section.Cell), section.Base));
        Assert.Equal(PlanPartClass.Buildable, Assert.Single(world.Evaluate(plan).Parts).Class);
    }

    // CA-H088d-1: the second one starts in a lower hollow.
    [Fact]
    public void CommandOf_TwoStrokes_ShareTheCrownOfTheFirstPointOfTheFirst()
    {
        var world = new World((_, z) => z > Row + 5 ? Ground - Metre : Ground);
        var plan = FreeWall(
            Metre, Stroke(Centre(10, Row), Centre(20, Row)), Stroke(Centre(10, Row + 10), Centre(20, Row + 10)));

        var walls = world.CommandOf(plan).Walls;

        Assert.Equal(2, walls.Length);
        Assert.All(walls, wall => Assert.Equal(new Elevation(Ground + Metre), wall.FlatCrown));
        Assert.Equal(2, world.Evaluate(plan).Parts.Count(part => part.Class == PlanPartClass.Buildable));
    }

    // CA-H088d-1 and CA-118 of terraforming: stone holds 3 m.
    [Theory]
    [InlineData(0, null)]
    [InlineData(Metre / 100, "wall_too_high")]
    public void Evaluate_AFreeWallOverADeepHollow_IsBuildableUpToWhatItsMaterialHolds(int deeper, string? reason)
    {
        var world = new World((x, _) => x is >= 16 and <= 20 ? Ground - (2 * Metre) - deeper : Ground);

        var part = Assert.Single(world.Evaluate(FreeWall(Metre, Stroke(Centre(10, Row), Centre(30, Row)))).Parts);

        Assert.Equal(reason, part.Reasons.SingleOrDefault()?.Code);
        Assert.Equal(reason is null ? PlanPartClass.Buildable : PlanPartClass.NotBuildable, part.Class);
    }

    // CA-H088d-2
    [Fact]
    public void CommandOf_AnotherHeight_MovesTheWholeCrownByTheSame()
    {
        var world = new World((x, _) => Ground - (x * (Metre / 20)));
        var stroke = Stroke(Centre(10, Row), Centre(20, Row), Centre(20, Row + 8));

        var (low, high) = (world.CommandOf(FreeWall(Metre, stroke)).Walls, world.CommandOf(FreeWall(2 * Metre, stroke)).Walls);

        Assert.Equal(2, low.Length);
        Assert.Equal(low.Select(wall => wall.FlatCrown!.Value.Units + Metre), high.Select(wall => wall.FlatCrown!.Value.Units));
        Assert.Equal(low.SelectMany(wall => wall.Cells), high.SelectMany(wall => wall.Cells));
    }

    // CA-H088d-3, and invariant I1: never an exception.
    [Theory]
    [InlineData(0, Stone, "wall_too_low")]
    [InlineData(-Metre, Stone, "wall_too_low")]
    [InlineData(int.MaxValue, Stone, "wall_too_high")]
    [InlineData(Metre, 2, "unknown_wall_material")]
    [InlineData(Metre, 256, "unknown_wall_material")]
    [InlineData(Metre, -1, "unknown_wall_material")]
    public void Evaluate_AFreeWallNoOneCanBuild_SaysWhyInEveryStroke(int height, int material, string reason)
    {
        var world = new World((_, _) => Ground);
        var plan = FreeWall(
            height, Stroke(Centre(10, Row), Centre(20, Row)), Stroke(Centre(10, 40), Centre(20, 40))) with
        {
            WallMaterial = material,
        };

        var evaluation = world.Evaluate(plan);

        Assert.Equal(2, evaluation.Parts.Count);
        Assert.All(evaluation.Parts, part => Assert.Equal(PlanPartClass.NotBuildable, part.Class));
        Assert.All(evaluation.Parts, part => Assert.Equal(reason, Assert.Single(part.Reasons).Code));
        Assert.Empty(evaluation.Costs);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, -1)]
    [InlineData(10, Side)]
    public void Evaluate_AFreeWallThatLeavesTheMap_IsNotBuildableWithNotOnMap(int fromX, int toX)
    {
        var world = new World((_, _) => Ground);

        var part = Assert.Single(world.Evaluate(FreeWall(Metre, Stroke(Centre(fromX, Row), Centre(toX, Row)))).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal("not_on_map", Assert.Single(part.Reasons).Code);
    }

    public static TheoryData<string> WallsThatChangeNothing => ["no points", "one point", "no length"];

    [Theory]
    [MemberData(nameof(WallsThatChangeNothing))]
    public void Evaluate_AFreeWallWithoutLength_ChangesNothing(string name)
    {
        var world = new World((_, _) => Ground);
        var plan = FreeWall(Metre, name switch
        {
            "no points" => new TerraformingStroke(default, CellMm, 0),
            "one point" => Stroke(Centre(10, Row)),
            _ => Stroke(Centre(10, Row), Centre(10, Row)),
        });

        var part = Assert.Single(world.Evaluate(plan).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal(TerraformingPlanEvaluator.PlanChangesNothing, Assert.Single(part.Reasons).Code);
        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(world.CommandOf(plan)));
    }

    // Neither builds anything: one is over the crown all along and the other is already drawn.
    [Fact]
    public void Evaluate_AStrokeOverTheCrownOrAlreadyDrawn_ChangesNothingAndLeavesTheOther()
    {
        var world = new World((_, z) => z > Row + 5 ? Ground + Metre : Ground);
        var wall = Stroke(Centre(10, Row), Centre(20, Row));
        var plan = FreeWall(Metre, wall, Stroke(Centre(10, Row + 10), Centre(20, Row + 10)), wall);

        var parts = world.Evaluate(plan).Parts;

        Assert.Equal(
            [PlanPartClass.Buildable, PlanPartClass.NotBuildable, PlanPartClass.NotBuildable],
            parts.Select(part => part.Class));
        Assert.All(parts.Skip(1), part => Assert.Equal(
            TerraformingPlanEvaluator.PlanChangesNothing, Assert.Single(part.Reasons).Code));
        Assert.Single(world.CommandOf(plan).Walls);
    }

    // The cost of a line at 30° is that of the line, not of its cells: 20 m by 2 m, less what each cell rounds down.
    [Fact]
    public void Evaluate_AFreeWallAtThirtyDegrees_CostsTheLengthOfItsLine()
    {
        var world = new World((_, _) => Ground);
        var start = Centre(10, Row);
        var end = new Mm2(start.X + 17_321, start.Z + 10_000);

        var evaluation = world.Evaluate(FreeWall(2 * Metre, Stroke(start, end)));

        Assert.InRange(CostOf(evaluation, "terraforming_wall:stone"), 19_990_000, 20_010_000);
        Assert.InRange(
            CostOf(evaluation, TerraformingPlanEvaluator.WorkCost),
            159L * MillisecondsPerHour,
            161L * MillisecondsPerHour);
    }

    // A wall drawn over again costs what one stroke of its whole length does, within a cell. The two walls are 1 m
    // short of it: the strip between the centre where the first ends and the edge of the new cell is of the first.
    [Theory]
    [InlineData("10 20, 10 21")]
    [InlineData("10 21 11")]
    [InlineData("11 21 10")]
    public void Evaluate_AFreeWallDrawnOverItself_CostsWhatItMeasuresOnce(string columnsOfEachStroke)
    {
        var world = new World((_, _) => Ground);
        var strokes = columnsOfEachStroke.Split(", ").Select(columns => Stroke(
            [.. columns.Split(' ').Select(x => Centre(int.Parse(x, CultureInfo.InvariantCulture), Row))]));
        var once = world.Evaluate(FreeWall(2 * Metre, Stroke(Centre(10, Row), Centre(21, Row))));

        var again = world.Evaluate(FreeWall(2 * Metre, [.. strokes]));

        foreach (var item in new[] { "terraforming_wall:stone", TerraformingPlanEvaluator.WorkCost })
        {
            var (whole, cell) = (CostOf(once, item), CostOf(once, item) / 11);
            Assert.InRange(CostOf(again, item), whole - cell, whole + cell);
        }
    }

    // ADR-0016 D8: what was evaluated is what is raised.
    [Fact]
    public void CommandOf_AFreeWallConfirmed_GivesTheCellsFacingCrownAndWorkOfTheEvaluation()
    {
        var world = new World((x, _) => Ground - (x * (Metre / 20)));
        var plan = FreeWall(Metre, Stroke(Centre(10, Row), Centre(20, Row), new Mm2(50_000, 57_000)));
        var evaluation = world.Evaluate(plan);
        var planned = world.PlannedWallsOf(plan);

        var order = world.Confirm(world.CommandOf(plan));

        var raised = world.Orders.Walls.Of(order).ToArray().Select(id =>
        {
            world.Orders.Walls.TryGet(id, out var wall);
            return wall;
        }).ToList();
        Assert.Equal(2, raised.Count);
        Assert.Equal(planned.Select(wall => (wall.Facing, wall.FlatCrown, wall.Line)),
            raised.Select(wall => (wall.Facing, wall.FlatCrown, wall.Line)));
        Assert.Equal(planned.SelectMany(wall => wall.Cells), raised.SelectMany(wall => wall.Cells));
        Assert.Equal(
            planned.SelectMany(wall => wall.Sections).Select(section => (section.Cell, section.Base, section.Crown)),
            raised.SelectMany(wall => wall.Sections).Select(section => (section.Cell, section.Base, section.Crown)));
        Assert.Equal(CostOf(evaluation, TerraformingPlanEvaluator.WorkCost), world.Orders.WorkOf(order).Milliseconds);
        Assert.Equal(
            CostOf(evaluation, TerraformingPlanEvaluator.WallCostPrefix + "stone"),
            CommittedEarth.WallNeeds(world.Orders, TerraformingSamples.Parameters, order).Sum(need => need.Quantity));
    }

    private static TerraformingPlan FreeWall(int height, params TerraformingStroke[] strokes) =>
        new(TerraformingAction.FreeWall, TerraformingForm.Line, [.. strokes], Stone, height);

    private static TerraformingStroke Stroke(params Mm2[] points) => new([.. points], CellMm, 0);
}
