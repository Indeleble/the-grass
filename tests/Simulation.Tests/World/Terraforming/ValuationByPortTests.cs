using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story 015b-1: the validation reads the orders and the stores through ports, so a capture can answer them too.
public class ValuationByPortTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // CA-H015b1-1
    [Fact]
    public void Evaluate_ACellTheSitesSayIsOverlapped_IsRejectedWithoutAnyWorkOrders()
    {
        var sites = new SitesDouble { Overlapped = [Cell(20, 20)] };

        var evaluation = Validation(sites).Evaluate(Dig(Cell(20, 20)).AsSpan());

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, evaluation.Reason);
    }

    // CA-H015b1-2
    [Fact]
    public void Evaluate_ADigBesideAStandingWallOfTheSites_LosesItsSupport()
    {
        var wall = new StandingWall(Cell(21, 20), new Elevation(Ground), new Elevation(Ground + Metre), StepDirection.North);
        var sites = new SitesDouble { Walls = [wall] };

        var evaluation = Validation(sites).Evaluate(Dig(Cell(20, 20)).AsSpan());

        Assert.Equal(WorkOrderRejections.WallWithoutSupport, evaluation.Reason);
    }

    [Fact]
    public void Evaluate_TheSameDigWithoutTheWall_IsBuildable()
    {
        var evaluation = Validation(new SitesDouble()).Evaluate(Dig(Cell(20, 20)).AsSpan());

        Assert.NotEqual(WorkOrderRejections.WallWithoutSupport, evaluation.Reason);
        Assert.True(evaluation.IsBuildable);
    }

    // CA-H015b1-3
    [Fact]
    public void Evaluate_AStoreTheStoresSayIsUnderTheFootprint_StartsWithItsEmptying()
    {
        var stores = new StoresDouble(new ClearingStore(new SiteId(7), [Cell(20, 20)]));

        var evaluation = Validation(new SitesDouble(), stores).Evaluate(Dig(Cell(20, 20)).AsSpan());

        Assert.Equal(SegmentTask.Emptying, evaluation.Segments[0].Task);
        Assert.Equal([Cell(20, 20)], evaluation.Segments[0].Cells.Select(cell => cell.Cell));
    }

    private static WorkOrderValidation Validation(IWorkOrderSites sites, IStoreSites? stores = null) =>
        new(Terrain(), [Soil()], TerraformingSamples.Parameters, sites, new NoForecast(), stores);

    private static ImmutableArray<TargetCell> Dig(CellIndex cell) => [new(cell, new Elevation(Ground - (Metre / 2)))];

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static TerrainGrid Terrain()
    {
        var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[Side * Side],
            BottomSubstrate = new byte[Side * Side],
            BottomTop = surface.Select(level => level - Metre).ToArray(),
            Occupancy = new byte[Side * Side],
        });
    }

    private static Substrate Soil() => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = 25,
    };

    private sealed class SitesDouble : IWorkOrderSites
    {
        public HashSet<CellIndex> Overlapped { get; init; } = [];

        public StandingWall[] Walls { get; init; } = [];

        public bool IsOverlapped(CellIndex cell, in RoadSite site) => Overlapped.Contains(cell);

        public bool IsOfEarlierSegment(CellIndex cell, in RoadSite site) => false;

        public bool IsPlannedByRoad(in RoadSite site, in TargetCell planned) => false;

        public bool GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site) => false;

        public IEnumerable<StandingWall> FinishedWalls() => Walls;
    }

    private sealed class StoresDouble(params ClearingStore[] stores) : IStoreSites
    {
        public IReadOnlyList<ClearingStore> StoresOn(IReadOnlyCollection<CellIndex> footprint) =>
            [.. stores.Where(store => store.Cells.Any(footprint.Contains))];
    }

    private sealed class NoForecast : ISurplusForecast
    {
        public IReadOnlyList<int> AutomaticsFor(IReadOnlyList<long> cuts, IReadOnlyList<CellIndex> footprint) =>
            [.. cuts.Select(_ => 0)];
    }
}
