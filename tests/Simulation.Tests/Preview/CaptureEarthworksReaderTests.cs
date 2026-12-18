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
using TheGrass.Simulation.Tests.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

// Story herramientas-de-trazado 015b-2: a roads plan is priced over a capture as over the state (ADR-0016 D8).
public sealed class CaptureEarthworksReaderTests
{
    public enum Scenario
    {
        Plain,
        NoBuildingCell,
        ColumnLockedByAChannel,
        ForeignUnfinishedOrder,
        StandingWallBesideTheDig,
        StockpileUnderTheFootprint,
    }

    private const int ChunkSide = 16;
    private const int MapSide = 4 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const int RoadWidthMm = 4_000;
    private const byte Silt = 0;
    private const byte StoneWall = 0;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly RoadGroupId Group = new(5);
    private static readonly RoadGroupId OtherGroup = new(6);
    private static readonly IReadOnlyList<Substrate> Substrates = [Soil()];

    // The strip a segment of the plan covers: two cells wide, along the column of the crossing.
    private static readonly CellIndex[] Strip = [.. Enumerable.Range(44, 13).SelectMany(z => new[] { At(50, z), At(51, z) })];

    // CA-H015b-1
    [Fact]
    public void Evaluate_APlanOverAWorldWithRoads_GivesTheSameEvaluationOverTheCaptureAsOverTheState()
    {
        var world = new World(Scenario.Plain);

        var (fromState, fromCapture) = (world.EvaluateOverTheState(), world.EvaluateOverTheCapture());

        Assert.NotEmpty(fromState.Costs);
        Assert.Equal(fromState.Fingerprint(), fromCapture.Fingerprint());
        Assert.Equal(fromState.Parts.Select(part => part.Class), fromCapture.Parts.Select(part => part.Class));
    }

    // CA-H015b2-1
    [Theory]
    [InlineData(Scenario.Plain, 0)]
    [InlineData(Scenario.NoBuildingCell, 1)]
    [InlineData(Scenario.ColumnLockedByAChannel, 2)]
    [InlineData(Scenario.ForeignUnfinishedOrder, 3)]
    [InlineData(Scenario.StandingWallBesideTheDig, 4)]
    [InlineData(Scenario.StockpileUnderTheFootprint, 0)]
    public void Evaluate_ASegmentOverTheCapture_GivesTheCodeAndTheSegmentsOfTheState(Scenario scenario, int rejection)
    {
        var world = new World(scenario);
        var expected = new[]
        {
            ReasonCode.None,
            WorkOrderRejections.BuildingInFootprint,
            WorkOrderRejections.HydraulicWork,
            WorkOrderRejections.OverlapsWorkOrder,
            WorkOrderRejections.WallWithoutSupport,
        }[rejection];

        var (fromState, fromCapture) = (world.StripOverTheState(), world.StripOverTheCapture());

        Assert.Equal(expected, fromState.Reason);
        Assert.Equal(fromState.Reason, fromCapture.Reason);
        Assert.Equal(fromState.Footprint, fromCapture.Footprint);
        Assert.Equal(Describe(fromState), Describe(fromCapture));
        Assert.Equal(world.EvaluateOverTheState().Fingerprint(), world.EvaluateOverTheCapture().Fingerprint());
    }

    [Fact]
    public void Evaluate_AStockpileUnderTheFootprint_AddsItsEmptyingFirstAsTheStateDoes()
    {
        var world = new World(Scenario.StockpileUnderTheFootprint);

        var segments = world.StripOverTheCapture().Segments;

        Assert.Equal([SegmentTask.Emptying], segments.Take(1).Select(segment => segment.Task));
    }

