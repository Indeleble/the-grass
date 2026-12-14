using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 010a: the plan publishes the levels and the work of its sections.
public sealed class RoadPlanSurfaceTests
{
    private const int Width = 4_000;
    private const int CellMm = 2_000;
    private const int CellsPerRow = 128;

    // tan 10° in millionths.
    private const int TenDegreesPpm = 176_327;

    // Rising towards +Z: the height at z = 100 m is 176 327 tenths of a millimetre.
    private static readonly ITerrainReader Slope =
        TestTerrain.Of((_, z) => (int)((long)z * TenDegreesPpm / 100_000));

    // 20 m by 4 m are 80 m², at 0.5 h/m² for the first type and 1 h/m² for the second.
    [Theory]
    [InlineData(0, 144_000_000L)]
    [InlineData(1, 288_000_000L)]
    public void Costs_SurfaceWork_IsAreaByTheRateOfTheType_AndNoWood(int type, long expectedMs)
    {
        var plan = Plan(Section(new(60_000, 101_000), new(80_000, 101_000), Width) with { TypeId = type });

        var costs = Evaluate(plan, World(TestTerrain.Flat)).Costs;

        Assert.Equal([new PlanCost(RoadPlanCosts.Work, expectedMs)], costs);
    }

    [Fact]
    public void Costs_AddTheWorkOfTheSegmentsOfTheEarthworks()
    {
        var plan = Plan(Section(new(60_000, 101_000), new(80_000, 101_000), Width));

        var costs = Evaluate(plan, World(TestTerrain.Flat, new TestEarthworks(1_000, 2_000))).Costs;

        Assert.Equal([new PlanCost("road_work", 144_003_000L)], costs);
    }

    [Fact]
    public void Costs_OfASectionThatIsNotBuildable_AreNone()
    {
        var steep = TestTerrain.Of((x, _) => (int)((long)x * 364_000 / 100_000));
        var plan = Plan(Section(new(60_000, 101_000), new(80_000, 101_000), Width));

        var evaluation = Evaluate(plan, World(steep, new TestEarthworks(1_000)));

        Assert.Equal(PlanPartClass.NotBuildable, Assert.Single(evaluation.Parts).Class);
        Assert.Empty(evaluation.Costs);
    }

