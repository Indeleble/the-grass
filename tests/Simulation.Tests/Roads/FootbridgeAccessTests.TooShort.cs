using System.Linq;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 042c: a road too short to come down from a footbridge says so.
public sealed partial class FootbridgeAccessTests
{
    // CA-H042c-1 and CA-H042c-2: 1 m at 15 degrees is 3 732.05 mm of ramp.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Road_TooShortToComeDown_SaysSoAndHowLongItHasToBe(bool isTowardsTheDeck)
    {
        var road = isTowardsTheDeck ? Road(End + 3_000, End) : Road(End, End + 3_000);

        var part = Assert.Single(Evaluate(Plan(road), World(TestTerrain.Flat, (Metre, End))).Parts);

        AssertTooShort(part, 3_000, 3_733);
    }

    // CA-H042c-2: the need is that of the ground the road goes over, 10 % down here.
    [Fact]
    public void Road_TooShortOverFallingGround_NeedsTheLengthThatGroundAsksFor()
    {
        var falling = TestTerrain.Of((x, _) => End - x);

        var part = Assert.Single(Evaluate(Plan(Road(End, End + 3_000)), World(falling, (Metre, End))).Parts);

        // 1 m closed at 0.267950 - 0.1 a metre.
        AssertTooShort(part, 3_000, 5_955);
    }

    // CA-H042c-3: 30 % and 100 % down, both faster than the ramp.
    [Theory]
    [InlineData(3, 3_000)]
    [InlineData(10, 3_000)]
    [InlineData(3, 20_000)]
    public void Road_OverGroundThatFallsAsFastAsTheRamp_NeedsNoLengthThatWouldDo(int tenthMmPerMm, int lengthMm)
    {
        var falling = TestTerrain.Of((x, _) => x > End ? (End - x) * tenthMmPerMm : 0);
        var plan = Plan(Road(End, End + lengthMm));

        var part = Assert.Single(Evaluate(plan, World(falling, (Metre, End))).Parts);

        AssertTooShort(part, lengthMm, 0);
    }

    // Ground over the deck asks for a ramp up, as long as one down.
    [Fact]
    public void Road_TooShortToComeUp_SaysTheSame()
    {
        var raised = TestTerrain.Of((_, _) => Metre);

        var part = Assert.Single(Evaluate(Plan(Road(End, End + 3_000)), World(raised, (0, End))).Parts);

        AssertTooShort(part, 3_000, 3_733);
    }

    // CA-H042c-5: the order evaluates again and finds the fingerprint of the preview.
    [Fact]
    public void Order_OfARoadTooShort_HasTheReasonAndTheFingerprintOfThePreview()
    {
        var game = new Game();
        var deck = game.Build(game.Footbridge());
        var access = Game.Access(game.Network.Section(deck).Start, new(24_000, RowZ), Ground + Rise, lengthMm: 3_000);

        var (preview, rejection) = game.SendAsShown(access);

        var reason = Assert.Single(
            Assert.Single(preview.Parts).Reasons, reason => reason.Code == RoadPlanReasons.AccessTooShort);
        Assert.Equal(3_000, reason.Parameters[0]);
        Assert.Equal(BuildRoadRejections.NotBuildable, rejection);
    }

    private static void AssertTooShort(PlanPart part, int hasMm, int needsMm)
    {
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.DoesNotContain(RoadPlanReasons.SlopeTooSteep, part.Reasons.Select(reason => reason.Code));
        var reason = Assert.Single(part.Reasons, reason => reason.Code == RoadPlanReasons.AccessTooShort);
        Assert.Equal(hasMm, reason.Parameters[0]);
        Assert.InRange(reason.Parameters[1], needsMm == 0 ? 0 : needsMm - 1, needsMm == 0 ? 0 : needsMm + 1);
    }
}
