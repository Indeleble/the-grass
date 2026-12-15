using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>Cancelling a started order closes the borders it leaves (terraforming, rule 12; story 016b-2).
/// The order digs a row of cells one metre down and leaves the next row as it was.</summary>
public sealed class CancelClosingTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const int RowLength = 6;

    private static readonly string[] SubstrateIds = ["silt"];

    // CA-21c, CA-93e: it goes through closing and ends in the step in which its last closing batter ends.
    [Fact]
    public void Cancel_AStartedOrderWithABorder_ClosesItBeforeBeingCancelled()
    {
        var game = new ClosingGame();
        var (order, done, _) = game.StartedOrder();

        game.Cancel(order);

        Assert.Equal(WorkOrderState.Closing, game.StateOf(order));
        var closing = game.ClosingSegments(order);
        Assert.NotEmpty(closing);
        Assert.Equal(WorkOrderState.Closing, game.StateOf(order));
        Assert.Empty(game.Orders.OpenStepsOf(order));
        Assert.Equal(SegmentState.Finished, game.StateOf(done));
        foreach (var id in closing.SkipLast(1))
        {
            game.Apply(id);
            Assert.Equal(WorkOrderState.Closing, game.StateOf(order));
        }

        game.Apply(closing[^1]);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.All(closing, id => Assert.Equal(SegmentState.Finished, game.StateOf(id)));
    }

    // CA-93e: the border ends with a batter whose slope the earth holds.
    [Fact]
    public void Cancel_AStartedOrder_LeavesNoVerticalDropAfterClosing()
    {
        var game = new ClosingGame();
        var (order, _, _) = game.StartedOrder();

        game.Cancel(order);
        foreach (var id in game.ClosingSegments(order))
        {
            game.Apply(id);
        }

        var next = ClosingGame.Cell(2, 1);
        Assert.True(game.Terrain.Surface(next).Units < Ground);
        Assert.Equal(Ground - Metre, game.Terrain.Surface(ClosingGame.Cell(2, 0)).Units);
    }

    // CA-52: while it closes, the footprint is what is done and the batters, not what was given up.
    [Fact]
    public void Cancel_WhileClosing_TheFootprintIsTheDoneCellsAndTheClosingOnes()
    {
        var game = new ClosingGame();
        var (order, _, undone) = game.StartedOrder();

        game.Cancel(order);

        var closingCells = game.ClosingSegments(order)
            .SelectMany(id => game.Orders.Segments.CellsOf(id).ToArray().Select(cell => cell.Cell))
            .ToHashSet();
        Assert.NotEmpty(closingCells);
        Assert.All(closingCells, cell => Assert.True(game.Orders.TryGetUnfinishedAt(cell, out _)));
        Assert.All(ClosingGame.Row(0), cell => Assert.True(game.Orders.TryGetUnfinishedAt(cell, out _)));
        Assert.All(
            undone.Where(cell => !closingCells.Contains(cell)),
            cell => Assert.False(game.Orders.TryGetUnfinishedAt(cell, out _)));
    }

    // CA-93i: with 69 mm of water the closing is ordered; with 70 mm the border stays open because of the water
    // and the order is never blocked.
    [Fact]
    public void Cancel_WithWaterBelowTheThreshold_OrdersTheClosing()
    {
        var game = new ClosingGame();
        var (order, _, undone) = game.StartedOrder();
        game.Water.Set(undone, 69);

        game.Cancel(order);

        Assert.Equal(WorkOrderState.Closing, game.StateOf(order));
        Assert.Empty(game.Orders.OpenStepsOf(order));
    }

    [Fact]
    public void Cancel_WithWaterAtTheThreshold_LeavesAnOpenStepAndEndsAtOnce()
    {
        var game = new ClosingGame();
        var (order, _, undone) = game.StartedOrder();
        game.Water.Set(undone, 70);

        game.Cancel(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.All(game.Orders.OpenStepsOf(order), step => Assert.Equal(OpenStepCause.UnderWater, step.Cause));
        Assert.NotEmpty(game.Orders.OpenStepsOf(order));
        Assert.Empty(game.ClosingSegments(order));
    }

    // An order not started has nothing to close.
    [Fact]
    public void Cancel_AnOrderNotStarted_EndsAtOnceWithNoClosing()
    {
        var game = new ClosingGame();
        var order = game.Orders.Create([ClosingGame.Dig(ClosingGame.Row(0))]);

        game.Cancel(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.Empty(game.ClosingSegments(order));
    }

    // CA-74 (wiring), CA-41b: the fill of a closing is served with the earth of the cut of the same closing, once the
    // cut is done, and never goes through waiting for earth.
    [Fact]
    public void Reserve_AClosingFillWhoseEarthComesFromAClosingCut_IsServedWhenTheCutIsDone()
    {
        var game = new ClosingGame();
        var (order, _) = game.StartedOrderWithACutAndAFill();
        game.Cancel(order);
        var closing = game.ClosingSegments(order);
        var fill = closing.First(id => game.TaskOf(id) == SegmentTask.Fill);
        var cuts = closing.Where(id => game.TaskOf(id) == SegmentTask.Cut).ToArray();
        Assert.NotEmpty(cuts);
        Assert.Null(game.Orders.Segments.ReservationOf(fill));

        Assert.Equal(0, game.Reserve(fill));
        Assert.Equal(SegmentState.Pending, game.StateOf(fill));
        foreach (var cut in cuts)
        {
            game.Apply(cut);
        }

        Assert.Equal(1, game.Reserve(fill));
        Assert.NotNull(game.Orders.Segments.ReservationOf(fill));
        Assert.Equal(SegmentState.Pending, game.StateOf(fill));
    }

    // CA-41b: the fill of a closing that finds its earth in a stockpile reserves all of it when the order is
    // cancelled and never waits.
    [Fact]
    public void Cancel_AClosingFillWithEarthInAStockpile_ReservesItAtOnce()
    {
        var game = new ClosingGame();
        var (order, _) = game.StartedOrderWithACutAndAFill(rise: 1);

        game.Cancel(order);

        var fills = game.ClosingSegments(order).Where(id => game.TaskOf(id) == SegmentTask.Fill).ToArray();
        Assert.NotEmpty(fills);
        Assert.Contains(fills, id => game.Orders.Segments.ReservationOf(id) is not null);
        Assert.All(fills, id => Assert.Equal(SegmentState.Pending, game.StateOf(id)));
    }

    // CA-75: what the order had reserved in a stockpile that would be empty without it goes back first, so the
    // closing reserves it.
    [Fact]
    public void Cancel_WhenTheOrderHeldTheOnlyEarth_TheClosingFillReservesIt()
    {
        var game = new ClosingGame();
        var order = game.Orders.Create(
            [ClosingGame.Dig(ClosingGame.Row(0)), ClosingGame.Raise(ClosingGame.Row(3), 1), ClosingGame.Raise(ClosingGame.Row(4).Take(3).ToArray(), 1)],
            [.. ClosingGame.Row(0), .. ClosingGame.Row(3), .. ClosingGame.Row(4)]);
        var segments = game.Orders.Segments.Of(order).ToArray();
        game.Apply(segments[0]);
        game.Apply(segments[1]);
        Assert.Equal(1, game.Reserve(segments[2]));

        game.Cancel(order);

        var fills = game.ClosingSegments(order).Where(id => game.TaskOf(id) == SegmentTask.Fill).ToArray();
        Assert.NotEmpty(fills);
        Assert.Empty(game.Orders.OpenStepsOf(order));
        Assert.All(fills, id => Assert.NotNull(game.Orders.Segments.ReservationOf(id)));
    }

    private sealed class Water : IStockpileWater
    {
        private readonly Dictionary<CellIndex, int> _depths = [];

        public int DepthMm(CellIndex cell) => _depths.GetValueOrDefault(cell);

        public void Set(IEnumerable<CellIndex> cells, int depthMm)
        {
            foreach (var cell in cells)
            {
                _depths[cell] = depthMm;
            }
        }
    }

    private sealed class NoRoads : IRoadFootprintReader
    {
        public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => [];
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class ClosingGame
    {
        private static readonly IReadOnlyList<Substrate> Substrates =
        [
            new Substrate
            {
                Type = SubstrateType.Soil,
                InfiltrationMmPerDay = new Ratio(1, 1),
                RetentionMmPerM = new Ratio(1, 1),
                PercolationMmPerDay = new Ratio(1, 1),
                LateralMmPerDay = new Ratio(1, 1),
                FieldCapacityPct = new Ratio(1, 1),
                MaxBatterAngleDeg = 25,
            },
        ];

        private readonly CommandQueue _queue;
        private long _applied;

        public ClosingGame()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            Terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = new GridShape(Side, Side, chunkSideCells: 16),
                SubstrateIds = SubstrateIds,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(level => level - (5 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var storage = new StorageSites(resources);
            var stockpiles = SurplusDoubles.Empty(resources);
            var placement = new StockpilePlacement(Terrain, new NoObstacles(), Orders, stockpiles);
            var materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, Substrates, SubstrateIds, new SurplusDoubles.FixedSoil());
            var surplus = SurplusDoubles.Surplus(Terrain, Orders, stockpiles, SubstrateIds, Substrates, Side);
            var around = new ClosingSurroundings(
                new NoRoads(), new NoObstacles(), Orders, stockpiles, Water, TerraformingSamples.Parameters);
            var closing = new ClosingBatters(Terrain, Substrates, TerraformingSamples.Parameters, around);
            var types = new CommandTypeRegistry();
            ApplySegment.Register(types);
            CancelWorkOrder.Register(types);
            ReserveEarth.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["works"], []));
            _queue.RegisterHandler(new ApplySegmentHandler(
                Terrain, new TerrainEditor(Terrain), Orders, surplus, storage, TerraformingSamples.Parameters));
            var reservations = new EarthReservations(stockpiles, placement, materials, TerraformingSamples.Parameters);
            _queue.RegisterHandler(new CancelWorkOrderHandler(Orders, storage, reservations, closing));
            _queue.RegisterHandler(new ReserveEarthHandler(Terrain, Orders, reservations, storage));
        }

        public TerrainGrid Terrain { get; }

        public WorkOrders Orders { get; } = new();

        public Water Water { get; } = new();

        public static CellIndex Cell(int x, int z) => new((z * Side) + x);

        public static CellIndex[] Row(int z) => [.. Enumerable.Range(0, RowLength).Select(x => Cell(x, z))];

        public static SegmentDefinition Dig(CellIndex[] cells) => new(
            SegmentTask.Cut,
            new Duration(1),
            [.. cells.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre)))]);

        // Row 0 is dug and finished; row 1 was to be dug and is not.
        public (WorkOrderId Order, SegmentId Done, CellIndex[] Undone) StartedOrder()
        {
            var order = Orders.Create([Dig(Row(0)), Dig(Row(1))], [.. Row(0), .. Row(1)]);
            var done = Orders.Segments.Of(order).ToArray().First();
            Apply(done);
            Assert.Equal(WorkOrderState.Started, StateOf(order));
            return (order, done, Row(1));
        }

        // Row 0 is dug and row 3 is raised, both finished; rows 1 and 4 were to follow and are not.
        public (WorkOrderId Order, SegmentId[] Done) StartedOrderWithACutAndAFill(int rise = 3)
        {
            var order = Orders.Create(
                [Dig(Row(0)), Dig(Row(1)), Raise(Row(3), rise), Dig(Row(4))], [.. Row(0), .. Row(1), .. Row(3), .. Row(4)]);
            var all = Orders.Segments.Of(order).ToArray();
            Apply(all[0]);
            Apply(all[2]);
            return (order, all);
        }

        public static SegmentDefinition Raise(CellIndex[] cells, int metres) => new(
            SegmentTask.Fill,
            new Duration(1),
            [.. cells.Select(cell => new TargetCell(cell, new Elevation(Ground + (metres * Metre))))]);

        public SegmentTask TaskOf(SegmentId id)
        {
            Orders.Segments.TryGet(id, out var segment);
            return segment.Task;
        }

        public long Reserve(SegmentId segment) => SendCount(_queue.SinkForSystem("works")
            .Emit(new ReserveEarthCommand([segment])));

        public SegmentId[] ClosingSegments(WorkOrderId order) => [.. Orders.Segments.Of(order).ToArray().Where(id =>
            Orders.Segments.TryGet(id, out var segment) && segment.IsClosing)];

        public void Apply(SegmentId segment) => Assert.True(Send(
            _queue.SinkForSystem("works").Emit(new ApplySegmentCommand(segment, 0, HasSoil: false))).Applied);

        public void Cancel(WorkOrderId order) => Assert.True(Send(
            _queue.PlayerInbox.Submit(new CancelWorkOrderCommand(order))).Applied);

        public WorkOrderState StateOf(WorkOrderId id)
        {
            Assert.True(Orders.TryGetState(id, out var state));
            return state;
        }

        public SegmentState StateOf(SegmentId id)
        {
            Assert.True(Orders.Segments.TryGet(id, out var segment));
            return segment.State;
        }

        private long SendCount(CommandTicket ticket) => Send(ticket).ResultValue;

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_applied);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }
    }
}
