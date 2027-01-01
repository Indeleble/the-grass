using System.Linq;
using TheGrass.Simulation.Geometry;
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
        var falling = TestTerrain.Of((x, _) => (End - x) * tenthMmPerMm);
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

    // Review of r1181, 1: the ramp does cross the ground, on its last step, and a longer road climbs the same bank.
    [Theory]
    [InlineData(8_000, 3_700, false)]
    [InlineData(8_000, 3_700, true)]
    [InlineData(2 * Metre, 3_500, false)]
    [InlineData(2 * Metre, 3_500, true)]
    public void Road_WhoseRampMeetsABankOnItsLastStep_IsTooSteepAndNotTooShort(
        int bank, int lengthMm, bool isTowardsTheDeck)
    {
        var part = AccessOf(lengthMm, isTowardsTheDeck, World(BankOf(bank), (Metre, End)));

        AssertTooSteep(part);
    }

    // Review of r1181, 1, the other way up: a ramp up that meets a drop on its last step.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Road_WhoseRampUpMeetsADropOnItsLastStep_IsTooSteepAndNotTooShort(bool isTowardsTheDeck)
    {
        var part = AccessOf(3_500, isTowardsTheDeck, World(BankOf(-2 * Metre), (-Metre, End)));

        AssertTooSteep(part);
    }

    // Review of r1181, 1: wherever it says so, no length would do or a longer one than it has.
    [Fact]
    public void Road_ToldItIsTooShort_NeedsNoLengthOrALongerOne()
    {
        int[] heights = [-Metre, -Metre / 2, Metre / 2, Metre, 3 * Metre / 2];
        int[] banks = [-4 * Metre, -2 * Metre, -8_000, 0, 5_000, 8_000, 2 * Metre, 4 * Metre];
        var tooShort = (
            from height in heights
            from bank in banks
            let world = World(BankOf(bank), (height, End))
            from lengthMm in Enumerable.Range(0, 17).Select(i => 2_000 + (i * 250))
            from isTowardsTheDeck in Either
            from reason in AccessOf(lengthMm, isTowardsTheDeck, world).Reasons
            where reason.Code == RoadPlanReasons.AccessTooShort
            select (height, bank, lengthMm, Needed: reason.Parameters[1])).ToList();

        Assert.NotEmpty(tooShort);
        Assert.DoesNotContain(tooShort, one => one.Needed != 0 && one.Needed <= one.lengthMm);
    }

    // Review of r1181, 2: the road goes on in another section of the plan, so it is not its end that is short.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Road_ThatGoesOnInAnotherSectionOfThePlan_IsTooSteepAndNotTooShort(bool isAccessFirst)
    {
        var (access, rest) = (Road(End, End + 3_000), Road(End + 3_000, End + 20_000));
        var plan = isAccessFirst ? Plan(access, rest) : Plan(rest, access);

        var part = Evaluate(plan, World(TestTerrain.Flat, (Metre, End))).Parts[isAccessFirst ? 0 : 1];

        AssertTooSteep(part);
    }

    // Review of r1181, 2: it ends in a T on another section of the plan, or crosses it before the ground.
    [Theory]
    [InlineData(3_000, 3_000, false)]
    [InlineData(3_000, 3_000, true)]
    [InlineData(3_400, 2_100, false)]
    [InlineData(3_400, 2_100, true)]
    public void Road_ThatMeetsAnotherOfThePlanBeforeTheGround_IsNotTooShort(
        int lengthMm, int meetingMm, bool isTowardsTheDeck)
    {
        var x = End + meetingMm;
        var across = Road(End, x) with
        {
            Stroke = new([new StrokePoint(new(x, Z - 20_000)), new StrokePoint(new(x, Z + 20_000))], [default(Primitive)]),
        };
        var access = isTowardsTheDeck ? Road(End + lengthMm, End) : Road(End, End + lengthMm);

        var part = Evaluate(Plan(access, across), World(TestTerrain.Flat, (Metre, End))).Parts[0];

        AssertTooSteep(part);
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

    // Level up to 3 m from the deck, and from 5 m on at its height.
    private static ITerrainReader BankOf(int height) => TestTerrain.Of((x, _) => x > End + 4_000 ? height : 0);

    private static PlanPart AccessOf(int lengthMm, bool isTowardsTheDeck, IWorldReaders world)
    {
        var road = isTowardsTheDeck ? Road(End + lengthMm, End) : Road(End, End + lengthMm);

        return Assert.Single(Evaluate(Plan(road), world).Parts);
    }

    private static void AssertTooSteep(PlanPart part)
    {
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.DoesNotContain(RoadPlanReasons.AccessTooShort, part.Reasons.Select(reason => reason.Code));
        Assert.Contains(RoadPlanReasons.SlopeTooSteep, part.Reasons.Select(reason => reason.Code));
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
