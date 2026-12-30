using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 042, findings of its review (previa-r1156-rampa): what is near the ramp of the access.
public sealed partial class FootbridgeAccessTests
{
    private const int BankFoot = End + 3_000;

    // H1: past where the ground crosses the ramp, the road follows the ground, which is too steep here.
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Road_WhoseRampMeetsABank_IsNotBuildable(int bankMetres)
    {
        var bank = TestTerrain.Of((x, _) => x > BankFoot ? bankMetres * Metre : 0);

        var part = AccessOver(bank, Metre / 2);

        Assert.Contains(RoadPlanReasons.SlopeTooSteep, part.Reasons.Select(reason => reason.Code));
    }

    // H2: the ramp of a deck 1 m up is 3.7 m long, and that of the junction starts at its foot. The platform of the
    // junction reaches 2.75 m from its node.
    [Theory]
    [InlineData(Metre, 7_000)]
    [InlineData(Metre, 8_000)]
    [InlineData(Metre, 12_000)]
    [InlineData(6_600, 5_500)]
    public void Road_ThatCrossesAnotherPastItsRamp_IsBuildable(int height, int crossingMm)
    {
        var world = CrossedWorld(TestTerrain.Flat, height, crossingMm);

        AssertBuildable(Assert.Single(Evaluate(Plan(Road(End, End + 20_000)), world).Parts));
        AssertBuildable(Assert.Single(Evaluate(Plan(Road(End + 20_000, End)), world).Parts));
    }

    // H2: 5 % along and across.
    [Fact]
    public void Road_ThatCrossesAnotherPastItsRamp_OnAHillside_IsBuildable()
    {
        var hillside = TestTerrain.Of((x, z) => (x - End + z - Z) / 2);
        var world = CrossedWorld(hillside, Metre, 8_000);

        AssertBuildable(Assert.Single(Evaluate(Plan(Road(End, End + 20_000)), world).Parts));
    }

    // H2: the ramp does not fit before the junction.
    [Theory]
    [InlineData(Metre, 3_000)]
    [InlineData(Metre, 6_000)]
    [InlineData(Metre / 2, 4_300)]
    public void Road_ThatCrossesAnotherBeforeItsRampEnds_IsNotBuildable(int height, int crossingMm)
    {
        var world = CrossedWorld(TestTerrain.Flat, height, crossingMm);

        var part = Assert.Single(Evaluate(Plan(Road(End, End + 20_000)), world).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
    }

    // H3: 25 % across a road of 3 m leaves its edges 0.375 m from the ground, with no ramp and with one.
    [Theory]
    [InlineData(1_300)]
    [InlineData(1_400)]
    public void Road_FromADeckAlmostFlush_IsAsFreeOfTheGroundAsFromAHigherOne(int height)
    {
        var hillside = TestTerrain.Of((_, z) => (z - Z) * 5 / 2);
        var plan = Plan(Road(End, End + 20_000) with { WidthMm = 3_000 });

        AssertBuildable(Assert.Single(Evaluate(plan, World(hillside, (height, End))).Parts));
    }

    // H4: 0.66 m need 2.46 m of ramp, and the node is 2.1 m away, between two samples.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Road_WhoseRampDoesNotReachANodeBetweenTwoSamples_IsNotBuildable(bool isTowardsTheDeck)
    {
        var world = CrossedWorld(TestTerrain.Flat, 6_600, 2_100);
        var plan = Plan(isTowardsTheDeck ? Road(End + 20_000, End) : Road(End, End + 20_000));

        var part = Assert.Single(Evaluate(plan, world).Parts);
        var node = isTowardsTheDeck ? 20_000 - 2_100 : 2_100;

        Assert.Contains(RoadPlanReasons.SlopeTooSteep, part.Reasons.Select(reason => reason.Code));
        Assert.Equal(0, HeightsOf(plan, world)(node));
    }

    // H4: the platform of the junction reaches the end of the deck, 2.5 m from its node, and leaves a step there.
    [Theory]
    [InlineData(Metre / 2, 2_500, false)]
    [InlineData(Metre / 2, 2_500, true)]
    [InlineData(6_600, 2_500, false)]
    [InlineData(6_600, 2_500, true)]
    [InlineData(2_000, 2_500, false)]
    [InlineData(Metre / 2, 2_000, false)]
    [InlineData(Metre / 2, 2_700, true)]
    [InlineData(-Metre / 2, 2_500, false)]
    public void Road_WhoseJunctionReachesTheDeckAtAnotherHeight_IsNotBuildable(
        int height, int crossingMm, bool isTowardsTheDeck)
    {
        var part = AccessThatCrosses(TestTerrain.Flat, height, crossingMm, isTowardsTheDeck);

        Assert.Contains(RoadPlanReasons.RampTooSteep, part.Reasons.Select(reason => reason.Code));
    }

    // H4: flush, or within the step of a sample at the limit (0.134 m), which already touches the ground.
    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(1_300, false)]
    [InlineData(1_300, true)]
    public void Road_WhoseJunctionReachesADeckOnTheGround_IsBuildable(int height, bool isTowardsTheDeck) =>
        AssertBuildable(AccessThatCrosses(TestTerrain.Flat, height, 2_500, isTowardsTheDeck));

