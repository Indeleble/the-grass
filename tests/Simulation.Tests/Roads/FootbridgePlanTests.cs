using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 017: the validation of a footbridge plan. A footbridge is a section of the footbridge type.
public sealed class FootbridgePlanTests
{
    private const int Width = 3_000;
    private const int Dirt = 0;
    private const int Deck = 1;
    private const int Z = 101_000;
    private const int TenDegreesPpm = 176_327;

    // movement.jsonc: 4 h/m, 1 h/m², 0.15 m³/m and 0.05 m³/m².
    private static readonly RoadWorkRates Rates = new(
        default, new Duration(14_400_000), new Duration(3_600_000), new Volume(150_000), new Volume(50_000));

    private static readonly RoadPlanRules Rules = FootbridgeRulesOfData();

    // CA-40: no longest span; 40 m at 1 m cost 200 h and 8.0 m³, and ask nothing of terraforming.
    [Theory]
    [InlineData(15_000, 270_000_000L, 3_000_000L)]
    [InlineData(40_000, 720_000_000L, 8_000_000L)]
    public void Footbridge_OfAnyLength_IsBuildable_AndCostsItsDeckAndPillars(int lengthMm, long workMs, long woodCm3)
    {
        var earthworks = new TestEarthworks(1_000);
        var world = new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat, earthworks);

        var evaluation = Evaluate(Plan(Footbridge(lengthMm, 10_000, 10_000)), world);

