using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Giving up a work order (terraforming, rule 12).
public class CancelWorkOrderTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const long CubicMetre = 1_000_000;
    private const byte Wood = 1;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly RoadGroupId Road = new(1);

    [Fact]
    public void Register_DeclaresTerraformingCancel()
    {
        var types = new CommandTypeRegistry();

        CancelWorkOrder.Register(types);

        var declaration = types.Get("terraforming.cancel").Declaration;
        Assert.Equal(1, declaration.Version);
        Assert.Equal(ApplyStage.General, declaration.Stage);
        Assert.Equal([CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod], declaration.Origins);
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheOrder()
    {
        var types = new CommandTypeRegistry();
        CancelWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        CancelWorkOrderCodec.AddTo(codecs);
        var command = new CancelWorkOrderCommand(new WorkOrderId(7));
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (CancelWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command, read);
    }

    // CA-23
    [Fact]
    public void Cancel_AnOrderNotStarted_LeavesTheGroundAsItWas()
    {
        var game = new Game();
        var order = game.Order(Level(Cells(10, 10, 5), Ground - (2 * Metre)));

        game.Cancel(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.All(game.Segments(order), id => Assert.Equal(SegmentState.Cancelled, game.StateOf(id)));
        Assert.All(Cells(10, 10, 5), cell => Assert.Equal(Ground, game.Terrain.Surface(cell).Units));
    }

    // CA-23 and CA-63: what was reserved stays in its stockpile, free again.
    [Fact]
    public void Cancel_AnOrderWithEarthReserved_ReturnsItToItsStockpile()
    {
        var game = new Game();
        var dug = game.Order(Level(Cells(10, 10, 5), Ground - (2 * Metre)));
        game.Execute(dug);
        var fill = game.Order(Level(Cells(40, 40, 2), Ground + Metre));
        var before = game.Stock();
        game.Reserve(fill);
        Assert.NotEqual(before, game.Stock());

        game.Cancel(fill);

        Assert.Equal(before, game.Stock());
        Assert.All(game.Segments(fill), id => Assert.Null(game.Orders.Segments.ReservationOf(id)));
    }

    // CA-21a: the finished segment stays, the one in progress loses its work and keeps its height.
    [Fact]
    public void Cancel_AStartedOrder_KeepsWhatIsFinishedAndGivesUpTheRest()
    {
        var game = new Game();
        var order = game.Orders.Create(
            [Dig(Cells(10, 10, 1)), Dig(Cells(20, 20, 1)), Dig(Cells(30, 30, 1))],
            [.. Cells(10, 10, 1), .. Cells(20, 20, 1), .. Cells(30, 30, 1)]);
        var segments = game.Segments(order);
        game.Apply(segments[0]);
        Assert.True(game.Orders.TryMove(segments[1], SegmentState.InProgress));

        game.Cancel(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.Equal(
            [SegmentState.Finished, SegmentState.Cancelled, SegmentState.Cancelled],
            segments.Select(game.StateOf));
        Assert.Equal(Ground - Metre, game.Terrain.Surface(Cell(10, 10)).Units);
        Assert.Equal(Ground, game.Terrain.Surface(Cell(20, 20)).Units);
    }

    // Rule 4: the earth its cuts kept for its fills has no use left.
    [Fact]
    public void Cancel_AnOrderWithEarthCommitted_FreesIt()
    {
        var game = new Game();
        var order = game.Order(
            [.. Level(Cells(10, 10, 5), Ground - (2 * Metre)), .. Level(Cells(40, 40, 2), Ground + Metre)]);
        game.ExecuteCuts(order);
        Assert.NotEqual(0, game.Committed(order));

        game.Cancel(order);

        Assert.Equal(0, game.Committed(order));
        Assert.Equal(0, game.Stock().Committed);
    }

    // Rule 4: a road keeps the earth for the segments still to fill, and only for them.
    [Fact]
    public void Cancel_AFillOfARoad_KeepsTheEarthAnotherFillStillAsksFor()
    {
        var game = new Game();
        var cut = game.RoadOrder(Level(Cells(10, 10, 5), Ground - (2 * Metre)));
        var first = game.RoadOrder(Level(Cells(30, 30, 2), Ground + Metre));
        var second = game.RoadOrder(Level(Cells(45, 45, 2), Ground + Metre));
        game.Execute(cut);
        var kept = game.Committed(cut);
        game.Reserve(first);

        game.Cancel(first);

        Assert.Equal(kept, game.Committed(cut));
        Assert.Equal((0L, kept), (game.Stock().Reserved, game.Stock().Committed));

        game.Cancel(second);

        Assert.Equal(0, game.Stock().Committed);
    }

    // CA-47
    [Fact]
    public void Cancel_AWallInProgress_FreesItsMaterial()
    {
        var game = new Game();
        var store = game.Storage("wood", 5 * CubicMetre);
        var order = game.Walled(StepDirection.East, Cell(10, 10));
        var wall = game.Segments(order)[0];
        game.Reserve(wall);
        Assert.True(game.Orders.TryMove(wall, SegmentState.InProgress));

        game.Cancel(order);

        Assert.Equal(SegmentState.Cancelled, game.StateOf(wall));
        Assert.Equal(5 * CubicMetre, game.FreeAt(store));
    }

    // CA-62: finished walls stay though nothing was cut or filled beside them (D92), and give nothing back.
    [Fact]
    public void Cancel_FinishedWallsWithNothingDoneAtTheirSides_KeepsThem()
    {
        var game = new Game();
        var store = game.Storage("wood", 5 * CubicMetre);
        var order = game.Walled(StepDirection.East, [Dig(Cells(50, 50, 1))], Cell(10, 10), Cell(10, 11));
        var walls = game.Segments(order).Take(2).ToArray();
        game.Reserve(walls);
        game.Apply(walls[0]);
        game.Apply(walls[1]);
        var left = game.FreeAt(store);

        game.Cancel(order);

        Assert.All(walls, id => Assert.Equal(SegmentState.Finished, game.StateOf(id)));
        Assert.Equal(Ground + Metre, game.Terrain.Effective(Cell(10, 10)).Units);
        Assert.Equal(Ground + Metre, game.Terrain.Effective(Cell(10, 11)).Units);
        Assert.Equal(left, game.FreeAt(store));
        Assert.True(left < 5 * CubicMetre);
    }

    // CA-73: finished sections stay with or without something beside them; the pending one is given up.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Cancel_AWallWithAPendingSection_KeepsTheFinishedOnesAndFreesTheRest(int side)
    {
        var game = new Game();
        var store = game.Storage("wood", 20 * CubicMetre);
        var order = game.Walled(
            StepDirection.East, [Dig([Cell(10 + side, 10)])], Cell(10, 10), Cell(10, 12), Cell(10, 14));
        var segments = game.Segments(order);
        game.Reserve(segments[0], segments[1]);
        game.Apply(segments[0]);
        game.Apply(segments[1]);
        game.Apply(segments[3]);
        var left = game.FreeAt(store);
        game.Reserve(segments[2]);
        Assert.True(game.FreeAt(store) < left);

        game.Cancel(order);

        Assert.Equal(
            [SegmentState.Finished, SegmentState.Finished, SegmentState.Cancelled, SegmentState.Finished],
            segments.Select(game.StateOf));
        Assert.Equal(Ground + Metre, game.Terrain.Effective(Cell(10, 10)).Units);
        Assert.Equal(Ground + Metre, game.Terrain.Effective(Cell(10, 12)).Units);
        Assert.Equal(left, game.FreeAt(store));
    }

    [Fact]
    public void Cancel_AnOrderThatCannotBeCancelled_IsRejected()
    {
        var game = new Game();
        var finished = game.Order(Level(Cells(10, 10, 1), Ground - Metre));
        game.Execute(finished);
        var cancelled = game.Order(Level(Cells(20, 20, 1), Ground - Metre));
        game.Cancel(cancelled);
        var blocked = game.Order(Level(Cells(30, 30, 1), Ground - Metre));
        Assert.True(game.Orders.TryMove(blocked, WorkOrderState.Blocked));

        foreach (var order in new[] { finished, cancelled, blocked, new WorkOrderId(99) })
        {
            var outcome = game.TryCancel(order);

            Assert.False(outcome.Applied);
            Assert.Equal(CancelWorkOrderRejections.NotCancellable, outcome.Reason);
        }

        Assert.Equal(WorkOrderState.Blocked, game.StateOf(blocked));
    }

    internal static CellIndex Cell(int x, int z) => new((z * Side) + x);

    internal static CellIndex[] Cells(int x, int z, int count) =>
        [.. Enumerable.Range(0, count).Select(i => Cell(x + i, z))];

    internal static ImmutableArray<TargetCell> Level(CellIndex[] cells, int units) =>
        [.. cells.Select(cell => new TargetCell(cell, new Elevation(units)))];

    internal static SegmentDefinition Dig(CellIndex[] cells) =>
        new(SegmentTask.Cut, new Duration(1), Level(cells, Ground - Metre));

    internal sealed class Game
    {
        private const string Works = "works";

        private static readonly string[] SubstrateIds = ["silt"];
        private static readonly IReadOnlyList<Substrate> Substrates = [Soil()];

        private static readonly TerraformingParameters Parameters = TerraformingSamples.Parameters with
        {
            WallMaterials =
            [
                new WallMaterialParameters("stone", new Ratio(4, 1), new Ratio(2, 1), 3, new Ratio(5, 1)),
                new WallMaterialParameters("wood", new Ratio(2, 1), new Ratio(1, 1), 1.5, new Ratio(1, 1)),
            ],
        };

        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly StorageSites _storage;
        private readonly WorkOrderValidation _validation;
        private readonly CommandQueue _queue;
        private long _applied;

        public Game()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            Terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = Game.SubstrateIds,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(level => level - (5 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            _storage = new StorageSites(_resources);
            var stockpiles = SurplusDoubles.Empty(_resources);
            var placement = new StockpilePlacement(Terrain, new NoObstacles(), Orders, stockpiles);
            var materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, Substrates, Game.SubstrateIds, new SurplusDoubles.FixedSoil());
            var surplus = SurplusDoubles.Surplus(
                Terrain, Orders, stockpiles, Game.SubstrateIds, Substrates, Side);
            _validation = new WorkOrderValidation(Terrain, Substrates, Parameters, Orders, surplus);

            var types = new CommandTypeRegistry();
            ReserveEarth.Register(types);
            ApplySegment.Register(types);
            CancelWorkOrder.Register(types);
            var editor = new TerrainEditor(Terrain);
            _queue = new CommandQueue(types, new EmitterTable([Works], []));
            _queue.RegisterHandler(new ReserveEarthHandler(
                Terrain,
                Orders,
                new EarthReservations(stockpiles, placement, materials, Parameters),
                _storage));
            _queue.RegisterHandler(
                new ApplySegmentHandler(Terrain, editor, Orders, surplus, _storage, Parameters));
            var cancellation = new CancelWorkOrderHandler(Orders, _storage, materials, Parameters);
            _queue.RegisterHandler(cancellation);
            Roads = new RoadWorkOrders(_validation, Orders, cancellation);
        }

        public TerrainGrid Terrain { get; }

        public RoadWorkOrders Roads { get; }

        public WorkOrders Orders { get; } = new();

        public WorkOrderId Order(ImmutableArray<TargetCell> area)
        {
            var evaluation = _validation.Evaluate(area.AsSpan());
            Assert.Equal(ReasonCode.None, evaluation.Reason);
            return Orders.Create([.. evaluation.Segments], [.. evaluation.Footprint]);
        }

        public WorkOrderId RoadOrder(ImmutableArray<TargetCell> area) => Roads.Create(Road, area);

        public WorkOrderId Walled(StepDirection highSide, params CellIndex[] cells) =>
            Walled(highSide, [], cells);

        // An order with a wooden wall of one metre, one section for each cell, and then its other segments.
        public WorkOrderId Walled(StepDirection highSide, SegmentDefinition[] others, params CellIndex[] cells)
        {
            var sections = cells.Select(
                cell => new PlannedSection(cell, new Elevation(Ground), new Elevation(Ground + Metre))
                {
                    LengthMm = StepGeometry.LengthMm(highSide),
                });
            var walls = cells.Select(cell => new SegmentDefinition(
                SegmentTask.Wall, new Duration(1), [new TargetCell(cell, new Elevation(Ground + Metre))]));
            return Orders.Create(
                [.. walls, .. others],
                walls: [new PlannedWall(highSide, Wood, [.. cells], [.. sections])]);
        }

        public SiteId Storage(string resource, long quantity)
        {
            var site = _storage.Create();
            _storage.Enter(site, Lot.Create(SurplusDoubles.Catalogue, resource, quantity));
            return site;
        }

        public SegmentId[] Segments(WorkOrderId order) => [.. Orders.Segments.Of(order)];

        public void Apply(SegmentId segment) => Assert.True(Send(
            _queue.SinkForSystem(Works).Emit(new ApplySegmentCommand(segment, 0, HasSoil: false))).Applied);

        public void Reserve(params SegmentId[] segments) => Assert.True(Send(
            _queue.SinkForSystem(Works).Emit(new ReserveEarthCommand([.. segments]))).Applied);

        public void Reserve(WorkOrderId order) => Reserve(Fills(order));

        // The works, in the order of the segments: each fill reserves before it is applied.
        public void Execute(WorkOrderId order)
        {
            foreach (var id in Segments(order))
            {
                if (Fills(order).Contains(id))
                {
                    Reserve(id);
                }

                Apply(id);
            }
        }

        public void ExecuteCuts(WorkOrderId order)
        {
            foreach (var id in Segments(order).Except(Fills(order)))
            {
                Apply(id);
            }
        }

        public CommandOutcome TryCancel(WorkOrderId order) =>
            Send(_queue.PlayerInbox.Submit(new CancelWorkOrderCommand(order)));

        public void Cancel(WorkOrderId order) => Assert.True(TryCancel(order).Applied);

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

        public long FreeAt(SiteId site) =>
            _resources.Sites.LotsOf(site).Sum(lot => _storage.FreeAt(site, lot.Variant));

        // All there is in storages, and how much of it is set aside.
        public (long Free, long Reserved, long Committed) Stock()
        {
            var lots = _resources.Sites.Ids
                .SelectMany(site => _resources.Sites.LotsOf(site).Select(lot => (Site: site, lot.Variant)))
                .ToArray();
            return (
                lots.Sum(one => _storage.FreeAt(one.Site, one.Variant)),
                lots.Sum(one => _resources.Sites.ReservedAt(one.Site, one.Variant)),
                lots.Sum(one => Enumerable.Range(1, 9)
                    .Select(order => new CommitGroupId(order))
                    .Append(new CommitGroupId(RoadWorkOrders.CommitGroupOf(Road)))
                    .Sum(group => _resources.Sites.CommittedAt(one.Site, one.Variant, group))));
        }

        // What the group of the order keeps.
        public long Committed(WorkOrderId order) =>
            CommittedEarth.Of(Orders, order).Sum(source => source.Quantity);

        private SegmentId[] Fills(WorkOrderId order) =>
            [.. Segments(order).Where(id =>
                Orders.Segments.TryGet(id, out var segment) && segment.Task == SegmentTask.Fill)];

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_applied);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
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
