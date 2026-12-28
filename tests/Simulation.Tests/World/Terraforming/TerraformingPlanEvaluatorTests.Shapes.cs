using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story suavizado-del-terreno 002: the order carries the shape of each trench stroke.
public sealed partial class TerraformingPlanEvaluatorTests
{
    [Fact]
    public void CommandOf_TwoTrenchStrokes_GivesTheShapeOfEachWithItsWidthAndBottom()
    {
        var world = new World((_, z) => z < 30 ? Ground : Ground + Metre);
        var narrow = Line(10, 14, Row, 2_000, depth: Metre);
        var wide = Line(30, 40, 40, 6_000, depth: 2 * Metre);

        var shapes = world.CommandOf(Trench(narrow, wide)).Shapes;

        Assert.Collection(
            shapes,
            shape =>
            {
                Assert.Equal(narrow.Points, shape.Axis);
                Assert.Equal(2_000, shape.WidthMm);
                Assert.Equal(new Elevation(Ground - Metre), shape.Bottom);
                Assert.Empty(shape.Pieces);
            },
            shape =>
            {
                Assert.Equal(wide.Points, shape.Axis);
                Assert.Equal(6_000, shape.WidthMm);
                Assert.Equal(new Elevation(Ground - Metre), shape.Bottom);
            });
    }

    // What digs nothing has no shape to draw.
    [Fact]
    public void CommandOf_AStrokeAlreadyAtItsBottom_GivesNoShapeForIt()
    {
        var world = new World((x, _) => x < 20 ? Ground : Ground - (3 * Metre));
        var digs = Line(10, 14, Row, 2_000, depth: Metre);
        var alreadyThere = new TerraformingStroke([Centre(19, 40), Centre(30, 40)], 2_000, 0);
        var beside = Line(30, 40, 50, 2_000, depth: 0);

        var shapes = world.CommandOf(Trench(alreadyThere, digs, beside)).Shapes;

        Assert.Equal(digs.Points, Assert.Single(shapes).Axis);
    }

    [Fact]
    public void CommandOf_ATrench_IsAcceptedAndTheOrderKeepsTheShape()
    {
        var world = new World((_, _) => Ground);
        var stroke = Line(10, 20, Row, 4_000, depth: Metre);

        var order = world.Confirm(world.CommandOf(Trench(stroke)));

        Assert.Equal(stroke.Points, Assert.Single(world.Orders.ShapesOf(order)).Axis);
    }

    [Fact]
    public void CommandOf_AFill_GivesNoShape()
    {
        var world = new World((_, _) => Ground);
        var plan = new TerraformingPlan(
            TerraformingAction.Fill,
            TerraformingForm.Area,
            [new TerraformingStroke([Centre(10, 10), Centre(20, 10), Centre(20, 20)], 0, Ground + Metre)]);

        var command = world.CommandOf(plan);

        Assert.NotEmpty(command.Area);
        Assert.Empty(command.Shapes);
    }
}
