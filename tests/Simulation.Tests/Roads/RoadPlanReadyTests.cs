using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 010b-1: what a plan needs before it can be confirmed.
public sealed class RoadPlanReadyTests
{
    private const int Width = 4_000;
    private const int CellMm = 2_000;
    private const int CellsPerRow = 128;

    // The row of cells just south of the road along z = 100 m, with centres at z = 101 m.
    private const int Row = 50;

    // A dome with its top on the junction: level there, falling away ever faster.
    private static readonly ITerrainReader Dome = TestTerrain.Of((x, z) =>
    {
        var (east, south) = ((long)x - 100_000, (long)z - 100_000);

        return -(int)Math.Min(((east * east) + (south * south)) / 10_000, 100_000);
    });

    // ADR-0016 D4: the strip leaves the platform over junction_ramp_m, with no step at its edge.
    [Fact]
    public void Strip_LeavingAPlatformOnCurvedGround_RampsFromItToTheProfile()
    {
        var alone = Levels(Surfaces(new RoadPlan([AlongX]), World(Dome))[0]);
        var surface = Surfaces(new RoadPlan([AlongX, AlongZ]), World(Dome))[0];
        var strip = Levels(surface);
        var platform = Assert.Single(surface.Platforms);
        var inPlatform = platform.Cells.Select(cell => cell.Value).ToHashSet();

        var edge = Columns().First(column => column > 50 && !inPlatform.Contains(Cell(column)));
        var plane = platform.Plane.HeightAt(CentreOf(Cell(edge)));
        var bare = alone[Cell(edge)];

        Assert.True(Math.Abs(bare - plane) > 400, "The ground is not curved enough to show a step.");
        Assert.True(
            Math.Abs(strip[Cell(edge)] - plane) * 2 < Math.Abs(bare - plane),
            $"Step of {strip[Cell(edge)] - plane} at the edge; the bare profile is {bare - plane} off.");

        // Past the ramp, 8 m after a platform that ends within 4 m of the node, the profile is untouched.
        Assert.All([43, 44, 56, 57], column => Assert.Equal(alone[Cell(column)], strip[Cell(column)]));
    }

    // Story criterion 2: the earthworks refuse a section.
    [Fact]
    public void SectionTheEarthworksReject_IsNotBuildable_WithTheirReason_AndHasNoCost()
    {
        var earthworks = new RejectingEarthworks(WorkOrderRejections.BuildingInFootprint);

        var evaluation = Evaluate(new RoadPlan([AlongX]), new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat, earthworks));

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        var reason = Assert.Single(part.Reasons);
        Assert.Equal("earthworks_rejected", reason.Code);
        Assert.Equal([WorkOrderRejections.BuildingInFootprint.Id], reason.Parameters);
        Assert.Empty(evaluation.Costs);
    }

    // Story criterion 3: a T 7 m from a sharp bend, which never fuses with it, leaves the bend no room. The
    // spur is narrow, so that its surface stays clear of the other road of the bend.
    [Fact]
    public void SplitThatLeavesANeighbourJunctionOverlapping_ReachesASectionOfThePlan()
    {
        var network = new RoadTestNetwork();
        var bend = new Mm2(100_000, 100_000);
        network.AddSection(bend, 0, new(140_000, 100_000), 0, Width, RoadProfileMode.FollowTerrain);
        var away = new Mm2(117_321, 110_000);
        network.AddSection(bend, 0, away, 0, Width, RoadProfileMode.FollowTerrain);
        var plan = new RoadPlan([Section(new(107_000, 80_000), new(107_000, 100_000)) with { WidthMm = 1_500 }]);

        var part = Assert.Single(Evaluate(plan, new RoadTestWorld(network, TestTerrain.Flat)).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.Overlap);
    }

    private static RoadPlanSection AlongX => Section(new(80_000, 100_000), new(120_000, 100_000));

    private static RoadPlanSection AlongZ => Section(new(100_000, 80_000), new(100_000, 120_000));

    private static IEnumerable<int> Columns() => Enumerable.Range(40, 20);

    private static int Cell(int column) => (Row * CellsPerRow) + column;

    private static Mm2 CentreOf(int cell) =>
        new((cell % CellsPerRow * CellMm) + (CellMm / 2), (cell / CellsPerRow * CellMm) + (CellMm / 2));

    private static Dictionary<int, int> Levels(RoadSectionSurface surface) =>
        surface.Strip.ToDictionary(cell => cell.Cell.Value, cell => cell.Target.Units);

    private static RoadTestWorld World(ITerrainReader terrain) => new(new RoadTestNetwork(), terrain);

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(plan, world, evaluation);
        return evaluation;
    }

    private static ImmutableArray<RoadSectionSurface> Surfaces(RoadPlan plan, IWorldReaders world) =>
        new RoadPlanEvaluator(RoadRulesOfData.Rules).SurfacesOf(plan, world);

    private static RoadPlanSection Section(Mm2 start, Mm2 end) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]), Width);

    private sealed class RejectingEarthworks(ReasonCode reason) : IRoadEarthworksReader
    {
        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) => new(reason, [], [], []);
    }
}