        Assert.Equal(PlanPartClass.Buildable, Assert.Single(evaluation.Parts).Class);
        Assert.Equal(
            [new PlanCost("road_wood", woodCm3), new PlanCost(RoadPlanCosts.Work, workMs)], evaluation.Costs);
        Assert.Empty(earthworks.Asked);
        Assert.Empty(Assert.Single(new RoadPlanEvaluator(Rules).SurfacesOf(Plan(Footbridge(lengthMm, 0, 0)), world)).Strip);
    }

    // CA-40.
    [Theory]
    [InlineData(0, true)]
    [InlineData(80_000, true)]
    [InlineData(80_100, false)]
    public void Pillars_AreNoTallerThanTheMaximum(int heightTenthMm, bool isBuildable)
    {
        var part = Single(Footbridge(15_000, heightTenthMm, heightTenthMm), TestTerrain.Flat);

        AssertBuildableOr(isBuildable, "pillar_height", part);
    }

    // CA-40: 15 m from 100.0 m down to 99.5 m, 0.5 m above the ground at both ends.
    [Fact]
    public void Deck_MayBeSloping()
    {
        var hillside = TestTerrain.Of((x, _) => 1_000_000 - ((x - 60_000) / 3));

        var part = Single(Footbridge(15_000, 1_005_000, 1_000_000), hillside);

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
    }

    // CA-40i: a pillar over the bottom of a ravine 7.5 m deep.
    [Theory]
    [InlineData(5_000, true)]
    [InlineData(5_100, false)]
    public void Pillars_AreMeasuredDownToTheGroundBelow(int heightTenthMm, bool isBuildable)
    {
        var ravine = TestTerrain.Of((x, _) => x is > 62_000 and < 70_000 ? -75_000 : 0);

        var part = Single(Footbridge(20_000, heightTenthMm, heightTenthMm), ravine);

        AssertBuildableOr(isBuildable, "pillar_height", part);
    }

    // CA-40g: 10 m over flat ground, 15.00° and 15.01°.
    [Theory]
    [InlineData(36_795, true)]
    [InlineData(36_814, false)]
    public void Deck_IsNoSteeperThanADirtRoad(int endTenthMm, bool isBuildable)
    {
        var part = Single(Footbridge(10_000, 10_000, endTenthMm), TestTerrain.Flat);

        AssertBuildableOr(isBuildable, RoadPlanReasons.SlopeTooSteep, part);
    }

    // CA-40g: with a limit of 10° the second end goes to 1.763 m above the first.
    [Fact]
    public void Deck_OverTheLimitOfThePlayer_HasItsSecondEndAdjusted()
    {
        var part = Single(Footbridge(10_000, 10_000, 36_795) with { SlopeLimitPpm = TenDegreesPpm }, TestTerrain.Flat);

        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        var reason = Assert.Single(part.Reasons);
        Assert.Equal(RoadPlanReasons.AdjustedHeight, reason.Code);
        Assert.Equal([36_795, 27_632], reason.Parameters);
    }

    // CA-40c and CA-40d: nothing joins a footbridge on its deck; its ends are nodes like any other.
    [Theory]
    [InlineData(70_000, false)]
    [InlineData(65_000, false)]
    [InlineData(60_000, true)]
    public void Road_EndingOnAFootbridge_JoinsOnlyAtItsEnds(int atX, bool isBuildable)
    {
        var world = new RoadTestWorld(NetworkWithAFootbridge(), TestTerrain.Flat);
        // An access is a fixed grade (rule 9), which takes it up to the deck.
        var road = Road(new(atX, 121_000), new(atX, Z)) with { ProfileMode = RoadProfileMode.FixedGrade };

        var part = Assert.Single(Evaluate(Plan(road), world).Parts);

        AssertBuildableOr(isBuildable, "junction_on_crossing", part);
    }

    [Fact]
    public void Footbridge_CrossedByARoadOfThePlan_IsNotBuildable()
    {
        var plan = Plan(Footbridge(20_000, 10_000, 10_000), Road(new(70_000, 90_000), new(70_000, 112_000)));

        var evaluation = Evaluate(plan, World(TestTerrain.Flat));

        AssertBuildableOr(false, "junction_on_crossing", evaluation.Parts[0]);
    }

    // CA-35 and CA-52: a fixed grade across a dry bed is buildable and says nothing of dams.
    [Fact]
    public void FixedGradeAcrossABed_IsBuildableWithoutWarnings()
    {
        var bed = TestTerrain.Of((x, _) => x is > 66_000 and < 74_000 ? -10_000 : 0);
        var road = Road(new(60_000, Z), new(80_000, Z)) with { ProfileMode = RoadProfileMode.FixedGrade };

        var part = Single(road, bed);

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
    }

    // CA-69: 7 m over a bed of 3 m and 15 m over a gully of 11 m, at 1 m.
    [Theory]
    [InlineData(7_000, 62_000, 65_000)]
    [InlineData(15_000, 62_000, 73_000)]
    public void Footbridge_CrossesAnyBedOrGully(int lengthMm, int fromX, int toX)
    {
        var bed = TestTerrain.Of((x, _) => x > fromX && x < toX ? -10_000 : 0);

        var part = Single(Footbridge(lengthMm, 10_000, 10_000), bed);

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
    }

    // CA-75: flat ground, a bed of the map and a ditch 0.25 m deep give no reason at all.
    [Theory]
    [InlineData(0)]
    [InlineData(-10_000)]
    [InlineData(-2_500)]
    public void Footbridge_IsBuildableAnywhere(int dipTenthMm)
    {
        var terrain = TestTerrain.Of((x, _) => x is > 66_000 and < 68_000 ? dipTenthMm : 0);

        var part = Single(Footbridge(15_000, 10_000, 10_000), terrain);

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
    }

    // CA-69c, CA-69g and CA-71: the water of the moment changes nothing but a note with its depth.
    [Theory]
    [InlineData(250, 60_000)]
    [InlineData(550, 60_000)]
    [InlineData(1_500, 67_000)]
    public void Footbridge_WithWaterNow_IsTheSamePlanWithItsDepthAsData(int depthMm, int wetX)
    {
        var plan = Plan(Footbridge(15_000, 10_000, 10_000));
        var wet = new WetWorld(World(TestTerrain.Flat), new Water(cellColumn: wetX / 2_000, depthMm));

        var dry = Evaluate(plan, World(TestTerrain.Flat));
        var evaluation = Evaluate(plan, wet);

        Assert.Equal(dry.Fingerprint(), evaluation.Fingerprint());
        Assert.Empty(dry.Notes);
        var note = Assert.Single(evaluation.Notes);
        Assert.Equal("water_depth", note.Code);
        Assert.Equal([0, depthMm], note.Parameters);
    }

    private static void AssertBuildableOr(bool isBuildable, string code, PlanPart part)
    {
        if (isBuildable)
        {
            Assert.NotEqual(PlanPartClass.NotBuildable, part.Class);
            return;
        }

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Contains(code, part.Reasons.Select(reason => reason.Code));
    }

    private static RoadPlanRules FootbridgeRulesOfData()
    {
        var roads = RoadRulesOfData.Rules;

        return new(
            roads.MaxRoadWidthMm, roads.JunctionShape, roads.JunctionLimits,
            roads.Elevation with { MaxRisePpmByType = [267_950, 267_950] }, roads.Types, roads.SurfaceWorkPerM2)
        {
            Footbridge = new(Deck, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, Rates),
        };
    }

    // A footbridge 20 m long and 1 m up, from x = 60 m to x = 80 m.
    private static RoadNetwork NetworkWithAFootbridge()
    {
        var network = new RoadNetwork(4, 4, 64_000);
        var (start, end) = (new Mm2(60_000, Z), new Mm2(80_000, Z));
        var id = network.AddSection(new(
            network.AddRoad(), network.AddNode(start, 10_000), network.AddNode(end, 10_000), Deck, Width,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)])));
        network.Transition(id, RoadSectionState.UnderConstruction);
        network.Transition(id, RoadSectionState.Built);

        return network;
    }

    private static RoadPlanSection Footbridge(int lengthMm, int startTenthMm, int endTenthMm) => new(
        new Stroke(
            [new StrokePoint(new(60_000, Z), HeightTenthMm: startTenthMm),
                new StrokePoint(new(60_000 + lengthMm, Z), HeightTenthMm: endTenthMm)],
            [default(Primitive)]),
        Width,
        Deck);

    private static RoadPlanSection Road(Mm2 start, Mm2 end) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]), Width, Dirt);

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadTestWorld World(ITerrainReader terrain) => new(new RoadTestNetwork(), terrain);

    private static PlanPart Single(RoadPlanSection section, ITerrainReader terrain) =>
        Assert.Single(Evaluate(Plan(section), World(terrain)).Parts);

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, world, evaluation);
        return evaluation;
    }

    private sealed class Water(int cellColumn, int depthMm) : IRoadWaterReader
    {
        public int DepthMm(CellIndex cell) => cell.Value % 128 == cellColumn ? depthMm : 0;
    }

    private sealed class WetWorld(IWorldReaders dry, IRoadWaterReader water) : IWorldReaders
    {
        public IRoadNetworkReader Roads => dry.Roads;

        public ITerrainReader Terrain => dry.Terrain;

        public IRoadEarthworksReader Earthworks => dry.Earthworks;

        public IRoadWaterReader Water => water;
    }
}
