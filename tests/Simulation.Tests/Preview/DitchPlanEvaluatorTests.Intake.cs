using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Preview;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 015d: the intake is a depth under the shore, which the preview turns into a bed.
/// </summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int Intake = 3_000;
    private const int ChosenDepth = 5_000;

    // Shore at 10.00, trench at 9.00, depth 0.5 and intake 0.3.
    [Fact]
    public void Evaluate_AnIntakeInAMouth_IsMeasuredFromTheShore()
    {
        var world = WithHoles(0);

        var preview = Assert.Single(world.Evaluate(Levelled(Intake)));

        AssertBeds(preview, first: Ground - Intake, rest: Ground - ChosenDepth);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_AnIntakeWithoutAMouth_IsMeasuredFromTheGroundOfTheFirstFace()
    {
        var world = new World();

        var preview = Assert.Single(world.Evaluate(Levelled(Intake)));

        AssertBeds(preview, first: Ground - Intake, rest: Ground - ChosenDepth);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // The ground rises between both ends, so the whole bed runs level with them: 1.6 m deep at its depth, 1.4 m with
    // the intake raised.
    [Fact]
    public void Evaluate_ARaisedIntake_SavesATraceThatIsTooDeepWithoutIt()
    {
        var world = new World(height: cell => cell.Value % Side is >= 1 and <= 7 ? Ground + 11_000 : Ground);
        Assert.Null(Assert.Single(world.Evaluate(Levelled(intake: null))).Order);

        var preview = Assert.Single(world.Evaluate(Levelled(Intake)));

        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    private static DitchTrace Levelled(int? intake) =>
        Trace(Straight(), Standard with { DepthUnits = ChosenDepth }) with
        {
            Slope = new Ratio(0, 1),
            IntakeDepthUnits = intake,
        };

    private static void AssertBeds(DitchTracePreview preview, int first, int rest)
    {
        Assert.NotEmpty(preview.Levels);
        Assert.Equal(first, preview.Levels[0].Bed.Units);
        Assert.All(preview.Levels.Skip(1), level => Assert.Equal(rest, level.Bed.Units));
    }
}
