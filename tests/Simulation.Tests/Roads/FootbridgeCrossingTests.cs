using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 024b: a footbridge over roads, buildings and stockpiles, and a new road under a deck (rule 9).
public sealed class FootbridgeCrossingTests
{
    private const int Dirt = 0;
    private const int Deck = 1;
    private const int Z = 101_000;
    private const int Ground = 1_000_000;
    private const int DeckWidth = 3_000;

    private static readonly RoadWorkRates Rates = new(
        default, new Duration(14_400_000), new Duration(3_600_000), new Volume(150_000), new Volume(50_000));

    private static readonly RoadPlanRules Rules = FootbridgeRulesOfData();
    private static readonly ITerrainReader Flat = TestTerrain.Of((_, _) => Ground);

    // CA-62f: the strip of the road is between 2.25 m and 3.75 m from the first end; its cell, between 2 m and 4 m.
    [Fact]
    public void Deck_OverARoad_PutsAPillarAtEachSideOfItAndNoneOnIt()
    {
        var plan = Plan(Footbridge(60_000, 9_000, 30_000));
        var world = WorldWithARoadAcross(63_000, 1_500);

        var part = Assert.Single(Evaluate(plan, world).Parts);
        var piers = Assert.Single(new RoadPlanEvaluator(Rules).PiersOf(plan, world));

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
        Assert.DoesNotContain(piers, pier => pier.Point.X is > 62_000 and < 64_000);
        Assert.DoesNotContain(piers, pier => pier.Cell.Value % 128 == 31);
        var distances = piers.Select(pier => pier.DistanceTenthMm).ToList();
        Assert.Contains(20_000, distances);
        Assert.Contains(40_001, distances);
        var spans = distances.Zip(distances.Skip(1), (from, to) => to - from).ToList();
        Assert.All(spans, span => Assert.InRange(span, 1, 30_000));
        Assert.Contains(spans, span => span < 30_000);
    }

    // CA-62f: the same, traced the other way.
    [Fact]
    public void Deck_OverARoad_TracedTheOtherWay_PutsNoPillarOnIt()
    {
        var plan = Plan(Footbridge(69_000, -9_000, 30_000));
        var world = WorldWithARoadAcross(63_000, 1_500);

        var part = Assert.Single(Evaluate(plan, world).Parts);
        var piers = Assert.Single(new RoadPlanEvaluator(Rules).PiersOf(plan, world));

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.DoesNotContain(piers, pier => pier.Cell.Value % 128 == 31);
    }

    // CA-62j: the strip starts on a border between cells, 3 m from the first end.
    [Theory]
    [InlineData(63_000, 2_000, true)]
    [InlineData(64_000, 4_000, false)]
    public void SpanOverARoad_IsNoLongerThanThePillarSpacing(int roadX, int roadWidthMm, bool isBuildable)
    {
        var plan = Plan(Footbridge(59_000, 12_000, 30_000));

        var part = Assert.Single(Evaluate(plan, WorldWithARoadAcross(roadX, roadWidthMm)).Parts);

        AssertBuildableOr(isBuildable, "span_over_road", part);
    }

    // CA-62c.
    [Theory]
    [InlineData(17_500, false)]
    [InlineData(19_900, false)]
    [InlineData(20_000, true)]
    public void Deck_OverARoad_LeavesItTheClearance(int heightTenthMm, bool isBuildable)
    {
        var plan = Plan(Footbridge(60_000, 9_000, heightTenthMm));

        var part = Assert.Single(Evaluate(plan, WorldWithARoadAcross(63_000, 1_500)).Parts);

        AssertBuildableOr(isBuildable, "deck_clearance", part);
    }

    // CA-62c: at no height.
    [Theory]
    [InlineData(DeckObstacle.Building, 20_000, "deck_over_building")]
    [InlineData(DeckObstacle.Building, 60_000, "deck_over_building")]
    [InlineData(DeckObstacle.Stockpile, 20_000, "deck_over_stockpile")]
    [InlineData(DeckObstacle.Stockpile, 60_000, "deck_over_stockpile")]
    public void Deck_OverABuildingOrAStockpile_IsNotBuildable(DeckObstacle obstacle, int heightTenthMm, string code)
    {
        var world = new ObstructedWorld(new RoadTestNetwork(), Cell(32, 50), obstacle);

        var part = Assert.Single(Evaluate(Plan(Footbridge(60_000, 9_000, heightTenthMm)), world).Parts);

        AssertBuildableOr(false, code, part);
    }

    [Fact]
    public void Deck_BesideABuilding_IsBuildable()
    {
        var world = new ObstructedWorld(new RoadTestNetwork(), Cell(32, 54), DeckObstacle.Building);

        var part = Assert.Single(Evaluate(Plan(Footbridge(60_000, 9_000, 20_000)), world).Parts);

        Assert.Empty(part.Reasons);
    }

