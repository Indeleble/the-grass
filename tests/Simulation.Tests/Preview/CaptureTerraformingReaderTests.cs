using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

// Story herramientas-de-trazado 086: the terraforming plan is evaluated over a capture as over the state (ADR-0016 D8).
public sealed class CaptureTerraformingReaderTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 4 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Silt = 0;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly IReadOnlyList<Substrate> Substrates = [Soil()];
    private static readonly CellIndex[] FreeStrip = [At(10, 10), At(11, 10), At(10, 11), At(11, 11)];
    private static readonly CellIndex[] OrderedStrip = [At(30, 30), At(31, 30)];

    // CA-H086-3
    [Fact]
    public void Evaluate_AFreeArea_GivesTheEvaluationOfTheState()
    {
        var world = new World();

        var (fromState, fromCapture) = (world.OverTheState(FreeStrip), world.OverTheCapture(FreeStrip));

        Assert.Equal(ReasonCode.None, fromState.Reason);
        Assert.NotEmpty(fromState.Segments);
        AssertSame(fromState, fromCapture);
    }

    // CA-H086-3, and CA-76 in its part of reading
    [Fact]
    public void Evaluate_AnAreaOverAConfirmedOrder_GivesOverlapsWorkOrderInBoth()
    {
        var world = new World();

        var (fromState, fromCapture) = (world.OverTheState(OrderedStrip), world.OverTheCapture(OrderedStrip));

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, fromState.Reason);
        AssertSame(fromState, fromCapture);
    }

    // CA-H086-2
    [Fact]
    public void Terraforming_ReadersWithoutTheParameters_RejectItWithAMessage()
    {
        var world = new World();
        IWorldReaders readers = new CaptureReaders(world.Capture());

        var error = Assert.Throws<NotSupportedException>(() => readers.Terraforming);

        Assert.NotEmpty(error.Message);
    }

    // CA-H086-4
    [Fact]
    public void FakeTerraformingReader_GivesTheFixedEvaluationAndRecordsTheCalls()
    {
        var fixedEvaluation = new WorkOrderEvaluation(WorkOrderRejections.OverlapsWorkOrder, [], [], []);
        var fake = new FakeTerraformingReader(fixedEvaluation);
        var area = new[] { new TargetCell(At(1, 1), new Elevation(Ground)) };

        var evaluation = fake.Evaluate(area);

        Assert.Same(fixedEvaluation, evaluation);
        Assert.Equal(area, Assert.Single(fake.Calls).Area);
    }

    // Story herramientas-de-trazado 093b: what the preview fingerprints is what the owner will compare with.
    [Fact]
    public void Evaluate_ATrenchOverACapture_FingerprintsItsOrderAsTheStateDoes()
    {
        var world = new World();
        var evaluator = new TerraformingPlanEvaluator(new SubstrateCatalogue(Substrates, ["silt"]));
        var readers = new CaptureReaders(world.Capture(), Substrates, TerraformingSamples.Parameters);
        var plan = new TerraformingPlan(
            TerraformingAction.Excavate,
            TerraformingForm.Line,
            [[new Mm2(10_000, 20_000), new Mm2(20_000, 20_000)]],
            2_000,
            Metre);
        var evaluation = new PlanEvaluation();

        evaluator.Evaluate(plan, readers, evaluation);

        var area = evaluator.CommandOf(plan, readers, default).Area;
        Assert.NotEmpty(area);
        Assert.Equal(world.OfTheState(area), evaluation.OrderFingerprint);
    }

    private static void AssertSame(WorkOrderEvaluation expected, WorkOrderEvaluation actual)
    {
        Assert.Equal(expected.Reason, actual.Reason);
        Assert.Equal(expected.Footprint, actual.Footprint);
        Assert.Equal(expected.Work, actual.Work);
        Assert.Equal(Describe(expected), Describe(actual));
        Assert.Equal(expected.Walls.Count, actual.Walls.Count);
    }

    private static string Describe(WorkOrderEvaluation evaluation) => string.Join(
        ';',
        evaluation.Segments.Select(segment => $"{segment.Task}:{segment.Work.Milliseconds}:"
            + string.Join(',', segment.Cells.Select(cell => $"{cell.Cell.Value}@{cell.Target.Units}"))));

    private static CellIndex At(int x, int z) => new((z * MapSide) + x);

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

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class NoCarrier : IReservationCarrier
    {
        public void Follow(SiteId source, SiteId destination, LotVariant variant, long quantity)
        {
        }
    }

    private sealed class NoStorages : IStoragePort
    {
        public IReadOnlyList<ClearingStore> StoragesOn(IReadOnlyCollection<CellIndex> footprint) => [];

        public bool IsWet(SiteId storage) => false;

        public void Empty(SiteId storage, IReadOnlyCollection<CellIndex> footprint)
        {
        }
    }

    // Bumpy ground and one confirmed order, as the step publishes them.
    private sealed class World
    {
        private readonly TerrainGrid _grid;
        private readonly WorkOrders _orders = new();
        private readonly Stockpiles _stockpiles;
        private readonly PublisherRegistry _registry = new();
        private readonly WorkOrderValidation _validation;
        private WorldCapture? _capture;

        public World()
        {
            _grid = new TerrainGrid(Terrain());
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            _stockpiles = SurplusDoubles.Empty(resources);
            var surplus = SurplusDoubles.Surplus(_grid, _orders, _stockpiles, ["silt"], Substrates, MapSide);
            var clearing = new ClearingOfStores(
                _stockpiles,
                new StockpilePlacement(_grid, new NoObstacles(), _orders, _stockpiles),
                new NoCarrier(),
                new NoStorages());
            _validation = new WorkOrderValidation(
                _grid, Substrates, TerraformingSamples.Parameters, _orders, surplus, clearing);
            _registry.Register(new RoadNetworkPublisher(new RoadNetwork(4, 4, ChunkSide * GridResolve.CellSizeMm)));
            _registry.Register(new EarthworksPublisher(_orders, _stockpiles, () => []));
            var ordered = Dig(OrderedStrip);
            _orders.Create([.. ordered.Segments], [.. ordered.Footprint]);
        }

        public WorkOrderEvaluation OverTheState(CellIndex[] strip) => _validation.Evaluate(Cut(strip));

        public PlanFingerprint OfTheState(ImmutableArray<TargetCell> area) =>
            WorkOrderFingerprint.Of([_validation.Evaluate(area.AsSpan())], _grid, Substrates);

        public WorkOrderEvaluation OverTheCapture(CellIndex[] strip) =>
            new CaptureReaders(Capture(), Substrates, TerraformingSamples.Parameters).Terraforming.Evaluate(Cut(strip));

        public WorldCapture Capture()
        {
            if (_capture is not null)
            {
                return _capture;
            }

            _registry.Publish(default(StepContext) with { Step = 1 });
            Assert.True(_registry.View.TryTakeNext(out var publication));
            var roads = Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
            var earthworks = Assert.Single(publication.Shared<PublishedEarthworks>().ToArray());
            _registry.View.Release(publication);
            var chunks = Enumerable.Range(0, Shape.ChunkCount).Select(chunk => CapturedChunkOf(new TerrainChunk(chunk)));

            return _capture = new WorldCapture(1, Shape, chunks, new CapturedObjects(roads, earthworks));
        }

        private WorkOrderEvaluation Dig(CellIndex[] strip) => _validation.Evaluate(Cut(strip));

        private TargetCell[] Cut(CellIndex[] strip) =>
            [.. strip.Select(cell => new TargetCell(cell, new Elevation(_grid.Surface(cell).Units - (Metre / 2))))];

        private static InitialTerrain Terrain()
        {
            var surface = Enumerable.Range(0, Cells)
                .Select(cell => Ground + ((((cell % MapSide) * 7) + ((cell / MapSide) * 3)) % 5 * (Metre / 10)))
                .ToArray();
            return new()
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(Silt, Cells).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Silt, Cells).ToArray(),
                BottomTop = surface.Select(level => level - Metre).ToArray(),
                Occupancy = new byte[Cells],
            };
        }

        private CapturedChunk CapturedChunkOf(TerrainChunk chunk)
        {
            var count = ChunkDeltaSet.ValuesPerChunk;
            var (relief, occupancy, locks) = (new int[count], new byte[count], new byte[count]);
            var (topSubstrate, topThickness, bottomSubstrate) = (new byte[count], new int[count], new byte[count]);
            var (bottomTop, fillCount) = (new int[count], new ushort[count]);
            var first = ((chunk.Value / Shape.ChunksX) * ChunkSide * MapSide) + ((chunk.Value % Shape.ChunksX) * ChunkSide);
            for (var slot = 0; slot < count; slot++)
            {
                var cell = new CellIndex(first + ((slot / ChunkSide) * MapSide) + (slot % ChunkSide));
                relief[slot] = _grid.Surface(cell).Units;
                occupancy[slot] = (byte)_grid.Occupancy(cell);
                locks[slot] = _grid.IsColumnLocked(cell) ? (byte)1 : (byte)0;
                var column = _grid.Column(cell);
                (topSubstrate[slot], topThickness[slot]) = (column.TopLayerSubstrate, column.TopLayerThickness);
                (bottomSubstrate[slot], bottomTop[slot]) = (column.BottomSubstrate, column.BottomTop.Units);
            }

            return new CapturedChunk(
                chunk,
                new ChunkGroundLayers(relief, occupancy, locks),
                new ChunkColumnLayers(topSubstrate, topThickness, bottomSubstrate, bottomTop, fillCount, []));
        }
    }
}
