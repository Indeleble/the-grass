using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 042: a road that follows the terrain leaves the end of a deck in a ramp. A footbridge 20 m long ends
// at x = 80 m; the road goes east from there. Heights are in tenths of a millimetre, over ground at zero.
public sealed partial class FootbridgeAccessTests
{
    private const int Width = 1_500;
    private const int Dirt = 0;
    private const int Deck = 1;
    private const int Z = 101_000;
    private const int End = 80_000;
    private const int Metre = 10_000;
    private const int FifteenDegreesPpm = 267_950;
    private const int TenDegreesPpm = 176_327;
    private const int SampleMm = 500;

    private static readonly RoadPlanRules Rules = FootbridgeRules(RoadRulesOfData.Rules, Deck);

    // CA-H042-1.
    [Fact]
    public void Road_FromADeckOneMetreUp_RampsDownToTheGround()
    {
        var world = World(TestTerrain.Flat, (Metre, End));
        var plan = Plan(Road(End, End + 20_000));

        var part = Assert.Single(Evaluate(plan, world).Parts);
        var height = HeightsOf(plan, world);

        AssertBuildable(part);
        Assert.Equal(Metre, height(0));
        Assert.InRange(FootOf(height), 3_232, 4_232);
        AssertNoSteeperThan(FifteenDegreesPpm, height, 20_000);
    }

    // CA-H042-2.
    [Fact]
    public void Road_FromADeckHalfAMetreUp_IsOnTheGroundTwoMetresOn()
    {
        var world = World(TestTerrain.Flat, (Metre / 2, End));

        var height = HeightsOf(Plan(Road(End, End + 20_000)), world);

        Assert.Equal(0, height(2_000));
    }

    // CA-H042-3: 5 % across.
    [Fact]
    public void Road_FromADeckOnASideSlope_IsBuildable()
    {
        var hillside = TestTerrain.Of((_, z) => (z - Z) / 2);

        var part = Assert.Single(Evaluate(Plan(Road(End, End + 20_000)), World(hillside, (Metre / 2, End))).Parts);

        AssertBuildable(part);
    }

    // CA-H042-4: past its foot, rule 3 still holds. 80 % across from x = 90 m.
    [Fact]
    public void Road_PastTheFootOfTheRamp_KeepsToTheGround()
    {
        var hillside = TestTerrain.Of((x, z) => x > 90_000 ? (z - Z) * 8 : 0);

        var part = Assert.Single(Evaluate(Plan(Road(End, End + 20_000)), World(hillside, (Metre, End))).Parts);

        var reason = Assert.Single(part.Reasons, reason => reason.Code != RoadPlanReasons.JoinedNode);
        Assert.Equal(RoadPlanReasons.TerrainAdjustment, reason.Code);
        Assert.True(reason.Parameters[0] > 8_000);
    }

    // CA-H042-5.
    [Fact]
    public void Road_WithALimitOfThePlayer_RampsNoSteeper()
    {
        var world = World(TestTerrain.Flat, (Metre, End));
        var plan = Plan(Road(End, End + 20_000) with { SlopeLimitPpm = TenDegreesPpm });

        var height = HeightsOf(plan, world);

        Assert.InRange(FootOf(height), 5_171, 6_171);
        AssertNoSteeperThan(TenDegreesPpm, height, 20_000);
    }

    // CA-H042-6: the ground climbs at 50 % from the end, where it is 0.5 m up, and levels off 2 m up.
    [Fact]
    public void Road_WhereTheGroundClimbsFromTheEnd_RampsUpToIt()
    {
        var bank = TestTerrain.Of((x, _) => Math.Min(Math.Max(0, x - 79_000) * 5, 2 * Metre));
        var world = World(bank, (Metre / 2, End));
        var plan = Plan(Road(End, End + 20_000));

        var part = Assert.Single(Evaluate(plan, world).Parts);
        var height = HeightsOf(plan, world);

        AssertBuildable(part);
        Assert.Equal(Metre / 2, height(0));
        Assert.InRange(height(3_000), (Metre / 2) + 1, (2 * Metre) - 1);
        Assert.Equal(2 * Metre, height(15_000));
        AssertNoSteeperThan(FifteenDegreesPpm, height, 20_000);
    }

