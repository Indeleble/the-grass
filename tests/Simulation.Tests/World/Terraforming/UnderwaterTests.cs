using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The water over a segment (terraforming, rule 14): what hydrology does to the work, never to its validity.
public class UnderwaterTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;

    // The visible minimum of 50 mm and the hysteresis of 20 of the fixture (CA-19).
    private const int EntersMm = 70;
    private const int StaysMm = 50;
    private const int LeavesMm = 49;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly CellIndex Dug = Cell(20, 20);
    private static readonly CellIndex Untouched = Cell(21, 20);

    // CA-19, CA-40b
    [Theory]
    [InlineData(SegmentState.Pending, EntersMm, SegmentState.Underwater)]
    [InlineData(SegmentState.Pending, EntersMm - 1, SegmentState.Pending)]
    [InlineData(SegmentState.InProgress, EntersMm, SegmentState.Underwater)]
    [InlineData(SegmentState.InProgress, EntersMm - 1, SegmentState.InProgress)]
    public void Run_ACutWithWaterOnACellStillToDig_GoesUnderwaterFromTheEntryDepth(
        SegmentState from, int waterMm, SegmentState expected)
    {
        var world = new World();
        var segment = world.Cut(from, Dug);
        world.Water.Depths[Dug] = waterMm;

        world.Run();

        Assert.Equal(expected, world.StateOf(segment));
    }

    // CA-19
    [Theory]
    [InlineData(StaysMm, SegmentState.Underwater)]
    [InlineData(LeavesMm, SegmentState.Pending)]
    public void Run_ACutUnderwater_LeavesOnlyWhenEveryCellIsBelowTheVisibleDepth(
        int waterMm, SegmentState expected)
    {
        var world = new World();
        var segment = world.Cut(SegmentState.Pending, Dug);
        world.Water.Depths[Dug] = EntersMm;
        world.Run();

        world.Water.Depths[Dug] = waterMm;
        world.Run();

        Assert.Equal(expected, world.StateOf(segment));
    }

    // CA-19: only the cells with a cut pending count.
    [Fact]
    public void Run_WaterOnACellTheSegmentDoesNotCut_ChangesNothing()
    {
        var world = new World();
        var segment = world.Cut(SegmentState.Pending, Dug, Untouched);
        world.Water.Depths[Untouched] = 500;

        world.Run();

        Assert.Equal(SegmentState.Pending, world.StateOf(segment));
    }

    // CA-19: a cell already dug no longer holds the segment either.
    [Fact]
    public void Run_WaterOnACellAlreadyDug_ChangesNothing()
    {
        var world = new World();
        var segment = world.Cut(SegmentState.Pending, Dug, Untouched);
        world.Lower(Dug);
        world.Water.Depths[Dug] = 500;

        world.Run();

        Assert.Equal(SegmentState.Pending, world.StateOf(segment));
    }

    // CA-20: filling under water goes ahead.
    [Fact]
    public void Run_AFillWithWaterOverIt_IsNotTouched()
    {
        var world = new World();
        var segment = world.Order(SegmentTask.Fill, SegmentState.Pending, new Elevation(Ground + Metre), Dug);
        world.Water.Depths[Dug] = 500;

        world.Run();

        Assert.Equal(SegmentState.Pending, world.StateOf(segment));
    }

    // CA-42
    [Fact]
    public void Run_AClosingBatterUnderwater_IsGivenUpAndTheOrderIsCancelled()
    {
        var world = new World();
        var order = world.ClosingOrder(Dug);
        var batter = world.Orders.Segments.Of(order)[^1];
        world.Water.Depths[Dug] = EntersMm;

        world.Run();

        Assert.Equal(SegmentState.Cancelled, world.StateOf(batter));
        Assert.True(world.Orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Cancelled, state);
    }

    // CA-42, rule 4: an order that ends keeps nothing in the stockpiles, whichever way it ends.
    [Fact]
    public void Run_AClosingBatterUnderwater_FreesTheEarthItsOrderKept()
    {
        var world = new World();
        var order = world.ClosingOrder(Dug);
        var kept = world.KeepEarth(order, Cell(40, 40), 1_000);
        Assert.Equal(0, world.FreeAt(kept));
        world.Water.Depths[Dug] = EntersMm;

        world.Run();
        world.ApplyCommands();

        Assert.Empty(CommittedEarth.Of(world.Orders, order));
        Assert.Equal(1_000, world.FreeAt(kept));
    }

    // The command that frees it is only for an order that has ended.
    [Fact]
    public void ReleaseEndedOrder_AnOrderStillClosing_IsRejected()
    {
        var world = new World();
        var order = world.ClosingOrder(Dug);
        var kept = world.KeepEarth(order, Cell(40, 40), 1_000);

        Assert.False(world.TryRelease(order));
        Assert.Equal(0, world.FreeAt(kept));
    }

    [Fact]
    public void ReleaseEndedOrderCodec_WritesAndReadsBackTheOrder()
    {
        var types = new CommandTypeRegistry();
        ReleaseEndedOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ReleaseEndedOrderCodec.AddTo(codecs);
        var command = new ReleaseEndedOrderCommand(new WorkOrderId(7));
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);

        Assert.Equal(command, codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray())));
    }

    // Water never invalidates an order: it only stops the work.
    [Fact]
    public void Run_WaterOverAnOrder_NeverCancelsIt()
    {
        var world = new World();
        var segment = world.Cut(SegmentState.Pending, Dug);
        world.Water.Depths[Dug] = 1_000;

        world.Run();

        Assert.True(world.Orders.Segments.TryGet(segment, out var found));
        Assert.True(world.Orders.TryGetState(found.Order, out var state));
        Assert.Equal(WorkOrderState.ConfirmedNotStarted, state);
    }

    // CA-90: the water of phase 2 of step k is seen in step k itself.
    [Fact]
    public void Step_WhenHydrologyPutsWaterInPhaseTwo_TheSegmentIsUnderwaterAtTheEndOfThatStep()
    {
        var world = new World();
        var segment = world.Cut(SegmentState.Pending, Dug);
        var hydrology = new HydrologyDouble(world.Water, Dug, EntersMm);
        var step = new SimulationStep(
            new WorldTimeParameters(60, 2_400, 15, 0),
            new CommandQueue(new CommandTypeRegistry(), new EmitterTable([], [])),
            [world.Process, hydrology]);

        step.Run();

        Assert.Equal(SegmentState.Underwater, world.StateOf(segment));
    }

    [Fact]
    public void Descriptor_RunsEveryStepAfterThePublicationOfTheWater()
    {
        var descriptor = new World().Process.Descriptor;

        Assert.Equal("terraforming.underwater", descriptor.Id);
        Assert.Equal(StepPhase.PerStep, descriptor.Phase);
        Assert.Equal(["water.publish"], descriptor.After);
    }

    // The stockpiles go by the same criterion (rule 14).
    [Theory]
    [InlineData(EntersMm, true)]
    [InlineData(EntersMm - 1, false)]
    public void Run_AStockpileWithWater_IsWetFromTheEntryDepth(int waterMm, bool isWet)
    {
        var world = new World();
        var stockpile = world.PlaceStockpile(Dug);
        world.Water.Depths[Dug] = waterMm;

        world.Run();

        Assert.True(world.Stockpiles.TryGet(stockpile, out var found));
        Assert.Equal(isWet, found.IsWet);
    }

    [Theory]
    [InlineData(StaysMm, true)]
    [InlineData(LeavesMm, false)]
    public void Run_AWetStockpile_DriesOnlyBelowTheVisibleDepth(int waterMm, bool isWet)
    {
        var world = new World();
        var stockpile = world.PlaceStockpile(Dug);
        world.Water.Depths[Dug] = EntersMm;
        world.Run();

        world.Water.Depths[Dug] = waterMm;
        world.Run();

        Assert.True(world.Stockpiles.TryGet(stockpile, out var found));
        Assert.Equal(isWet, found.IsWet);
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private sealed class WaterDouble : IStockpileWater
    {
        public Dictionary<CellIndex, int> Depths { get; } = [];

        public int DepthMm(CellIndex cell) => Depths.GetValueOrDefault(cell);
    }

    // Puts its water in phase 2, where hydrology publishes it.
    private sealed class HydrologyDouble(WaterDouble water, CellIndex cell, int mm) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("water.publish", StepPhase.PerStep, Cadence.EveryStep, [], []);

        public void Run(in StepContext context) => water.Depths[cell] = mm;
    }

    private sealed class Obstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class Haulage : IStockpileHaulage
    {
        public void Haul(in StockpileHaul haul)
        {
        }
    }

    private sealed class World
    {
        private readonly TerrainGrid _terrain = Flat();
        private readonly CommandQueue _queue;
        private readonly StorageSites _storage;
        private long _step;

        public World()
        {
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            _storage = new StorageSites(resources);
            Stockpiles = new Stockpiles(resources.Sites, new RecordedClosures(), TerraformingSamples.Parameters, visibleMinDepthM: 0.05);
            var types = new CommandTypeRegistry();
            StockpileCommands.Register(types, new LotVariantCodec(SurplusDoubles.Catalogue));
            ReleaseEndedOrder.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["haulage", "terraforming"], []));
            _queue.RegisterHandler(new ReleaseEndedOrderHandler(
                Orders,
                _storage,
                new ExcavatedMaterials(SurplusDoubles.Catalogue, [], [], new SurplusDoubles.FixedSoil()),
                TerraformingSamples.Parameters));
            _queue.RegisterHandler<PlaceStockpileCommand>(new StockpileHandler(
                Stockpiles,
                new StockpilePlacement(_terrain, new Obstacles(), Orders, Stockpiles),
                _storage,
                new TerrainEditor(_terrain),
                Water,
                new Haulage()));
            Process = new UnderwaterProcess(
                Orders, _terrain, Stockpiles, Water, TerraformingSamples.Parameters,
                _queue.SinkForSystem("terraforming"));
        }

        public void ApplyCommands() => _queue.ApplyPending(++_step);

        public bool TryRelease(WorkOrderId order)
        {
            var ticket = _queue.SinkForSystem("terraforming").Emit(new ReleaseEndedOrderCommand(order));
            ApplyCommands();
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome.Applied;
        }

        public (SiteId Site, LotVariant Variant) KeepEarth(WorkOrderId order, CellIndex at, long quantity)
        {
            var id = PlaceStockpile(at);
            Assert.True(Stockpiles.TryGet(id, out var stockpile));
            _storage.Enter(stockpile.Site, Lot.Create(
                SurplusDoubles.Catalogue, "earth", quantity, [("substrate", "silt"), ("soil", "without")]));
            var variant = Stockpiles.LotsOf(id)[0].Variant;
            _storage.Commit(stockpile.Site, variant, CommittedEarth.GroupOf(Orders, order), quantity);
            var cut = Orders.Segments.Of(order)[0];
            Orders.Segments.Keep(cut, [new EarthSource(stockpile.Site, variant, quantity, cut)]);
            return (stockpile.Site, variant);
        }

        public long FreeAt((SiteId Site, LotVariant Variant) kept) => _storage.FreeAt(kept.Site, kept.Variant);

        public WorkOrders Orders { get; } = new();

        public Stockpiles Stockpiles { get; }

        public WaterDouble Water { get; } = new();

        public UnderwaterProcess Process { get; }

        public void Run() => Process.Run(default);

        public SegmentState StateOf(SegmentId segment)
        {
            Assert.True(Orders.Segments.TryGet(segment, out var found));
            return found.State;
        }

        // A cut of a metre over each cell, in the state given.
        public SegmentId Cut(SegmentState state, params CellIndex[] cells) =>
            Order(SegmentTask.Cut, state, new Elevation(Ground - Metre), cells, cut: cells[0]);

        public SegmentId Order(SegmentTask task, SegmentState state, Elevation target, params CellIndex[] cells) =>
            Order(task, state, target, cells, cut: cells[0]);

        public void Lower(CellIndex cell) =>
            new TerrainEditor(_terrain).Apply(TerrainEdit.Excavation(new[] { new CellThickness(cell, Metre) }));

        // An order cancelled after it started, with a batter of closing in progress over the cell.
        public WorkOrderId ClosingOrder(CellIndex cell)
        {
            var first = Cut(SegmentState.Pending, cell);
            Orders.Segments.TryGet(first, out var cut);
            Assert.True(Orders.TryMove(cut.Order, WorkOrderState.Started));
            Assert.True(Orders.TryMove(first, SegmentState.Cancelled));
            Assert.True(Orders.TryMove(cut.Order, WorkOrderState.Closing));
            var batter = Orders.AddClosingSegment(
                cut.Order,
                new SegmentDefinition(
                    SegmentTask.Cut, new Duration(1), [new TargetCell(cell, new Elevation(Ground - Metre))]));
            Assert.True(Orders.TryMove(batter, SegmentState.InProgress));
            return cut.Order;
        }

        public StockpileId PlaceStockpile(CellIndex cell)
        {
            var ticket = _queue.PlayerInbox.Submit(new PlaceStockpileCommand([cell]));
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied);
            return new StockpileId(outcome.ResultValue);
        }

        private SegmentId Order(
            SegmentTask task, SegmentState state, Elevation target, CellIndex[] cells, CellIndex cut)
        {
            var targets = cells.Select(cell => new TargetCell(
                cell, cell == cut ? target : _terrain.Surface(cell))).ToArray();
            var order = Orders.Create(
                [new SegmentDefinition(task, new Duration(1), [.. targets])], [.. cells]);
            var segment = Orders.Segments.Of(order)[0];
            if (state != SegmentState.Pending)
            {
                Assert.True(Orders.TryMove(segment, state));
            }

            return segment;
        }

        private static TerrainGrid Flat()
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
                BottomTop = surface.Select(level => level - (2 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
