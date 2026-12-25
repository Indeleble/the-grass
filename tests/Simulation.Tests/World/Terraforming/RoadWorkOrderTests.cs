using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The orders a road asks for (terraforming, rules 3, 4 and 11; roads, rules 6 and 12).
public class RoadWorkOrderTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const long CubicMetre = 1_000_000;

    // Five cells of 2 x 2 m sunk or raised 2 m: 40 cubic metres.
    private const int Depth = 2 * Metre;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly RoadGroupId Road = new(1);
    private static readonly RoadGroupId OtherRoad = new(2);

    [Fact]
    public void Port_IsGivenOnlyToCommandHandlers()
    {
        Assert.True(typeof(IOwnerWriteAccess).IsAssignableFrom(typeof(IRoadWorkOrders)));
    }

    // The request is validated and the order created in the same command.
    [Fact]
    public void Create_ABuildableRequest_ConfirmsAnOrderOfTheGroupWithItsFootprint()
    {
        var game = new Game();

        var order = game.Roads.Create(Road, Strip(20, 20, -Depth));

        Assert.Equal(Road, game.Orders.RoadGroupOf(order));
        Assert.True(game.Orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.ConfirmedNotStarted, state);
        Assert.True(game.Orders.TryGetUnfinishedAt(Cell(20, 20), out var found));
        Assert.Equal(order, found);
    }

    [Fact]
    public void Create_ARequestThatCannotBeBuilt_ThrowsAndLeavesNothing()
    {
        var game = new Game();
        game.Order(Strip(20, 20, -Depth));

        var evaluation = game.Roads.Evaluate(Road, Strip(20, 20, -Depth).AsSpan());

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, evaluation.Reason);
        Assert.Throws<InvalidOperationException>(() => game.Roads.Create(Road, Strip(20, 20, -Depth)));
        Assert.Equal(1, game.Orders.Count);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(1L << 62)]
    public void Create_AGroupThatCannotBeOne_Throws(long group)
    {
        var game = new Game();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => game.Roads.Create(new RoadGroupId(group), Strip(20, 20, -Depth)));
    }

    // CA-17e
    [Fact]
    public void Execute_TheOrderOfARoadOfFixedGrade_LeavesAllItsSegments()
    {
        var game = new Game();
        var road = new FakeRoad(
            Road, [Planned(1, Strip(20, 20, -Depth)), Planned(2, Strip(25, 20, -Depth))]);
        var orders = road.Segments
            .Select(segment => game.Roads.Create(segment.Group, segment.PlannedGrade))
            .ToArray();

        foreach (var order in orders)
        {
            game.Execute(order);
        }

        Assert.All(orders, order => Assert.Equal(WorkOrderState.Finished, game.StateOf(order)));
        Assert.All(
            road.Segments.SelectMany(segment => segment.PlannedGrade),
            cell => Assert.Equal(cell.Target, game.Terrain.Surface(cell.Cell)));
        Assert.Equal([1L, 2L], road.Segments.Select(segment => segment.SegmentId));
        Assert.Equal(2L, Assert.Single(road.At(Cell(26, 20))).SegmentId);
    }

    // CA-50a
    [Fact]
    public void Evaluate_NeighbouringSegmentsOfARoadSharingBatterCells_DoNotOverlap()
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(20, 20, -Depth));

        var sibling = game.Roads.Evaluate(Road, Strip(25, 20, -Depth).AsSpan());

        Assert.Equal(ReasonCode.None, sibling.Reason);
        Assert.Contains(Cell(24, 20), sibling.Footprint);
    }

    // CA-50a
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_AForeignOrderSharingThoseCells_Overlaps(bool isAnotherRoad)
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(20, 20, -Depth));
        var foreign = Strip(25, 20, -Depth);

        var evaluation = isAnotherRoad
            ? game.Roads.Evaluate(OtherRoad, foreign.AsSpan())
            : game.Validation.Evaluate(foreign.AsSpan());

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, evaluation.Reason);
    }

    // The overlap is checked against every unfinished order of the cell, not only the first.
    [Fact]
    public void Evaluate_ACellHeldByASiblingAndByAForeignOrder_Overlaps()
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(20, 20, -Depth));
        game.Orders.Create([Sample()], [Cell(24, 20)], group: OtherRoad);

        var evaluation = game.Roads.Evaluate(Road, Strip(25, 20, -Depth).AsSpan());

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, evaluation.Reason);
    }

    // Roads, rule 6: a shared cell is of the order with the lower id.
    [Fact]
    public void Create_BattersSharedWithAnEarlierSegment_AreLeftToTheEarlierOne()
    {
        var game = new Game();
        var first = game.Roads.Create(Road, Strip(20, 20, -Depth));

        var second = game.Roads.Create(Road, Strip(25, 20, -Depth));

        var drawn = Strip(25, 20, -Depth).Select(cell => cell.Cell).ToArray();
        Assert.Empty(game.CellsOf(second).Except(drawn).Intersect(game.CellsOf(first)));
        Assert.Contains(Cell(24, 20), game.CellsOf(first));
        Assert.DoesNotContain(Cell(24, 20), game.CellsOf(second));
    }

    [Fact]
    public void Create_ALevelAnEarlierSegmentAlreadyPlans_IsNotPlannedAgain()
    {
        var game = new Game();
        var first = game.Roads.Create(Road, Strip(20, 20, -Depth));

        var second = game.Roads.Create(Road, Strip(24, 20, -Depth));

        Assert.Contains(Cell(24, 20), game.CellsOf(first));
        Assert.DoesNotContain(Cell(24, 20), game.CellsOf(second));
        Assert.Contains(Cell(28, 20), game.CellsOf(second));
    }

    // CA-50b
    [Fact]
    public void Execute_TheCutOfOneSegment_GivesTheFillOfAnotherItsEarthWithoutEverBeingFree()
    {
        var game = new Game();
        var cut = game.Roads.Create(Road, Strip(10, 10, -Depth));
        var fill = game.Roads.Create(Road, Strip(40, 40, Depth));

        game.Execute(cut);

        Assert.Equal(game.LeftToFill(fill), game.Committed(fill));
        Assert.Equal(game.LeftToFill(fill), game.Committed(cut));

        game.Reserve(fill);

        Assert.All(game.FillsOf(fill), id => Assert.Equal(SegmentState.Pending, game.StateOfSegment(id)));
        Assert.All(
            game.FillsOf(fill).SelectMany(game.SourcesOf).Where(source => source.Cut != default),
            source => Assert.Contains(source.Cut, game.Orders.Segments.Of(cut).ToArray()));
        Assert.Equal(0, game.Committed(fill));
    }

    // CA-50b
    [Fact]
    public void Cancel_TheSegmentThatFills_DoesNotCancelTheOneThatCuts()
    {
        var game = new Game();
        var cut = game.Roads.Create(Road, Strip(10, 10, -Depth));
        var fill = game.Roads.Create(Road, Strip(40, 40, Depth));

        Assert.True(game.Orders.TryMove(fill, WorkOrderState.Cancelled));

        Assert.Equal(WorkOrderState.ConfirmedNotStarted, game.StateOf(cut));
    }

    // A fill of the group without its earth yet waits for it, it is not rejected (rule 4).
    [Fact]
    public void Reserve_AFillWhoseSiblingHasNotCutYet_WaitsForEarth()
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(10, 10, -Depth));
        var fill = game.Roads.Create(Road, Strip(40, 40, Depth));

        game.Reserve(fill);

        Assert.All(
            game.FillsOf(fill), id => Assert.Equal(SegmentState.WaitingForEarth, game.StateOfSegment(id)));
    }

    // Rule 4: what the whole group keeps is freed once its stopped fills are the only ones left.
    [Fact]
    public void Release_TheFillOfASiblingStalledTooLong_FreesWhatTheCutKept()
    {
        var game = new Game();
        var cut = game.Roads.Create(Road, Strip(10, 10, -Depth));
        var fill = game.Roads.Create(Road, Strip(40, 40, Depth));
        game.Execute(cut);

        game.ReleaseStalled(fill);

        Assert.Equal(0, game.Committed(cut));
    }

    [Fact]
    public void Execute_TheCutOfAnotherRoad_GivesTheFillNothingCommitted()
    {
        var game = new Game();
        var cut = game.Roads.Create(Road, Strip(10, 10, -Depth));
        var fill = game.Roads.Create(OtherRoad, Strip(40, 40, Depth));

        game.Execute(cut);

        Assert.Equal(0, game.Committed(fill));
    }

    [Fact]
    public void Hash_HoldsTheGroupOfTheOrder()
    {
        static ulong Play(RoadGroupId group)
        {
            var game = new Game();
            game.Roads.Create(group, Strip(20, 20, -Depth));
            var writer = new CanonicalWriter();
            game.Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        Assert.Equal(Play(Road), Play(Road));
        Assert.NotEqual(Play(Road), Play(OtherRoad));
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    // Five cells in a row, all at the same level: the grade of a segment of road.
    private static ImmutableArray<TargetCell> Strip(int x, int z, int rise) =>
        [.. Enumerable.Range(0, 5).Select(i => new TargetCell(Cell(x + i, z), new Elevation(Ground + rise)))];

    private static (long Id, ImmutableArray<TargetCell> Grade) Planned(long id, ImmutableArray<TargetCell> grade) =>
        (id, grade);

    private static SegmentDefinition Sample() => new(
        SegmentTask.Cut, new Duration(1), [new TargetCell(Cell(24, 20), new Elevation(Ground - Metre))]);

    // The double of the roads: what they will say of their segments.
    private sealed class FakeRoad : IRoadFootprintReader
    {
        public FakeRoad(RoadGroupId group, IEnumerable<(long Id, ImmutableArray<TargetCell> Grade)> segments) =>
            Segments =
            [
                .. segments.Select(segment => new RoadSegmentFootprint(
                    segment.Id,
                    group,
                    RoadSegmentStatus.NotStarted,
                    [.. segment.Grade.Select(cell => cell.Cell)],
                    [.. segment.Grade.Select(cell => cell.Cell)],
                    segment.Grade,
                    [])),
            ];

        public IReadOnlyList<RoadSegmentFootprint> Segments { get; }

        public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) =>
            [.. Segments.Where(segment => segment.Footprint.Contains(cell))];
    }

    private sealed class Game
    {
        private const string Works = "works";

        private static readonly IReadOnlyList<Substrate> Substrates = [Soil()];

        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly StorageSites _storage;
        private readonly Stockpiles _stockpiles;
        private readonly CommandQueue _queue;
        private long _applied;

        public Game()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            Terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat((byte)0, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat((byte)0, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - Metre).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            _storage = new StorageSites(_resources);
            _stockpiles = SurplusDoubles.Empty(_resources);
            var placement = new StockpilePlacement(Terrain, new NoObstacles(), Orders, _stockpiles);
            var materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, Substrates, ["silt"], new SurplusDoubles.FixedSoil());
            var surplus = SurplusDoubles.Surplus(Terrain, Orders, _stockpiles, ["silt"], Substrates, Side);
            Validation = new WorkOrderValidation(
                Terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus);
            Roads = new RoadWorkOrders(
                Validation, Orders, SurplusDoubles.CancelHandler(Terrain, Orders, ["silt"], Substrates));

            var types = new CommandTypeRegistry();
            ReserveEarth.Register(types);
            ReleaseStalledEarth.Register(types);
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([Works], []));
            _queue.RegisterHandler(new ReleaseStalledEarthHandler(
                Orders, _storage, materials, TerraformingSamples.Parameters));
            _queue.RegisterHandler(new ReserveEarthHandler(
                Terrain,
                Orders,
                new EarthReservations(_stockpiles, placement, materials, TerraformingSamples.Parameters),
                _storage));
            _queue.RegisterHandler(new ApplySegmentHandler(
                Terrain, new TerrainEditor(Terrain), Orders, surplus, _storage, TerraformingSamples.Parameters));
        }

        public TerrainGrid Terrain { get; }

        public WorkOrders Orders { get; } = new();

        public WorkOrderValidation Validation { get; }

        public RoadWorkOrders Roads { get; }

        // An order that is not of any road.
        public WorkOrderId Order(ImmutableArray<TargetCell> area)
        {
            var evaluation = Validation.Evaluate(area.AsSpan());
            return Orders.Create([.. evaluation.Segments], [.. evaluation.Footprint]);
        }

        // The works, in the order of the segments: each fill reserves before it is applied.
        public void Execute(WorkOrderId order)
        {
            foreach (var id in Orders.Segments.Of(order).ToArray())
            {
                Assert.True(Orders.Segments.TryGet(id, out var segment));
                if (segment.Task == SegmentTask.Fill)
                {
                    _queue.SinkForSystem(Works).Emit(new ReserveEarthCommand([id]));
                    _queue.ApplyPending(++_applied);
                }

                var ticket = _queue.SinkForSystem(Works).Emit(new ApplySegmentCommand(id, 0, HasSoil: false));
                _queue.ApplyPending(++_applied);
                Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome) && outcome.Applied);
            }
        }

        public void Reserve(WorkOrderId order)
        {
            _queue.SinkForSystem(Works).Emit(new ReserveEarthCommand([.. FillsOf(order)]));
            _queue.ApplyPending(++_applied);
        }

        public void ReleaseStalled(WorkOrderId order)
        {
            const int stallDays = 1;
            var stalled = new Duration(2 * 86_400_000L);
            _queue.SinkForSystem(Works).Emit(new ReleaseStalledEarthCommand(
                [.. FillsOf(order).Select(id => new StalledSegment(id, stalled))], stallDays));
            _queue.ApplyPending(++_applied);
        }

        public SegmentId[] FillsOf(WorkOrderId order) =>
            [.. Orders.Segments.Of(order).ToArray().Where(id =>
                Orders.Segments.TryGet(id, out var segment) && segment.Task == SegmentTask.Fill)];

        public CellIndex[] CellsOf(WorkOrderId order) =>
            [.. Orders.Segments.Of(order).ToArray()
                .SelectMany(id => Orders.Segments.CellsOf(id).ToArray())
                .Select(cell => cell.Cell)];

        // In cubic centimetres: a cell of 2 x 2 m raised one unit.
        public long LeftToFill(WorkOrderId order) => FillsOf(order)
            .SelectMany(id => Orders.Segments.CellsOf(id).ToArray())
            .Sum(cell => (long)(cell.Target.Units - Terrain.Surface(cell.Cell).Units))
            * (4 * CubicMetre / Metre);

        // What the group of the order keeps.
        public long Committed(WorkOrderId order) =>
            CommittedEarth.Of(Orders, order).Sum(source => source.Quantity);

        public IEnumerable<EarthSource> SourcesOf(SegmentId id) => Orders.Segments.ReservationOf(id)!.Value.Sources;

        public WorkOrderState StateOf(WorkOrderId id)
        {
            Assert.True(Orders.TryGetState(id, out var state));
            return state;
        }

        public SegmentState StateOfSegment(SegmentId id)
        {
            Assert.True(Orders.Segments.TryGet(id, out var segment));
            return segment.State;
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
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }
}