    [Fact]
    public void ReusedRoad_HasNoStripAndNoCost()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(60_000, 101_000), 0, new(80_000, 101_000), 0, Width, RoadProfileMode.FollowTerrain);
        var world = new RoadTestWorld(network, TestTerrain.Flat, new TestEarthworks(1_000));
        var plan = Plan(Section(new(60_000, 101_000), new(80_000, 101_000), Width));

        Assert.Empty(Evaluate(plan, world).Costs);
        Assert.Empty(Assert.Single(Surfaces(plan, world)).Strip);
    }

    // Only row 50 has its centres within 1.5 m of the axis.
    [Fact]
    public void Strip_OfAStraightSection_IsEveryCellUnderItsWidth()
    {
        var plan = Plan(Section(new(60_500, 101_000), new(79_500, 101_000), 3_000));

        var surface = Assert.Single(Surfaces(plan, World(TestTerrain.Flat)));

        var expected = Enumerable.Range(30, 10).Select(column => (Cell: (50 * CellsPerRow) + column, Level: 0));
        Assert.Equal(expected, surface.Strip.Select(cell => (Cell: cell.Cell.Value, Level: cell.Target.Units)));
        Assert.Empty(surface.Platforms);
    }

    [Fact]
    public void Strip_AcrossASlope_IsLevelAtTheHeightOfItsAxis()
    {
        var plan = Plan(Section(new(60_500, 100_000), new(79_500, 100_000), 3_000));

        var strip = Assert.Single(Surfaces(plan, World(Slope))).Strip;

        Assert.Equal(20, strip.Length);
        Assert.All(strip, cell => Assert.InRange(cell.Target.Units, 176_326, 176_328));
    }

    // 1 m up over 20 m: 500 tenths of a millimetre each metre.
    [Fact]
    public void Strip_OfAFixedGrade_FollowsItsRamp()
    {
        var stroke = new Stroke(
            [new StrokePoint(new(60_000, 101_000), HeightTenthMm: 0),
                new StrokePoint(new(80_000, 101_000), HeightTenthMm: 10_000)],
            [default(Primitive)]);
        var plan = Plan(new RoadPlanSection(stroke, 3_000, ProfileMode: RoadProfileMode.FixedGrade));

        var strip = Assert.Single(Surfaces(plan, World(TestTerrain.Flat))).Strip;

        var levels = strip.Where(cell => cell.Cell.Value / CellsPerRow == 50)
            .ToDictionary(cell => cell.Cell.Value % CellsPerRow, cell => cell.Target.Units);
        Assert.Equal(500, levels[30]);
        Assert.Equal(9_500, levels[39]);
    }

    // CA-96 (terraforming), the levels of the plan.
    [Fact]
    public void Platform_OnATenDegreeSlope_IsLevelAcrossAndFallsTenDegrees()
    {
        var plan = Crossroads(RoadProfileMode.FollowTerrain);
        var world = World(Slope);

        Assert.All(Evaluate(plan, world).Parts, part => Assert.Equal(PlanPartClass.Buildable, part.Class));
        Assert.All(Surfaces(plan, world), surface =>
        {
            var platform = Assert.Single(surface.Platforms);
            Assert.InRange(platform.Plane.RiseEastPpm, -20, 20);
            Assert.InRange(platform.Plane.RiseSouthPpm, TenDegreesPpm - 100, TenDegreesPpm + 100);
            var rows = platform.Cells.GroupBy(cell => cell.Value / CellsPerRow, cell => LevelAt(platform, cell.Value))
                .OrderBy(row => row.Key)
                .ToArray();
            Assert.True(rows.Length > 1);
            Assert.All(rows, row => Assert.True(row.Count() > 1 && row.Max() - row.Min() <= 1));

            // 2 m further down the slope is 3 527 tenths of a millimetre lower.
            Assert.All(rows.Zip(rows.Skip(1)), pair =>
                Assert.InRange(pair.Second.First() - pair.First.First(), 3_524, 3_530));
        });
    }

    [Fact]
    public void Platform_OfFixedGradesOnly_IsPublishedToo()
    {
        var surfaces = Surfaces(Crossroads(RoadProfileMode.FixedGrade), World(TestTerrain.Flat));

        Assert.All(surfaces, surface => Assert.NotEmpty(Assert.Single(surface.Platforms).Cells));
    }

    [Fact]
    public void Earthworks_AreAskedForTheShapeThePlanPublishes()
    {
        var earthworks = new TestEarthworks();
        var plan = Crossroads(RoadProfileMode.FollowTerrain);

        Evaluate(plan, World(Slope, earthworks));
        var surfaces = Surfaces(plan, World(Slope));

        // Each section is asked for in its two pieces, one on each side of the crossing.
        Assert.Equal(2 * surfaces.Length, earthworks.Asked.Count);
        for (var i = 0; i < surfaces.Length; i++)
        {
            var pieces = earthworks.Asked.GetRange(2 * i, 2);
            Assert.Equal(
                surfaces[i].Strip,
                pieces.SelectMany(piece => piece.Strip).Distinct().OrderBy(cell => cell.Cell.Value));
            Assert.All(pieces, piece => Assert.Equal(
                surfaces[i].Platforms.Select(platform => platform.Plane),
                piece.Platforms.Select(platform => platform.Plane)));
        }
    }

    private static int LevelAt(JunctionPlatform platform, int cell) => platform.Plane.HeightAt(
        new((cell % CellsPerRow * CellMm) + (CellMm / 2), (cell / CellsPerRow * CellMm) + (CellMm / 2)));

    private static RoadPlan Crossroads(RoadProfileMode mode) => Plan(
        Section(new(80_000, 100_000), new(120_000, 100_000), Width) with { ProfileMode = mode },
        Section(new(100_000, 80_000), new(100_000, 120_000), Width) with { ProfileMode = mode });

    private static RoadTestWorld World(ITerrainReader terrain, TestEarthworks? earthworks = null) =>
        new(new RoadTestNetwork(), terrain, earthworks ?? new TestEarthworks());

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(plan, world, evaluation);
        return evaluation;
    }

    private static ImmutableArray<RoadSectionSurface> Surfaces(RoadPlan plan, IWorldReaders world) =>
        new RoadPlanEvaluator(RoadRulesOfData.Rules).SurfacesOf(plan, world);

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadPlanSection Section(Mm2 start, Mm2 end, int widthMm) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]), widthMm);
}