    // H4: 10 % along the road, whose platform is as tilted as the ground.
    [Fact]
    public void Road_WhoseJunctionReachesADeckFlushWithAHillside_IsBuildable()
    {
        var hillside = TestTerrain.Of((x, _) => x - End);

        AssertBuildable(AccessThatCrosses(hillside, 0, 2_500, isTowardsTheDeck: false));
    }

    // H5: the deck is level across and the platform as tilted as the ground, so an edge can leave a step the axis
    // does not: 0.75 m from it, the tilt across adds to the height of the deck.
    [Theory]
    [InlineData(0, 25, false)]
    [InlineData(0, 25, true)]
    [InlineData(0, -25, false)]
    [InlineData(0, -25, true)]
    [InlineData(1_300, 20, false)]
    [InlineData(1_300, 20, true)]
    [InlineData(-1_300, 20, false)]
    public void Road_WhoseJunctionLeavesAStepAtAnEdgeOfTheDeck_IsNotBuildable(
        int height, int acrossPercent, bool isTowardsTheDeck)
    {
        var part = AccessThatCrosses(SideSlope(acrossPercent), height, 2_500, isTowardsTheDeck);

        Assert.Contains(RoadPlanReasons.RampTooSteep, part.Reasons.Select(reason => reason.Code));
    }

    // H5: 0.075 m at the edges.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Road_WhoseJunctionReachesADeckFlushWithASideSlope_IsBuildable(bool isTowardsTheDeck) =>
        AssertBuildable(AccessThatCrosses(SideSlope(10), 0, 2_500, isTowardsTheDeck));

    // H5: wherever the platform reaches the deck, the step allowed is the same on the axis and on both edges.
    [Theory]
    [InlineData(2_000, false)]
    [InlineData(2_000, true)]
    [InlineData(2_500, false)]
    [InlineData(2_500, true)]
    [InlineData(2_700, false)]
    [InlineData(2_700, true)]
    public void StepOffADeck_OnAnySideSlope_IsAllowedUpToThatOfASample(int crossingMm, bool isTowardsTheDeck)
    {
        const int allowed = (int)((long)FifteenDegreesPpm * SampleMm / 100_000);
        int[] heights = [-3_000, -1_300, -600, 0, 600, 1_300, 3_000];
        var cases = heights.SelectMany(_ => Enumerable.Range(-5, 11), (height, i) => (Height: height, Across: i * 5));

        Assert.All(cases, one =>
        {
            var part = AccessThatCrosses(SideSlope(one.Across), one.Height, crossingMm, isTowardsTheDeck);
            var step = Math.Abs(one.Height) + (Math.Abs(one.Across) * Width / 2 / 10);

            Assert.Equal(
                step > allowed, part.Reasons.Any(reason => reason.Code == RoadPlanReasons.RampTooSteep));
        });
    }

    private static ITerrainReader SideSlope(int acrossPercent) =>
        TestTerrain.Of((_, z) => (z - Z) * acrossPercent / 10);

    private static PlanPart AccessThatCrosses(
        ITerrainReader terrain, int height, int crossingMm, bool isTowardsTheDeck)
    {
        var road = isTowardsTheDeck ? Road(End + 20_000, End) : Road(End, End + 20_000);

        return Assert.Single(Evaluate(Plan(road), CrossedWorld(terrain, height, crossingMm)).Parts);
    }

    private static PlanPart AccessOver(ITerrainReader terrain, int height) =>
        Assert.Single(Evaluate(Plan(Road(End, End + 20_000)), World(terrain, (height, End))).Parts);

    // The footbridge and a built road across the way of its access.
    private static RoadTestWorld CrossedWorld(ITerrainReader terrain, int height, int crossingMm)
    {
        var network = NetworkWith((height, End));
        var ground = new GroundSurface(terrain);
        var (from, to) = (new Mm2(End + crossingMm, Z - 20_000), new Mm2(End + crossingMm, Z + 20_000));
        var id = network.AddSection(new(
            network.AddRoad(), NodeAt(from), NodeAt(to), Dirt, Width, RoadPlanMode.Straight,
            RoadProfileMode.FollowTerrain,
            new Stroke([new StrokePoint(from), new StrokePoint(to)], [default(Primitive)])));
        network.Transition(id, RoadSectionState.UnderConstruction);
        network.Transition(id, RoadSectionState.Built);

        return new(network, terrain);

        RoadNodeId NodeAt(Mm2 at) => network.AddNode(at, ground.AtNode(at).HeightTenthMm);
    }
}