    // CA-62h: the road ends where the footbridge starts, so it is its access.
    [Fact]
    public void PillarOfAnEnd_OnItsAccess_IsAllowed()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(40_000, Z), Ground, new(60_000, Z), Ground, 3_000, RoadProfileMode.FixedGrade);
        var plan = Plan(Footbridge(60_000, 9_000, 0));

        var part = Assert.Single(Evaluate(plan, new RoadTestWorld(network, Flat)).Parts);

        Assert.NotEqual(PlanPartClass.NotBuildable, part.Class);
    }

    // CA-62h, the opposite case: the same cell of the pillar, but the road is no access.
    [Fact]
    public void PillarOfAnEnd_OnARoadThatIsNoAccess_IsNotBuildable()
    {
        var part = Assert.Single(
            Evaluate(Plan(Footbridge(60_000, 9_000, 30_000)), WorldWithARoadAcross(58_500, 1_500)).Parts);

        AssertBuildableOr(false, "pier_on_road", part);
    }

    // CA-62k: the pillars of the built deck stand in columns 29, 31, 32, 34, 35, 37, 38 and 39.
    [Theory]
    [InlineData(67_000, 30_000, null)]
    [InlineData(67_000, 17_500, "deck_clearance")]
    [InlineData(69_000, 30_000, "crosses_pier")]
    public void Road_UnderABuiltDeck_NeedsTheClearanceAndNoPillarInItsWay(int roadX, int deckHeightTenthMm, string? code)
    {
        var world = new RoadTestWorld(NetworkWithAFootbridge(deckHeightTenthMm), Flat);
        var road = new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(roadX, 81_000), HeightTenthMm: Ground),
                    new StrokePoint(new(roadX, 121_000), HeightTenthMm: Ground)],
                [default(Primitive)]),
            1_500,
            Dirt,
            RoadProfileMode.FixedGrade);

        var part = Assert.Single(Evaluate(Plan(road), world).Parts);

        if (code is null)
        {
            Assert.NotEqual(PlanPartClass.NotBuildable, part.Class);
            Assert.DoesNotContain("junction_on_crossing", part.Reasons.Select(reason => reason.Code));
            return;
        }

        AssertBuildableOr(false, code, part);
        Assert.DoesNotContain("junction_on_crossing", part.Reasons.Select(reason => reason.Code));
    }

    // Rule 9: the road under a deck may have a node there, between two of its sections.
    [Fact]
    public void Deck_OverANodeOfARoad_DoesNotJoinIt()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(63_000, 81_000), Ground, new(63_000, Z), Ground, 1_500, RoadProfileMode.FixedGrade);
        network.AddSection(new(63_000, Z), Ground, new(63_000, 121_000), Ground, 1_500, RoadProfileMode.FixedGrade);

        var part = Assert.Single(
            Evaluate(Plan(Footbridge(60_000, 9_000, 30_000)), new RoadTestWorld(network, Flat)).Parts);

        AssertBuildableOr(true, string.Empty, part);
    }

    // The road at x = 63 m put a pillar of the deck in column 33; splitting that road later moves no pillar.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PillarsOfABuiltDeck_DoNotMoveWhenTheRoadUnderItIsSplit(bool isSplit)
    {
        var network = new RoadNetwork(4, 4, 64_000);
        var older = network.AddRoad();
        var (south, north) = (new Mm2(63_000, 81_000), new Mm2(63_000, 121_000));
        var (from, to) = (network.AddNode(south, Ground), network.AddNode(north, Ground));
        var road = network.AddSection(StraightDraft(older, (from, south), (to, north), Dirt, 1_500));
        Build(network, road);
        var (west, east) = (new Mm2(60_000, Z), new Mm2(80_000, Z));
        var piers = PiersOfTheDeck(network, 30_000);
        var bridge = network.AddSection(StraightDraft(
            network.AddRoad(),
            (network.AddNode(west, Ground + 30_000), west), (network.AddNode(east, Ground + 30_000), east),
            Deck, DeckWidth));
        network.RememberPiers(bridge, piers);
        Build(network, bridge);
        if (isSplit)
        {
            var cut = new Mm2(63_000, 88_000);
            var node = network.AddNode(cut, Ground);
            network.Split(road, [
                StraightDraft(older, (from, south), (node, cut), Dirt, 1_500),
                StraightDraft(older, (node, cut), (to, north), Dirt, 1_500),
            ]);
        }

        var plan = Plan(new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(67_000, 92_000), HeightTenthMm: Ground),
                    new StrokePoint(new(67_000, 110_000), HeightTenthMm: Ground)],
                [default(Primitive)]),
            1_500,
            Dirt,
            RoadProfileMode.FixedGrade));

        var part = Assert.Single(Evaluate(plan, new RoadTestWorld(network, Flat)).Parts);

        AssertBuildableOr(false, "crosses_pier", part);
    }

    private static RoadSectionDraft StraightDraft(
        RoadId road, (RoadNodeId Id, Mm2 At) start, (RoadNodeId Id, Mm2 At) end, int typeId, int widthMm) => new(
        road, start.Id, end.Id, typeId, widthMm, RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
        new Stroke([new StrokePoint(start.At), new StrokePoint(end.At)], [default(Primitive)]));

    private static void Build(RoadNetwork network, RoadSectionId id)
    {
        network.Transition(id, RoadSectionState.UnderConstruction);
        network.Transition(id, RoadSectionState.Built);
    }

    // Rule 9: a footbridge does not pass over another one.
    [Fact]
    public void Deck_OverAnotherDeck_IsNotBuildable()
    {
        var section = new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(67_000, 90_000), HeightTenthMm: Ground + 60_000),
                    new StrokePoint(new(67_000, 110_000), HeightTenthMm: Ground + 60_000)],
                [default(Primitive)]),
            DeckWidth,
            Deck);

        var part = Assert.Single(
            Evaluate(Plan(section), new RoadTestWorld(NetworkWithAFootbridge(30_000), Flat)).Parts);

        AssertBuildableOr(false, "junction_on_crossing", part);
    }

    private static CellIndex Cell(int column, int row) => new((row * 128) + column);

    private static void AssertBuildableOr(bool isBuildable, string code, PlanPart part)
    {
        if (isBuildable)
        {
            Assert.Empty(part.Reasons.Select(reason => reason.Code));
            Assert.Equal(PlanPartClass.Buildable, part.Class);
            return;
        }

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Contains(code, part.Reasons.Select(reason => reason.Code));
    }

    internal static RoadPlanRules FootbridgeRulesOfData()
    {
        var roads = RoadRulesOfData.Rules;

        return new(
            roads.MaxRoadWidthMm, roads.JunctionShape, roads.JunctionLimits,
            roads.Elevation with { MaxRisePpmByType = [267_950, 267_950] }, roads.Types, roads.SurfaceWorkPerM2)
        {
            Footbridge = new(Deck, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, Rates),
        };
    }

    // A road of the network along z, crossing the line of the footbridges of these tests.
    private static RoadTestWorld WorldWithARoadAcross(int x, int widthMm)
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(x, 81_000), Ground, new(x, 121_000), Ground, widthMm, RoadProfileMode.FixedGrade);

        return new(network, Flat);
    }

    // A built footbridge 20 m long, from x = 60 m to x = 80 m, at a height over flat ground.
    private static RoadNetwork NetworkWithAFootbridge(int heightTenthMm)
    {
        var network = new RoadNetwork(4, 4, 64_000);
        var (start, end) = (new Mm2(60_000, Z), new Mm2(80_000, Z));
        var deck = Ground + heightTenthMm;
        var piers = PiersOfTheDeck(network, heightTenthMm);
        var id = network.AddSection(new(
            network.AddRoad(), network.AddNode(start, deck), network.AddNode(end, deck), Deck, DeckWidth,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)])));
        network.RememberPiers(id, piers);
        network.Transition(id, RoadSectionState.UnderConstruction);
        network.Transition(id, RoadSectionState.Built);

        return network;
    }

    // Those of a footbridge from x = 60 m to x = 80 m built over the roads the network has now.
    private static FootbridgePier[] PiersOfTheDeck(RoadNetwork network, int heightTenthMm) =>
        [.. new RoadPlanEvaluator(Rules).PiersOf(
            Plan(Footbridge(60_000, 20_000, heightTenthMm)), new RoadTestWorld(network, Flat))[0]];

    // Level, along x; a negative length goes towards lower x.
    private static RoadPlanSection Footbridge(int startX, int lengthMm, int heightTenthMm) => new(
        new Stroke(
            [new StrokePoint(new(startX, Z), HeightTenthMm: Ground + heightTenthMm),
                new StrokePoint(new(startX + lengthMm, Z), HeightTenthMm: Ground + heightTenthMm)],
            [default(Primitive)]),
        DeckWidth,
        Deck);

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, world, evaluation);
        return evaluation;
    }

    private sealed class ObstructedWorld(IRoadNetworkReader roads, CellIndex cell, DeckObstacle obstacle)
        : IWorldReaders, IRoadObstacleReader
    {
        public IRoadNetworkReader Roads => roads;

        public ITerrainReader Terrain => Flat;

        public IRoadObstacleReader Obstacles => this;

        public DeckObstacle At(CellIndex asked) => asked == cell ? obstacle : DeckObstacle.None;
    }
}