    // CA-H042-6.
    [Fact]
    public void Road_FromADeckFlushWithTheGround_HasNoRamp()
    {
        var height = HeightsOf(Plan(Road(End, End + 20_000)), World(TestTerrain.Flat, (0, End)));

        Assert.All(Enumerable.Range(0, 41), i => Assert.Equal(0, height(i * SampleMm)));
    }

    // CA-H042-7.
    [Fact]
    public void Road_ThatEndsBeforeTheGround_IsNotBuildable()
    {
        var part = Assert.Single(Evaluate(Plan(Road(End, End + 3_000)), World(TestTerrain.Flat, (Metre, End))).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Contains(RoadPlanReasons.SlopeTooSteep, part.Reasons.Select(reason => reason.Code));
    }

    // CA-H042-8: two ramps of 3.7 m do not fit in 5 m.
    [Theory]
    [InlineData(Metre, Metre, Metre)]
    [InlineData(Metre, 4_000, 7_000)]
    public void Road_BetweenTwoDecksTooCloseForTwoRamps_IsOneRamp(int from, int to, int halfway)
    {
        var world = World(TestTerrain.Flat, (from, End), (to, End + 5_000));
        var plan = Plan(Road(End, End + 5_000));

        var part = Assert.Single(Evaluate(plan, world).Parts);

        AssertBuildable(part);
        Assert.Equal(halfway, HeightsOf(plan, world)(2_500));
    }

    // CA-H042-8.
    [Fact]
    public void Road_BetweenTwoDecks_OverTheMaximumSlope_IsNotBuildable()
    {
        var world = World(TestTerrain.Flat, (3 * Metre / 2, End), (2_000, End + 3_000));

        var part = Assert.Single(Evaluate(Plan(Road(End, End + 3_000)), world).Parts);

        Assert.Contains(RoadPlanReasons.SlopeTooSteep, part.Reasons.Select(reason => reason.Code));
    }

    // CA-H042-8: with room for both, the ground is between them.
    [Fact]
    public void Road_BetweenTwoDecksFarApart_HasARampAtEachEnd()
    {
        var world = World(TestTerrain.Flat, (Metre, End), (Metre, End + 20_000));
        var plan = Plan(Road(End, End + 20_000));

        var part = Assert.Single(Evaluate(plan, world).Parts);
        var height = HeightsOf(plan, world);

        AssertBuildable(part);
        Assert.Equal([Metre, 0, Metre], [height(0), height(10_000), height(20_000)]);
    }

    // CA-H042-9.
    [Fact]
    public void Road_DrawnTowardsTheDeck_IsTheSame()
    {
        var world = World(TestTerrain.Flat, (Metre, End));

        var outwards = HeightsOf(Plan(Road(End, End + 20_000)), world);
        var inwards = HeightsOf(Plan(Road(End + 20_000, End)), world);

        Assert.All(
            Enumerable.Range(0, 41),
            i => Assert.Equal(outwards(i * SampleMm), inwards(20_000 - (i * SampleMm))));
    }

    // CA-H042-9: the footbridge in the same plan, drawn before or after the road.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Road_FromAFootbridgeOfTheSamePlan_RampsAlike(bool isDeckFirst)
    {
        var world = new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat);
        var (deck, road) = (Footbridge(Metre, End), Road(End, End + 20_000));
        var plan = isDeckFirst ? Plan(deck, road) : Plan(road, deck);
        var index = isDeckFirst ? 1 : 0;

        var part = Evaluate(plan, world).Parts[index];
        var height = HeightsOf(plan, world, index);

        AssertBuildable(part);
        Assert.Equal(Metre, height(0));
        Assert.InRange(FootOf(height), 3_232, 4_232);
    }

