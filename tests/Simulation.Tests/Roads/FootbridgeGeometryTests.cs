using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 024a: the deck and the pillars of a footbridge in the plan (rule 9).
public sealed class FootbridgeGeometryTests
{
    private const int Dirt = 0;
    private const int Deck = 1;
    private const int Z = 101_000;
    private const int Ground = 1_000_000;

    // movement.jsonc: 4 h/m, 1 h/m², 0.15 m³/m and 0.05 m³/m².
    private static readonly RoadWorkRates Rates = new(
        default, new Duration(14_400_000), new Duration(3_600_000), new Volume(150_000), new Volume(50_000));

    private static readonly RoadPlanRules Rules = FootbridgeRulesOfData();

    // CA-61: a knoll of 100.25 m between two ends at 100.00 m; no clearance is asked of the deck.
    [Theory]
    [InlineData(0, false)]
    [InlineData(2_500, true)]
    [InlineData(5_000, true)]
    public void Deck_DoesNotCutTheGroundAlongIt(int heightTenthMm, bool isBuildable)
    {
        var knoll = TestTerrain.Of((x, _) => x == 67_000 ? Ground + 2_500 : Ground);

        var part = Single(Footbridge(12_000, Ground + heightTenthMm, 3_000), knoll);

        AssertBuildableOr(isBuildable, "deck_cuts_terrain", part);
    }

    // CA-61b: the knoll is under one edge of a deck 4 m wide and not under its axis.
    [Theory]
    [InlineData(0, false)]
    [InlineData(2_500, true)]
    public void Deck_DoesNotCutTheGroundAcrossItsWidth(int heightTenthMm, bool isBuildable)
    {
        var knoll = TestTerrain.Of((x, z) => x == 67_000 && z == Z + 2_000 ? Ground + 2_500 : Ground);

        var part = Single(Footbridge(12_000, Ground + heightTenthMm, 4_000), knoll);

        AssertBuildableOr(isBuildable, "deck_cuts_terrain", part);
    }

    // CA-61 and CA-61b: the ridge runs under one edge of the deck, all along it.
    [Fact]
    public void Deck_DoesNotCutARidgeAlongItsLength()
    {
        var ridge = TestTerrain.Of((_, z) => z == Z + 2_000 ? Ground + 2_500 : Ground);

        var part = Single(Footbridge(12_000, Ground, 4_000), ridge);

        AssertBuildableOr(false, "deck_cuts_terrain", part);
    }

    // CA-61c: the pillars are charged for the real gap, less than 12 m by 0.75 m over the knoll.
    [Fact]
    public void Pillars_AreChargedForTheGapUnderTheDeck()
    {
        var knoll = TestTerrain.Of((x, _) => x == 67_000 ? Ground + 2_500 : Ground);

        var evaluation = Evaluate(Plan(Footbridge(12_000, Ground + 7_500, 3_000)), knoll);

        // The knoll takes 2 m by 0.25 m from the 9 m²: 8.5 m² of pillars and 12 m of deck.
        Assert.Contains(new PlanCost("road_wood", 2_225_000), evaluation.Costs);
    }

    // CA-62g.
    [Theory]
    [InlineData(9_000, new long[] { 0, 30_000, 60_000, 90_000 })]
    [InlineData(9_010, new long[] { 0, 22_525, 45_050, 67_575, 90_100 })]
    public void Pillars_StandAtBothEndsAndEvenlyBetween(int lengthMm, long[] distancesTenthMm)
    {
        var piers = PiersOf(Footbridge(lengthMm, Ground, 3_000));

        Assert.Equal(distancesTenthMm, piers.Select(pier => pier.DistanceTenthMm));
        Assert.All(piers, pier => Assert.Equal(Z, pier.Point.Z));
        Assert.Equal((60_000, 60_000 + lengthMm), (piers[0].Point.X, piers[^1].Point.X));
    }

    // CA-62i: x = 60, 66 and 72 m are borders between two cells.
    [Fact]
    public void PillarOnTheBorderOfTwoCells_TakesTheOneOfLowerIndex()
    {
        var piers = PiersOf(Footbridge(9_000, Ground, 3_000));

        const int Row = 50 * 128;
        Assert.Equal([Row + 29, Row + 31, Row + 32, Row + 34], piers.Select(pier => pier.Cell.Value));
    }

    [Fact]
    public void ARoadHasNoPillars()
    {
        var road = Footbridge(9_000, Ground, 3_000) with { TypeId = Dirt };

        Assert.Empty(PiersOf(road));
    }

    // Rule 9: the maximum is that of a pillar; a hole 10 m deep between two of them asks for none.
    [Fact]
    public void HoleBetweenTwoPillars_DoesNotMakeThemTooTall()
    {
        var hole = TestTerrain.Of((x, _) => x == 65_000 ? Ground - 100_000 : Ground);

        var part = Single(Footbridge(9_000, Ground + 10_000, 3_000), hole);

        AssertBuildableOr(true, "pillar_height", part);
    }

    // CA-36c: a road traced to either end of a detached footbridge takes that node and the height of the deck.
    [Theory]
    [InlineData(60_000)]
    [InlineData(80_000)]
    public void Road_TracedToAnEndOfADetachedFootbridge_TakesTheHeightOfTheDeck(int endX)
    {
        var road = new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(endX, 121_000)), new StrokePoint(new(endX, Z), HeightTenthMm: 0)],
                [default(Primitive)]),
            3_000,
            Dirt,
            RoadProfileMode.FixedGrade);
        var world = new RoadTestWorld(NetworkWithAFootbridge(), TestTerrain.Flat);

        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(Plan(road), world, evaluation);

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        Assert.Contains(RoadPlanReasons.JoinedNode, part.Reasons.Select(reason => reason.Code));
        var height = Assert.Single(part.Reasons, reason => reason.Code == RoadPlanReasons.AdjustedHeight);
        Assert.Equal([0, 10_000], height.Parameters);
    }

    private static void AssertBuildableOr(bool isBuildable, string code, PlanPart part)
    {
        if (isBuildable)
        {
            Assert.DoesNotContain(code, part.Reasons.Select(reason => reason.Code));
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
            network.AddRoad(), network.AddNode(start, 10_000), network.AddNode(end, 10_000), Deck, 3_000,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)])));
        network.Transition(id, RoadSectionState.UnderConstruction);
        network.Transition(id, RoadSectionState.Built);

        return network;
    }

    // Level, from x = 60 m.
    private static RoadPlanSection Footbridge(int lengthMm, int deckTenthMm, int widthMm) => new(
        new Stroke(
            [new StrokePoint(new(60_000, Z), HeightTenthMm: deckTenthMm),
                new StrokePoint(new(60_000 + lengthMm, Z), HeightTenthMm: deckTenthMm)],
            [default(Primitive)]),
        widthMm,
        Deck);

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static ImmutableArray<FootbridgePier> PiersOf(RoadPlanSection section) => Assert.Single(
        new RoadPlanEvaluator(Rules).PiersOf(
            Plan(section), new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Of((_, _) => Ground))));

    private static PlanPart Single(RoadPlanSection section, ITerrainReader terrain) =>
        Assert.Single(Evaluate(Plan(section), terrain).Parts);

    private static PlanEvaluation Evaluate(RoadPlan plan, ITerrainReader terrain)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(new RoadTestNetwork(), terrain), evaluation);
        return evaluation;
    }
}
