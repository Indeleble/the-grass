using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 015e: a ditch born from a cut is not left higher than the one that was cut where
/// they touch (CE-102).</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int Shallower = 3_000;
    private const int Deeper = 8_000;

    // The east tip of the middle one, where it is cut and the next one starts.
    private static readonly Mm2 CutAt = new(17_000, 11_000);

    [Theory]
    [InlineData(Shallower, OldBed)]
    [InlineData(LevelDepth, OldBed)]
    [InlineData(Deeper, Ground - Deeper)]
    public void Evaluate_AfterACut_TheLimitIsNotAnEquality(int depth, int bed)
    {
        var world = new World();

        var plan = world.EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), depth));

        AssertLevel(plan.Traces[1], bed);
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    // The ground falls or rises to the east of the shared point.
    [Theory]
    [InlineData(-2_000, 0)]
    [InlineData(-2_000, 2_000)]
    [InlineData(3_000, 0)]
    [InlineData(3_000, 2_000)]
    public void Evaluate_AfterACut_WithTheSharedPointAtEitherSide_IsNotHigherThere(int rise, int slopeMillionths)
    {
        var world = new World(height: cell => cell.Value % Side >= 11 ? Ground + rise : Ground);
        var next = FromTheCut(EastOfTheMiddle(), Shallower) with { Slope = new Ratio(slopeMillionths, 1_000_000) };

        var plan = world.EvaluatePlan(Cut(), next);

        Assert.Equal(OldBed, BedAt(plan.Traces[1], Shape.EastFace(Cell(8, 5))));
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    [Fact]
    public void Evaluate_AfterTwoCuts_EachIsComparedWithTheOneBeforeItAlreadyWorkedOut()
    {
        var world = new World();
        var third = FlatTrace(Line(new(25_000, 11_000), new(29_000, 11_000)), Shallower) with
        {
            CutFrom = new(1, new(25_000, 11_000)),
            AtLevel = true,
        };

        var plan = world.EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), Deeper), third);

        AssertLevel(plan.Traces[2], Ground - Deeper);
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    [Fact]
    public void Evaluate_ATraceThatIsNotBornFromACut_HasNoLimit()
    {
        var world = new World();

        var plan = world.EvaluatePlan(Cut(), FlatTrace(EastOfTheMiddle(), Shallower) with { AtLevel = true });

        AssertLevel(plan.Traces[1], Ground - Shallower);
    }

    [Theory]
    [InlineData(Shallower, OldBed)]
    [InlineData(Deeper, Ground - Deeper)]
    public void Evaluate_AfterACut_AtOneHeight_TakesTheLowerOfTheTwoBeds(int depth, int bed)
    {
        var world = new World();

        var plan = world.EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), depth) with { AtLevel = true });

        Assert.True(plan.Traces[1].IsLevel);
        AssertLevel(plan.Traces[1], bed);
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    [Fact]
    public void Evaluate_AfterACut_PastTheDeepestCut_IsRefusedAsTooDeep()
    {
        var world = new World(height: cell => cell.Value % Side is 10 or 11 ? Ground + 12_000 : Ground);

        var plan = world.EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), Shallower) with { AtLevel = true });

        Assert.Equal(DitchReasons.TooDeep, Assert.Single(plan.Traces[1].Findings).Reason);
        Assert.Null(plan.Command);
    }

    [Fact]
    public void Evaluate_AfterACut_WithTheIntakeChosen_TheIntakeRules()
    {
        var world = new World();

        var plan = world.EvaluatePlan(
            Cut(), FromTheCut(EastOfTheMiddle(), Shallower) with { IntakeDepthUnits = Intake });

        Assert.Equal(Ground - Intake, plan.Traces[1].Levels[0].Bed.Units);
    }

    // The cut point is in the water: both are cut at its shore, and each has a mouth there.
    [Fact]
    public void Evaluate_ACutInAMouth_StillLimits()
    {
        var world = new World();
        world.Water.Add(Cell(8, 5));

        var plan = world.EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), Shallower));

        Assert.All(plan.Traces[1].Levels, level => Assert.Equal(OldBed, level.Bed.Units));
    }

    // Reopening the one that was cut and finishing it again leaves it after the one born from it.
    [Fact]
    public void Evaluate_WithTheOneThatWasCutLaterInThePlan_GivesTheSame()
    {
        var world = new World();
        var next = FlatTrace(EastOfTheMiddle(), Shallower) with { CutFrom = new(1, CutAt), AtLevel = true };

        var plan = world.EvaluatePlan(next, Cut());

        AssertLevel(plan.Traces[0], OldBed);
        Assert.Equal(0, plan.Traces[0].Source);
        Assert.Equal(1, plan.Traces[1].Source);
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    // The one that was cut, reopened by the cut and drawn on: it turns there, or comes back to it as a ring. The shared
    // point is then halfway along it, or both its ends.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_WithTheOneThatWasCutDrawnOn_TheLimitIsItsLowestBedAtTheSharedPoint(bool isRing)
    {
        var world = new World();
        var cut = Sloped(FlatTrace(isRing ? RingFromTheCut() : TurnAtTheCut(), LevelDepth));

        var plan = world.EvaluatePlan(cut, FromTheCut(EastOfTheMiddle(), Shallower));

        FaceIndex[] touching =
        [
            Shape.EastFace(Cell(7, 5)), Shape.EastFace(Cell(8, 5)), Shape.SouthFace(Cell(8, 4)),
            Shape.SouthFace(Cell(8, 5)),
        ];
        var lowest = plan.Traces[0].Levels.Where(level => touching.Contains(level.Face)).Min(level => level.Bed.Units);
        Assert.Equal(lowest, BedAt(plan.Traces[1], Shape.EastFace(Cell(8, 5))));
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    // The one born from the cut, reopened and drawn on past the shared point, falling along it.
    [Fact]
    public void Evaluate_WithTheOneBornFromTheCutDrawnOn_IsLimitedWhereItPassesTheSharedPoint()
    {
        var world = new World();
        var through = Path(new(17_000, 1_000), CutAt, new(25_000, 11_000));

        var plan = world.EvaluatePlan(Cut(), Sloped(FromTheCut(through, Shallower)));

        Assert.Equal(OldBed, BedAt(plan.Traces[1], Shape.SouthFace(Cell(8, 4))));
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    // CE-103: cut in the river, the new one goes up to a higher field, and its only mouth is at its low end.
    [Theory]
    [InlineData(LevelDepth)]
    [InlineData(Deeper)]
    public void Evaluate_ACutInTheRiver_StillComesOutLevelByItself(int depth)
    {
        var world = RiverAtTheCut();

        var plan = world.EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), depth));

        Assert.True(plan.Traces[1].IsLevel);
        AssertLevel(plan.Traces[1], Ground - depth);
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    [Fact]
    public void Evaluate_ACutInTheRiver_ComesOutLevelUnderTheLimit()
    {
        var plan = RiverAtTheCut().EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), Shallower));

        Assert.True(plan.Traces[1].IsLevel);
        AssertLevel(plan.Traces[1], OldBed);
    }

    // What the buttons of the intake start from.
    [Fact]
    public void Evaluate_ACutInTheRiver_TellsTheIntakeOfTheLimit()
    {
        var world = new World(height: cell => cell == Cell(8, 5) ? Ground - HoleDepth : Ground);
        world.Water.Add(Cell(8, 5));

        var plan = world.EvaluatePlan(Cut(), FromTheCut(EastOfTheMiddle(), Shallower));

        Assert.Equal(LevelDepth, plan.Traces[1].JointIntakeUnits);
    }

    private static World RiverAtTheCut()
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            8 => Ground - HoleDepth,
            >= 11 => Ground + LevelDepth,
            _ => Ground,
        });
        world.Water.Add(Cell(8, 5));

        return world;
    }

    private static Stroke TurnAtTheCut() => Path(new(9_000, 11_000), CutAt, new(17_000, 21_000));

    private static Stroke RingFromTheCut() =>
        Path(CutAt, new(9_000, 11_000), new(9_000, 21_000), new(17_000, 21_000), CutAt);

    private static Stroke Path(params Mm2[] points) =>
        new([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);

    // 4 cm of fall per face of two metres.
    private static DitchTrace Sloped(DitchTrace trace) => trace with { Slope = new Ratio(2, 100) };

    private static DitchTrace Cut() => FlatTrace(Middle(), LevelDepth);

    private static DitchTrace FromTheCut(Stroke stroke, int depth) =>
        FlatTrace(stroke, depth) with { CutFrom = new(0, CutAt) };
}
