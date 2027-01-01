using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 015h: a ditch at one height, its depth under the lowest ground it runs on.
/// </summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int LevelDepth = 5_000;
    private const int LevelBed = Ground - LevelDepth;

    // CA-71: the river in the first cell, its shore at 10.00 and the field at 10.50.
    [Fact]
    public void Evaluate_FromTheRiverToAHigherField_ComesOutLevelAtTheDepthUnderTheShore()
    {
        var world = BetweenTheEnds(holeWest: true, holeEast: false, eastRise: LevelDepth);

        var preview = Assert.Single(world.Evaluate(Unsloped()));

        Assert.True(preview.IsLevel);
        AssertLevel(preview, LevelBed);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // CE-103
    [Theory]
    [InlineData(true, false, LevelDepth, true)]
    [InlineData(false, true, LevelDepth, false)]
    [InlineData(true, true, LevelDepth, false)]
    [InlineData(false, false, LevelDepth, false)]
    [InlineData(true, false, 0, false)]
    public void Evaluate_ComesOutLevel_OnlyWithOneMouthAtTheLowerEnd(
        bool holeWest, bool holeEast, int eastRise, bool isLevel)
    {
        var world = BetweenTheEnds(holeWest, holeEast, eastRise);

        var preview = Assert.Single(world.Evaluate(Unsloped()));

        Assert.Equal(isLevel, preview.IsLevel);
    }

    [Theory]
    [InlineData(1_000, null)]
    [InlineData(0, Intake)]
    public void Evaluate_WithTheSlopeOrTheIntakeChosen_DoesNotComeOutLevel(int slopeMillionths, int? intake)
    {
        var world = BetweenTheEnds(holeWest: true, holeEast: false, eastRise: LevelDepth);
        var chosen = Unsloped() with { Slope = new Ratio(slopeMillionths, 1_000_000), IntakeDepthUnits = intake };

        var preview = Assert.Single(world.Evaluate(chosen));

        Assert.False(preview.IsLevel);
    }

    [Fact]
    public void Evaluate_TakenOffByThePlayer_FollowsTheGround()
    {
        var world = BetweenTheEnds(holeWest: true, holeEast: false, eastRise: LevelDepth);

        var preview = Assert.Single(world.Evaluate(Unsloped() with { AtLevel = false }));

        Assert.False(preview.IsLevel);
        Assert.Equal(Ground, preview.Levels[0].Bed.Units);
    }

    [Fact]
    public void Evaluate_Level_UsesNeitherTheIntakeNorTheSlope()
    {
        var world = BetweenTheEnds(holeWest: false, holeEast: false, eastRise: LevelDepth);
        var chosen = Unsloped() with { Slope = Slope, IntakeDepthUnits = Intake, AtLevel = true };

        var preview = Assert.Single(world.Evaluate(chosen));

        AssertLevel(preview, LevelBed);
        Assert.Equal(0, preview.Order!.Value.Slope.Numerator);
        Assert.True(world.Send(preview.Order.Value).Applied);
    }

    // CA-62 without a wall: the hollow sets the whole bed.
    [Fact]
    public void Evaluate_LevelOverAHollow_TakesItFromTheLowestGround()
    {
        var world = new World(height: cell => cell.Value % Side is 4 or 5 ? Ground - 6_000 : Ground);

        var preview = Assert.Single(world.Evaluate(Unsloped() with { AtLevel = true }));

        AssertLevel(preview, Ground - 6_000 - LevelDepth);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // CE-16 and CE-17: three faces, the first from the high side.
    [Theory]
    [InlineData(10_000)]
    [InlineData(LevelDepth)]
    public void Evaluate_LevelWithACutWithinTheMost_IsBuildable(int highest)
    {
        var world = Stairs(highest);

        var preview = Assert.Single(world.Evaluate(ThreeFaces()));

        AssertLevel(preview, LevelBed);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Theory]
    [InlineData(10_010)]
    [InlineData(30_000)]
    public void Evaluate_LevelWithACutPastTheMost_SaysTooDeepAtTheDeepestFace(int highest)
    {
        var world = Stairs(highest);

        var preview = Assert.Single(world.Evaluate(ThreeFaces()));

        var finding = Assert.Single(preview.Findings);
        Assert.Equal((DitchReasons.TooDeep, 0), (finding.Reason, finding.Place));
        Assert.Null(preview.Order);
    }

    // Two faces are too deep, and the deeper one is not the first from the high side.
    [Fact]
    public void Evaluate_LevelWithARidgeUnderTheHighSide_NamesTheDeepestFace()
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            0 or 1 => Ground + 11_000,
            4 or 5 => Ground + 20_000,
            8 => Ground,
            _ => Ground + 1_000,
        });

        var preview = Assert.Single(world.Evaluate(Unsloped() with { AtLevel = true }));

        var finding = Assert.Single(preview.Findings);
        var deepest = preview.Stroke.Points[0].Position.X < preview.Stroke.Points[^1].Position.X ? 4 : 3;
        Assert.Equal((DitchReasons.TooDeep, deepest), (finding.Reason, finding.Place));
    }

    [Fact]
    public void Evaluate_AcrossAHole_EachDitchComesOutByItsOwnEnds()
    {
        var world = WestFieldAndAHole();

        var plan = world.EvaluatePlan(Unsloped());

        Assert.Equal([true, false], plan.Traces.OrderBy(WestEndOf).Select(trace => trace.IsLevel));
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_AcrossAHole_WithTheChoiceOfThePlayer_GivesItToBoth(bool atLevel)
    {
        var world = WestFieldAndAHole();

        var plan = world.EvaluatePlan(Unsloped() with { AtLevel = atLevel });

        Assert.Equal([atLevel, atLevel], plan.Traces.Select(trace => trace.IsLevel));
    }

    // The intake is of one ditch, but choosing it is a choice of the player for the whole trace.
    [Fact]
    public void Evaluate_AcrossAHole_WithTheIntakeChosen_NoneComesOutLevel()
    {
        var world = WestFieldAndAHole(eastRise: LevelDepth);
        Assert.Equal([true, true], world.EvaluatePlan(Unsloped()).Traces.Select(trace => trace.IsLevel));

        var plan = world.EvaluatePlan(Unsloped() with { IntakeDepthUnits = Intake });

        Assert.Equal([false, false], plan.Traces.Select(trace => trace.IsLevel));
    }

    private static DitchTrace Unsloped() => Trace(Straight()) with { Slope = new Ratio(0, 1), Profile = HalfMetreSection };

    private static DitchProfile HalfMetreSection => Standard with { DepthUnits = LevelDepth };

    private static DitchTrace ThreeFaces() =>
        Unsloped() with { Stroke = Line(new(1_000, 11_000), new(7_000, 11_000)), AtLevel = true };

    private static int WestEndOf(DitchTracePreview trace) =>
        int.Min(trace.Stroke.Points[0].Position.X, trace.Stroke.Points[^1].Position.X);

    // Ground at 10.00 to the west and higher from the sixth cell of the trace; a river in either end cell.
    private static World BetweenTheEnds(bool holeWest, bool holeEast, int eastRise)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            0 when holeWest => Ground - HoleDepth,
            8 when holeEast => Ground - HoleDepth,
            >= 5 => Ground + eastRise,
            _ => Ground,
        });
        if (holeWest)
        {
            world.Water.Add(Cell(0, 5));
        }

        if (holeEast)
        {
            world.Water.Add(Cell(8, 5));
        }

        return world;
    }

    private static World Stairs(int highest) => new(height: cell => (cell.Value % Side) switch
    {
        0 => Ground,
        1 => Ground + int.Min(LevelDepth, highest),
        _ => Ground + highest,
    });

    private static World WestFieldAndAHole(int eastRise = 0)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            0 or 1 => Ground + LevelDepth,
            4 => Ground - HoleDepth,
            >= 7 => Ground + eastRise,
            _ => Ground,
        });
        world.Water.Add(Cell(4, 5));

        return world;
    }

    private static void AssertLevel(DitchTracePreview preview, int bed)
    {
        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.All(preview.Levels, level => Assert.Equal(bed, level.Bed.Units));
    }
}
