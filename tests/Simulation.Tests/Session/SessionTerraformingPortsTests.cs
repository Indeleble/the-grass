using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The adapters terraforming reads the game of the root through (story montaje-020a).</summary>
public sealed class SessionTerraformingPortsTests
{
    private const int Side = 8;
    private const int CellMm = 2_000;

    // A sheet counts 40 units to the millimetre over a cell of 2 x 2 m.
    private const int WaterUnitsPerMm = 40;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 8);

    private static IContentTable<ResourceDefinition> Resources { get; } =
        SessionBase.TableOf<ResourceDefinition>(SessionFixture.Content);

    // CA-MON020a-1
    [Fact]
    public void NearestFreeCell_WithEveryCellFree_IsTheOneOfThePoint()
    {
        var search = new GridNearestFreeCell(Shape);

        Assert.True(search.TryFind(Centre(5), Centre(3), _ => true, out var cell));
        Assert.Equal(Cell(5, 3), cell);
    }

    // CA-MON020a-1: the four neighbours are as far, and the upper one has the lowest index.
    [Theory]
    [InlineData("27", 3, 2)]
    [InlineData("27,19", 2, 3)]
    [InlineData("27,19,26", 4, 3)]
    [InlineData("27,19,26,28", 3, 4)]
    [InlineData("27,19,26,28,35", 2, 2)]
    public void NearestFreeCell_AtTheSameDistance_IsTheLowerCell(string takenCells, int x, int z)
    {
        var taken = takenCells.Split(',').Select(int.Parse).ToArray();
        var search = new GridNearestFreeCell(Shape);

        Assert.True(search.TryFind(Centre(3), Centre(3), cell => !taken.Contains(cell.Value), out var found));
        Assert.Equal(Cell(x, z), found);
    }

    // CA-MON020a-1: the distance is to the point, not to the cell that holds it.
    [Fact]
    public void NearestFreeCell_MeasuresFromThePoint()
    {
        var search = new GridNearestFreeCell(Shape);

        Assert.True(search.TryFind(
            Centre(3) + 900, Centre(3), cell => cell != Cell(3, 3), out var found));
        Assert.Equal(Cell(4, 3), found);
    }

    // CA-MON020a-1
    [Fact]
    public void NearestFreeCell_WithNoneFree_SaysSo()
    {
        Assert.False(new GridNearestFreeCell(Shape).TryFind(Centre(3), Centre(3), _ => false, out _));
    }

    // Story montaje-048: what is asked is dear, so only the cells around the point are asked about.
    [Fact]
    public void NearestFreeCell_WithEveryCellFree_AsksOnlyAroundThePoint()
    {
        var asked = 0;
        var search = new GridNearestFreeCell(new GridShape(512, 512, chunkSideCells: 8));

        Assert.True(search.TryFind(
            Centre(256),
            Centre(256),
            _ =>
            {
                asked++;
                return true;
            },
            out _));
        Assert.InRange(asked, 1, 9);
    }

    // CA-MON020a-1: the same answer as looking at every cell, with ties and points outside the map.
    [Fact]
    public void NearestFreeCell_OnAnyMap_IsTheOneOfAnExhaustiveSearch()
    {
        var random = new Random(20261228);
        for (var map = 0; map < 2_000; map++)
        {
            var shape = new GridShape(random.Next(1, 13), random.Next(1, 13), chunkSideCells: 1);
            var freeShare = random.NextDouble();
            var free = Enumerable.Range(0, shape.CellCount).Select(_ => random.NextDouble() < freeShare).ToArray();
            var x = PointAlong(random, shape.WidthCells);
            var z = PointAlong(random, shape.HeightCells);

            var found = new GridNearestFreeCell(shape).TryFind(x, z, cell => free[cell.Value], out var nearest);

            var expected = Enumerable.Range(0, shape.CellCount)
                .Where(index => free[index])
                .OrderBy(index => SquaredDistanceMm(shape, index, x, z))
                .ThenBy(index => index)
                .Select(index => (CellIndex?)new CellIndex(index))
                .FirstOrDefault();
            Assert.Equal((map, expected), (map, found ? (CellIndex?)nearest : null));
        }
    }

    // From three cells before the map to three past it, often on the centre or the edge of a cell, where ties are.
    private static long PointAlong(Random random, int cells) =>
        random.Next(-6, (cells * 2) + 7) * (long)(CellMm / 2);

    private static long SquaredDistanceMm(GridShape shape, int index, long xMm, long zMm)
    {
        var cell = shape.CellAt(new CellIndex(index));
        var x = Centre(cell.X) - xMm;
        var z = Centre(cell.Z) - zMm;
        return (x * x) + (z * z);
    }

    // CA-MON020a-2: whole millimetres, never rounded up to what would be seen as water.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(49 * WaterUnitsPerMm, 49)]
    [InlineData((50 * WaterUnitsPerMm) - 1, 49)]
    [InlineData(50 * WaterUnitsPerMm, 50)]
    [InlineData(300 * WaterUnitsPerMm, 300)]
    public void Water_OfAMountedWorld_IsTheDepthOfTheSheet(int units, int depthMm)
    {
        var seeded = new CellIndex(5);
        var session = WithSheet(seeded, units);
        var water = new PublishedStockpileWater(session.Water.Publication);

        Assert.Equal(depthMm, water.DepthMm(seeded));
        Assert.Equal(0, water.DepthMm(new CellIndex(6)));
    }

    // CA-MON020a-2: before the first sheet nothing is known to be wet.
    [Fact]
    public void Water_BeforeAnySheetIsPublished_IsZero()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Equal(0, new PublishedStockpileWater(session.Water.Publication).DepthMm(new CellIndex(5)));
    }

    // CA-MON020a-3
    [Fact]
    public void Ground_IsTakenByARoadAndByAWetStockpile()
    {
        var road = Cell(1, 1);
        var wet = Cell(4, 4);
        var dry = Cell(6, 6);
        var resources = new ResourceState(Resources);
        var stockpiles = NewStockpiles(resources);
        var sites = new StorageSites(resources);
        stockpiles.AddAutomatic(wet, sites.Create());
        stockpiles.AddAutomatic(dry, sites.Create());
        stockpiles.EvaluateWater(new FixedWater(wet, 1_000));

        var ground = new AutomaticStockpileGround(new OneRoad(road), stockpiles);

        Assert.True(ground.IsRoadOrWetPile(road));
        Assert.True(ground.IsRoadOrWetPile(wet));
        Assert.False(ground.IsRoadOrWetPile(dry));
        Assert.False(ground.IsRoadOrWetPile(Cell(7, 0)));
    }

    // CA-MON020a-4: the minimum of each range of the catalogue, in thousandths.
    [Fact]
    public void ExcavatedSoil_WithoutSoil_IsTheMinimumOfTheCatalogue()
    {
        var soil = new SessionPorts().ExcavatedSoilFor(Resources);

        Assert.IsType<AbsentExcavatedSoil>(soil);
        Assert.Equal(new SoilValues(0, 3_500), soil.ValuesOf(default, 0));
    }

    // CA-MON020a-4
    [Fact]
    public void ExcavatedSoil_WithoutSoil_MakesEarthTheCatalogueAccepts()
    {
        var values = new SessionPorts().ExcavatedSoilFor(Resources).ValuesOf(default, 0);

        var lot = Lot.Create(
            Resources,
            "earth",
            1,
            [("substrate", "silt"), ("soil", "with")],
            [("organic_matter_pct", values.OrganicMatterThousandths), ("ph", values.PhThousandths)]);

        Assert.Equal(new Ratio(7, 2), lot.ValueOf("ph"));
    }

    // CA-MON020a-4
    [Fact]
    public void Obstacles_WithoutBuildings_AreNone() =>
        Assert.Equal(StockpileObstacle.None, new SessionPorts().StockpileObstacles.At(Cell(3, 3)));

    // CA-MON020a-4
    [Fact]
    public void Haulage_WithoutLogistics_CarriesNothing()
    {
        var state = new ResourceState(Resources);
        var site = new StorageSites(state).Create();
        var lot = Lot.Create(Resources, "stone", 10);
        new StorageSites(state).Enter(site, lot);

        new SessionPorts().StockpileHaulage.Haul(new StockpileHaul(site, new StockpileId(1), lot.Variant, 10));

        Assert.Equal(10, state.Sites.LotsOf(site).Sum(kept => kept.Quantity));
    }

    // CA-MON020a-4
    [Fact]
    public void RoadFootprints_WithoutRoads_AreNone() =>
        Assert.Empty(new SessionPorts().RoadFootprints.At(Cell(3, 3)));

    // CA-MON020a-5
    [Fact]
    public void AbsentSystems_NameTheSoilAndTheLogistics_ButNoLongerTheRoads()
    {
        var absent = new SessionPorts().AbsentSystems;

        Assert.Contains("soil", absent);
        Assert.DoesNotContain("roads", absent);
        Assert.Contains("logistics", absent);
    }

    // CA-MON020a-5
    [Fact]
    public void AbsentSystems_WithThePortsReplaced_NoLongerListThem()
    {
        var double_ = new Present();

        Assert.DoesNotContain("soil", new SessionPorts { ExcavatedSoil = double_ }.AbsentSystems);
        Assert.DoesNotContain("logistics", new SessionPorts { StockpileHaulage = double_ }.AbsentSystems);
    }

    // CA-MON020a-5
    [Fact]
    public void ExcavatedSoil_OfAHost_TakesThePlaceOfTheNeutral()
    {
        var double_ = new Present();

        Assert.Same(double_, new SessionPorts { ExcavatedSoil = double_ }.ExcavatedSoilFor(Resources));
    }

    // CA-MON020a-6
    [Fact]
    public void Surplus_OnAWorldOfTheRoot_LeavesACutInAnAutomaticStockpile()
    {
        const long CutCubicCentimetres = 4_000_000;
        var session = GameSession.Build(SessionFixture.Request());
        var ports = new SessionPorts();
        var resources = new ResourceState(Resources);
        var stockpiles = NewStockpiles(resources);
        var surplus = new StockpileSurplus(
            stockpiles,
            new StockpilePlacement(session.Terrain, ports.StockpileObstacles, new WorkOrders(), stockpiles),
            new ExcavatedMaterials(
                Resources, [Silt()], ["silt"], ports.ExcavatedSoilFor(Resources)),
            new SurplusGround(
                new GridNearestFreeCell(session.Terrain.Shape),
                new AutomaticStockpileGround(ports.RoadFootprints, stockpiles),
                new PublishedStockpileWater(session.Water.Publication),
                VisibleDepthMm: 20));
        var excavated = new Excavated(
            new CellThickness[] { new(new CellIndex(100), 10_000) },
            [new MaterialVolume(0, true, new Volume(CutCubicCentimetres))]);

        surplus.Deposit(excavated, new StorageSites(resources), default);

        var id = Assert.Single(stockpiles.Ids);
        Assert.True(stockpiles.TryGet(id, out var stockpile));
        Assert.True(stockpile.IsAutomatic);
        Assert.Equal([new CellIndex(100)], stockpile.Cells);
        Assert.Equal(CutCubicCentimetres, stockpiles.ContentOf(id));
    }

    private static long Centre(int coordinate) => (coordinate * CellMm) + (CellMm / 2);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static Stockpiles NewStockpiles(ResourceState resources) => new(
        resources.Sites,
        new Tests.World.Terraforming.RecordedClosures(),
        SessionBase.TableOf<TerraformingParameters>(SessionFixture.Content).Get(0),
        SessionBase.TableOf<TerraformingParameters>(SessionFixture.Content).Get(0).UnderwaterMinDepthM);

    // The water of the root, whose solver hands over a sheet with water on that cell only.
    private static GameSession WithSheet(CellIndex cell, int units)
    {
        var request = SessionFixture.Request();
        var ports = request.Ports with
        {
            WaterSolver = (shape, bed, parameters) =>
            {
                var water = new int[shape.CellCount];
                water[cell.Value] = units;
                return new SeededSheetSolver(DryRiverSolver.Make(shape, bed, parameters), water);
            },
        };
        var session = GameSession.Build(request with { Ports = ports });
        session.Water.Publication.RequestSheet();
        SessionFixture.Run(session, request.DeferredDelaySteps + 1);
        Assert.NotNull(session.Water.Publication.Sheet);
        return session;
    }

    private static Substrate Silt() => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = 25,
    };

    private sealed class SeededSheetSolver(IWaterSolver inner, int[] water) : IWaterSolver
    {
        public void Load(WaterState state) => inner.Load(state);

        public void BeginStep(long worldStep, WaterStepInput input, int substeps) =>
            inner.BeginStep(worldStep, input, substeps);

        public int Advance(int maxSubsteps) => inner.Advance(maxSubsteps);

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
            inner.TryTakeSummary(worldStep, out summary);

        public WaterChunkSummary WaitSummary(long worldStep) => inner.WaitSummary(worldStep);

        public void RequestSheet(long worldStep) => inner.RequestSheet(worldStep);

        public bool TryTakeSheet(out WaterSheet sheet)
        {
            var taken = inner.TryTakeSheet(out sheet);
            if (taken)
            {
                sheet = sheet with { Water = water };
            }

            return taken;
        }

        public WaterSheet WaitSheet(long worldStep) => inner.WaitSheet(worldStep) with { Water = water };

        public WaterState ExportState() => inner.ExportState();

        public void Dispose() => inner.Dispose();
    }

    private sealed class FixedWater(CellIndex wet, int depthMm) : IStockpileWater
    {
        public int DepthMm(CellIndex cell) => cell == wet ? depthMm : 0;
    }

    private sealed class OneRoad(CellIndex cell) : IRoadFootprintReader
    {
        public IReadOnlyList<RoadSegmentFootprint> At(CellIndex at) => at == cell
            ? [new RoadSegmentFootprint(1, new RoadGroupId(1), RoadSegmentStatus.Built, [at], [at], [], [])]
            : [];
    }

    private sealed class Present : IExcavatedSoil, IRoadFootprintReader, IStockpileHaulage
    {
        public SoilValues ValuesOf(ReadOnlyMemory<CellThickness> cut, byte substrate) => default;

        public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => [];

        public void Haul(in StockpileHaul haul)
        {
        }
    }
}
