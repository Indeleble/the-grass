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
