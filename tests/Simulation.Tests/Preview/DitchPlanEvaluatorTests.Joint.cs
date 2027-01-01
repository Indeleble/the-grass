using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 015i: a ditch that continues a built one takes its bed at the joint (CE-104).
/// </summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int OldBed = LevelBed;

    // Row 5, cells 4 to 8: the built ditch of most cases, with its tips at both.
    private static Stroke Middle() => Line(new(9_000, 11_000), new(17_000, 11_000));

    // Cells 0 to 4 and 8 to 12: what carries on from each tip of the middle one.
    private static Stroke WestOfTheMiddle() => Line(new(1_000, 11_000), new(9_000, 11_000));

    private static Stroke EastOfTheMiddle() => Line(new(17_000, 11_000), new(25_000, 11_000));

    // Cells 4 to 12: what carries on from the east tip of the western one.
    private static Stroke LongEast() => Line(new(9_000, 11_000), new(25_000, 11_000));

    [Theory]
    [InlineData(DepthUnits, true)]
    [InlineData(DepthUnits, false)]
    [InlineData(8_000, true)]
    [InlineData(8_000, false)]
    public void Evaluate_ContinuingABuiltDitchByEitherTip_TakesItsBedAtTheJoint(int depth, bool eastwards)
    {
        var world = new World();
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(FlatTrace(eastwards ? EastOfTheMiddle() : WestOfTheMiddle(), depth)));

        Assert.Equal(OldBed, BedAt(preview, Shape.EastFace(Cell(eastwards ? 8 : 3, 5))));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_JoinedAtItsHighSide_TheRestOfTheBedFollowsTheGround()
    {
        var world = new World(height: cell => cell.Value % Side >= 11 ? Ground - 2_000 : Ground);
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(FlatTrace(EastOfTheMiddle(), 8_000)));

        // The second face is its depth under the ground, and the last two under the lower ground.
        const int Flat = Ground - 8_000;
        Assert.Equal(
            [OldBed, Flat, Flat - 2_000, Flat - 2_000], preview.Levels.Select(level => level.Bed.Units));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2_000, 40)]
    public void Evaluate_JoinedAtItsLowSide_ComesDownFromTheHighSideJustEnough(int slopeMillionths, int fallPerFace)
    {
        var world = new World(height: cell => cell.Value % Side >= 10 ? Ground + 3_000 : Ground);
        BuildFlat(world, WestOfTheMiddle(), LevelDepth);
        var trace = FlatTrace(LongEast(), DepthUnits) with { Slope = new Ratio(slopeMillionths, 1_000_000) };

        var preview = Assert.Single(world.Evaluate(trace));

        Assert.Equal(Shape.EastFace(Cell(4, 5)), preview.Levels[^1].Face);
        Assert.Equal(
            Enumerable.Range(0, 8).Select(face => OldBed + (fallPerFace * (7 - face))),
            preview.Levels.Select(level => level.Bed.Units));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_ABranchHalfwayAlongADitch_KeepsItsOwnDepth()
    {
        var world = new World();
        BuildFlat(world, LongEast(), LevelDepth);
        var branch = Line(new(17_000, 11_000), new(17_000, 21_000));

        var preview = Assert.Single(world.Evaluate(FlatTrace(branch, DepthUnits)));

        AssertLevel(preview, Ground - DepthUnits);
    }

    [Fact]
    public void Evaluate_ATipInAHole_IsAMouthAndNotAJoint()
    {
        var world = new World();
        BuildFlat(world, Middle(), LevelDepth);
        world.Water.Add(Cell(8, 5));

        var preview = Assert.Single(world.Evaluate(FlatTrace(EastOfTheMiddle(), DepthUnits)));

        AssertLevel(preview, Ground - DepthUnits);
    }

    [Fact]
    public void Evaluate_WithTheIntakeChosen_TheIntakeRulesOverTheJoint()
    {
        var world = new World();
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(
            FlatTrace(EastOfTheMiddle(), 8_000) with { IntakeDepthUnits = Intake }));

        AssertBeds(preview, first: Ground - Intake, rest: Ground - 8_000);
    }

    // With a river at one end and the higher field at the other it would come out level by itself.
    [Fact]
    public void Evaluate_ContinuingADitch_DoesNotComeOutLevelByItself()
    {
        var world = BetweenTheEnds(holeWest: true, holeEast: false, eastRise: LevelDepth);
        BuildFlat(world, EastOfTheMiddle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(Unsloped()));

        Assert.False(preview.IsLevel);
        Assert.Equal(Ground, preview.Levels[0].Bed.Units);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // 5 cm under the ground is the least intake: nearer, or above it, there is nothing to match.
    [Theory]
    [InlineData(OldBed + 500, OldBed)]
    [InlineData(OldBed + 490, OldBed + 490 - DepthUnits)]
    public void Evaluate_AnOldBedTooNearTheNewGround_IsNotMatched(int newGround, int firstBed)
    {
        var world = new World(height: cell => cell.Value % Side >= 9 ? newGround : Ground);
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(FlatTrace(EastOfTheMiddle(), DepthUnits)));

        Assert.Equal(firstBed, preview.Levels[0].Bed.Units);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // The far end as high as the joint, higher (joint at the low side) and lower (joint at the high side).
    [Theory]
    [InlineData(Ground + 11_000)]
    [InlineData(Ground + 15_000)]
    [InlineData(Ground + 10_000)]
    public void Evaluate_MatchingWithACutPastTheMost_SaysTooDeep(int farGround)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            >= 11 => farGround,
            >= 8 => Ground + 11_000,
            _ => Ground,
        });
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(FlatTrace(EastOfTheMiddle(), DepthUnits)));

        Assert.Equal(DitchReasons.TooDeep, Assert.Single(preview.Findings).Reason);
        Assert.Null(preview.Order);
    }

    [Fact]
    public void Evaluate_BetweenTwoDitchesAtDifferentHeights_MatchesTheHigherOne()
    {
        var world = new World();
        BuildFlat(world, WestOfTheMiddle(), LevelDepth);
        BuildFlat(world, EastOfTheMiddle(), 8_000);

        var preview = Assert.Single(world.Evaluate(FlatTrace(Middle(), DepthUnits)));

        Assert.Equal(OldBed, BedAt(preview, Shape.EastFace(Cell(4, 5))));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // Over a hollow, the way that starts away from the joint digs less but gets to it below the old bed.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_WithBothEndsAsHigh_TakesTheWayWithoutAStepThoughItDigsMore(bool eastwards)
    {
        var hollow = Cell(eastwards ? 10 : 2, 5);
        var world = new World(height: cell => cell == hollow ? Ground - 3_000 : Ground);
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(
            FlatTrace(eastwards ? EastOfTheMiddle() : WestOfTheMiddle(), DepthUnits)));

        Assert.Equal(OldBed, BedAt(preview, Shape.EastFace(Cell(eastwards ? 8 : 3, 5))));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // The bed of the western one is above the ground of the new one, or 4.9 cm under it.
    [Theory]
    [InlineData(Ground + 4_000)]
    [InlineData(Ground + 2_510)]
    public void Evaluate_WithTheHighJointOutOfReach_MatchesTheLowOne(int westGround)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            <= 4 => westGround,
            <= 6 => Ground + 1_000,
            _ => Ground,
        });
        BuildFlat(world, WestOfTheMiddle(), 2_000);
        BuildFlat(world, EastOfTheMiddle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(FlatTrace(Middle(), DepthUnits)));

        Assert.Equal(Shape.EastFace(Cell(7, 5)), preview.Levels[^1].Face);
        AssertLevel(preview, OldBed);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_AtLevelChosen_TheLevelRulesOverTheJoint()
    {
        var world = new World();
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(
            FlatTrace(EastOfTheMiddle(), DepthUnits) with { AtLevel = true }));

        Assert.True(preview.IsLevel);
        AssertLevel(preview, Ground - DepthUnits);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_ContinuingADitchOfTheSamePlan_TakesItsBedToo()
    {
        var world = new World();

        var plan = world.EvaluatePlan(FlatTrace(Middle(), LevelDepth), FlatTrace(EastOfTheMiddle(), DepthUnits));

        AssertLevel(plan.Traces[1], OldBed);
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    // What the buttons of the intake start from: it does not depend on what the player has chosen since.
    [Theory]
    [InlineData(null, null)]
    [InlineData(Intake, null)]
    [InlineData(Intake, false)]
    [InlineData(null, true)]
    public void Evaluate_ContinuingADitch_TellsTheIntakeThatMeetsIt(int? chosen, bool? atLevel)
    {
        var world = new World();
        BuildFlat(world, Middle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(
            FlatTrace(EastOfTheMiddle(), DepthUnits) with { IntakeDepthUnits = chosen, AtLevel = atLevel }));

        Assert.Equal(LevelDepth, preview.JointIntakeUnits);
    }

    // The first touch of the buttons, 5 cm up or down from the intake that meets the joint.
    [Theory]
    [InlineData(true, 0, 6_500)]
    [InlineData(false, 0, 6_500)]
    [InlineData(true, 10_000, 6_500)]
    [InlineData(false, 10_000, 6_500)]
    [InlineData(true, 10_000, DepthUnits)]
    [InlineData(false, 10_000, DepthUnits)]
    public void Evaluate_WithBothEndsAsHigh_TheChosenIntakeGoesWhereTheOneOfTheJointWas(
        bool eastwards, int slopeMillionths, int depth)
    {
        var world = new World();
        BuildFlat(world, Middle(), LevelDepth);
        var trace = FlatTrace(eastwards ? EastOfTheMiddle() : WestOfTheMiddle(), depth) with
        {
            Slope = new Ratio(slopeMillionths, 1_000_000),
        };
        var untouched = Assert.Single(world.Evaluate(trace));

        Assert.All(new[] { -500, 500 }, step =>
        {
            var chosen = untouched.JointIntakeUnits!.Value + step;
            var preview = Assert.Single(world.Evaluate(trace with { IntakeDepthUnits = chosen }));

            Assert.Equal(
                (untouched.Levels[0].Face, Ground - chosen),
                (preview.Levels[0].Face, preview.Levels[0].Bed.Units));
            Assert.NotNull(preview.Order);
        });
    }

    // The joint is at the low side, and the fall of seven faces is on the way.
    [Theory]
    [InlineData(null)]
    [InlineData(Intake)]
    public void Evaluate_JoinedAtItsLowSide_TellsTheIntakeAtTheHighSide(int? chosen)
    {
        var world = new World(height: cell => cell.Value % Side >= 10 ? Ground + 3_000 : Ground);
        BuildFlat(world, WestOfTheMiddle(), LevelDepth);

        var preview = Assert.Single(world.Evaluate(FlatTrace(LongEast(), DepthUnits) with
        {
            Slope = new Ratio(2_000, 1_000_000),
            IntakeDepthUnits = chosen,
        }));

        Assert.Equal(3_000 + LevelDepth - (40 * 7), preview.JointIntakeUnits);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Intake)]
    public void Evaluate_WithNothingToContinue_TellsNoIntakeOfAJoint(int? chosen)
    {
        var world = new World();
        BuildFlat(world, LongEast(), LevelDepth);
        var branch = Line(new(17_000, 11_000), new(17_000, 21_000));

        var preview = Assert.Single(world.Evaluate(
            FlatTrace(branch, DepthUnits) with { IntakeDepthUnits = chosen }));

        Assert.Null(preview.JointIntakeUnits);
    }

    // The chosen intake goes to the ditch with the high end of the trace, and the joint is that of the other.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_AcrossAHole_TellsTheIntakeOnlyOfTheDitchThatTakesTheChosenOne(bool isJoinedAtTheHighEnd)
    {
        var westRise = isJoinedAtTheHighEnd ? 1_000 : -1_000;
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            8 => Ground - HoleDepth,
            <= 6 => Ground + westRise,
            _ => Ground,
        });
        world.Water.Add(Cell(8, 5));
        BuildFlat(world, WestOfTheMiddle(), LevelDepth);

        var previews = world.Evaluate(FlatTrace(LongEast(), DepthUnits));

        Assert.Equal(2, previews.Length);
        Assert.Equal(isJoinedAtTheHighEnd ? 1 : 0, previews.Count(preview => preview.JointIntakeUnits is not null));
    }

    private static DitchTrace FlatTrace(Stroke stroke, int depth) =>
        Trace(stroke, Standard with { DepthUnits = depth }) with { Slope = new Ratio(0, 1) };

    private static void BuildFlat(World world, Stroke stroke, int depth) => Assert.True(world.Send(
        BuildDitches.TraceOf(
            stroke, 0, Standard with { DepthUnits = depth }, new Ratio(0, 1), [], FacesOf(stroke))).Applied);

    private static int BedAt(DitchTracePreview preview, FaceIndex face) =>
        preview.Levels.Single(level => level.Face == face).Bed.Units;
}