    // A road joining a built access reads the ramp it was built on.
    [Fact]
    public void HeightOnABuiltAccess_IsThatOfItsRamp()
    {
        var network = NetworkWith((Metre, End));
        var start = network.Section(network.SectionIds[0]).End;
        var (from, to) = (new Mm2(End, Z), new Mm2(End + 20_000, Z));
        var id = network.AddSection(new(
            network.AddRoad(), start, network.AddNode(to, 0), Dirt, Width, RoadPlanMode.Straight,
            RoadProfileMode.FollowTerrain,
            new Stroke([new StrokePoint(from), new StrokePoint(to)], [default(Primitive)])));

        var height = RoadPlanElevation.HeightOnSection(
            network, Rules, new GroundSurface(TestTerrain.Flat), id, new(End + 2_000, Z));

        // 1 m less 2 m of ramp at 15 degrees.
        Assert.Equal(4_641, height);
    }

    internal static RoadPlanRules FootbridgeRules(RoadPlanRules roads, int deckType)
    {
        var rates = new RoadWorkRates(
            default, new Duration(1_000), new Duration(1_000), new Volume(1_000), new Volume(1_000));
        var types = roads.Types.Length > deckType ? roads.Types : [.. roads.Types, roads.Types[Dirt]];

        return new(
            roads.MaxRoadWidthMm, roads.JunctionShape, roads.JunctionLimits,
            roads.Elevation with { MaxRisePpmByType = [.. Enumerable.Repeat(FifteenDegreesPpm, types.Length)] },
            types, [.. Enumerable.Repeat(roads.SurfaceWorkPerM2[Dirt], types.Length)])
        {
            Footbridge = new(deckType, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, rates),
        };
    }

    // Footbridges of 20 m: the first ends at its x, the second starts at it.
    private static RoadNetwork NetworkWith(params (int Height, int X)[] ends)
    {
        var network = new RoadNetwork(4, 4, 64_000);
        for (var i = 0; i < ends.Length; i++)
        {
            var (height, x) = ends[i];
            var (start, end) = i == 0 ? (x - 20_000, x) : (x, x + 20_000);
            var (from, to) = (new Mm2(start, Z), new Mm2(end, Z));
            var id = network.AddSection(new(
                network.AddRoad(), network.AddNode(from, height), network.AddNode(to, height), Deck, Width,
                RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
                new Stroke([new StrokePoint(from), new StrokePoint(to)], [default(Primitive)])));
            network.Transition(id, RoadSectionState.UnderConstruction);
            network.Transition(id, RoadSectionState.Built);
        }

        return network;
    }

    private static RoadTestWorld World(ITerrainReader terrain, params (int Height, int X)[] ends) =>
        new(NetworkWith(ends), terrain);

    private static RoadPlanSection Road(int fromX, int toX) =>
        new(new Stroke([new StrokePoint(new(fromX, Z)), new StrokePoint(new(toX, Z))], [default(Primitive)]), Width, Dirt);

    private static RoadPlanSection Footbridge(int height, int endX) => new(
        new Stroke(
            [new StrokePoint(new(endX - 20_000, Z), HeightTenthMm: height),
                new StrokePoint(new(endX, Z), HeightTenthMm: height)],
            [default(Primitive)]),
        Width,
        Deck);

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, world, evaluation);

        return evaluation;
    }

    private static Func<long, int> HeightsOf(RoadPlan plan, IWorldReaders world, int section = 0)
    {
        var graph = new RoadPlanGraph(plan, world.Roads, Rules);
        var elevation = new RoadPlanElevation(
            graph.Plan, graph.Topology, world.Roads, Rules, new GroundSurface(world.Terrain));

        return elevation.HeightsAlong(section, graph.Plan.Sections[section], graph.Topology[section]);
    }

    // A road that starts on a node without naming it is told so, and is still built.
    private static void AssertBuildable(PlanPart part) => Assert.NotEqual(PlanPartClass.NotBuildable, part.Class);

    // The first sample on ground at zero.
    private static int FootOf(Func<long, int> height) =>
        Enumerable.Range(0, 100).Select(i => i * SampleMm).First(distance => height(distance) == 0);

    private static void AssertNoSteeperThan(int maxRisePpm, Func<long, int> height, int lengthMm)
    {
        // Heights are rounded to the tenth of a millimetre.
        var reach = (int)((long)maxRisePpm * SampleMm / 100_000) + 1;
        Assert.All(
            Enumerable.Range(0, lengthMm / SampleMm),
            i => Assert.InRange(Math.Abs(height((i + 1) * SampleMm) - height(i * SampleMm)), 0, reach));
    }
}