    // CA-H015b-4
    [Fact]
    public void Readers_OfferNoWater_SoNoPartOfAPlanDependsOnIt()
    {
        var world = new World(Scenario.Plain);

        IWorldReaders readers = world.CaptureReaders();
        Assert.Null(readers.Water);
        Assert.Equal(
            world.EvaluateOverTheState().Parts.Select(part => part.Class),
            world.EvaluateOverTheCapture().Parts.Select(part => part.Class));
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

    // Bumpy ground, so that every strip needs cuts and fills, and a road that the plan crosses.
    private sealed class World
    {
        private const int ChunkSideMm = ChunkSide * GridResolve.CellSizeMm;

        private readonly TerrainGrid _grid;
        private readonly RoadNetwork _network = new(4, 4, ChunkSideMm);
        private readonly WorkOrders _orders = new();
        private readonly Stockpiles _stockpiles;
        private readonly PublisherRegistry _registry = new();
        private readonly RoadWorkOrders _earthworks;
        private readonly RoadPlan _plan;
        private readonly int _depth;
        private WorldCapture? _capture;

        public World(Scenario scenario)
        {
            // The cut that reaches the wall has to go under its base.
            _depth = scenario == Scenario.StandingWallBesideTheDig ? 3 * Metre : Metre / 2;
            _grid = new TerrainGrid(Terrain(scenario));
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            _stockpiles = SurplusDoubles.Empty(resources);
            var surplus = SurplusDoubles.Surplus(_grid, _orders, _stockpiles, ["silt"], Substrates, MapSide);
            var clearing = new ClearingOfStores(
                _stockpiles,
                new StockpilePlacement(_grid, new NoObstacles(), _orders, _stockpiles),
                new NoCarrier(),
                new NoStorages());
            var validation = new WorkOrderValidation(
                _grid, Substrates, TerraformingSamples.Parameters, _orders, surplus, clearing);
            _earthworks = new RoadWorkOrders(
                validation, _orders, SurplusDoubles.CancelHandler(_grid, _orders, ["silt"], Substrates));
            _registry.Register(new RoadNetworkPublisher(_network));
            _registry.Register(new EarthworksPublisher(_orders, _stockpiles, () => []));
            AddTheRoadThePlanCrosses();
            _plan = new RoadPlan(
            [
                new(new Stroke([new(new(100_000, 80_000)), new(new(100_000, 120_000))], [default(Primitive)]), RoadWidthMm),
            ]);
            Prepare(scenario, validation, resources);
        }

        public PlanEvaluation EvaluateOverTheState() =>
            Evaluate(new RoadStateReaders(_network, _grid, _earthworks));

        public PlanEvaluation EvaluateOverTheCapture() => Evaluate(CaptureReaders());

        public CaptureReaders CaptureReaders() =>
            new CaptureReaders(Capture(), Substrates, TerraformingSamples.Parameters);

        public WorkOrderEvaluation StripOverTheState() => _earthworks.Evaluate(Group, Cut());

        public WorkOrderEvaluation StripOverTheCapture() => CaptureReaders().Earthworks.Evaluate(Group, Cut());

        private TargetCell[] Cut() =>
            [.. Strip.Select(cell => new TargetCell(cell, new Elevation(_grid.Surface(cell).Units - _depth)))];

        private static PlanEvaluation Evaluate(IWorldReaders readers)
        {
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(
                new RoadPlan(
                [
                    new(new Stroke(
                        [new(new(100_000, 80_000)), new(new(100_000, 120_000))], [default(Primitive)]), RoadWidthMm),
                ]),
                readers,
                evaluation);
            return evaluation;
        }

        private static InitialTerrain Terrain(Scenario scenario)
        {
            var surface = Enumerable.Range(0, Cells)
                .Select(cell => Ground + ((((cell % MapSide) * 7) + ((cell / MapSide) * 3)) % 5 * (Metre / 10)))
                .ToArray();
            var occupancy = new byte[Cells];
            if (scenario == Scenario.NoBuildingCell)
            {
                occupancy[At(50, 50).Value] = (byte)CellOccupancy.NoBuilding;
            }

            return new()
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(Silt, Cells).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Silt, Cells).ToArray(),
                BottomTop = surface.Select(level => level - Metre).ToArray(),
                Occupancy = occupancy,
            };
        }

        private void AddTheRoadThePlanCrosses()
        {
            var road = _network.AddRoad();
            var (start, end) = (new Mm2(80_000, 100_000), new Mm2(120_000, 100_000));
            var section = _network.AddSection(new(
                road, _network.AddNode(start, 0), _network.AddNode(end, 0), 0, RoadWidthMm, RoadPlanMode.Straight,
                RoadProfileMode.FollowTerrain, new Stroke([new(start), new(end)], [default(Primitive)])));
            _network.Transition(section, RoadSectionState.UnderConstruction);
            _network.Transition(section, RoadSectionState.Built);
        }

        private void Prepare(Scenario scenario, WorkOrderValidation validation, ResourceState resources)
        {
            switch (scenario)
            {
                case Scenario.ColumnLockedByAChannel:
                    var editor = new TerrainEditor(_grid);
                    var channels = Strip.Select(cell => new FaceChannelRow(Shape.EastFace(cell), 40, 3_000, 2_000, 1000, false));
                    Assert.Empty(editor.Apply(TerrainEdit.ChannelPlacement(channels.ToArray())));
                    break;
                case Scenario.ForeignUnfinishedOrder:
                    _orders.Create(
                        [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new(At(50, 50), new Elevation(Ground - Metre))])],
                        [At(50, 50)],
                        group: OtherGroup);
                    break;
                case Scenario.StandingWallBesideTheDig:
                    BuildWall(validation);
                    break;
                case Scenario.StockpileUnderTheFootprint:
                    var site = new StorageSites(resources).Create();
                    _stockpiles.MarkPrepared(_stockpiles.Add([At(50, 50), At(51, 50)], site));
                    break;
            }
        }

        // A wall of stone in the strip, finished, as it stands after the work.
        private void BuildWall(WorkOrderValidation validation)
        {
            var line = new WallLine([At(51, 46), At(51, 47), At(51, 48)], StepDirection.West, StoneWall);
            var built = validation.Evaluate([], [line]);
            Assert.True(built.IsBuildable);
            var order = _orders.Create([.. built.Segments], [.. built.Footprint], [.. built.Walls]);
            foreach (var segment in _orders.Segments.Of(order).ToArray())
            {
                Assert.True(_orders.TryMove(segment, SegmentState.InProgress));
                Assert.True(_orders.TryMove(segment, SegmentState.Finished));
            }

            // The order is over, so that only its wall is left of it.
            _ = _orders.TryMove(order, WorkOrderState.Started);
            _ = _orders.TryMove(order, WorkOrderState.Finished);
            Assert.True(_orders.TryGetState(order, out var state) && state == WorkOrderState.Finished);
            Assert.NotEmpty(StandingWalls.Finished(_orders));
        }

        private WorldCapture Capture()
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
