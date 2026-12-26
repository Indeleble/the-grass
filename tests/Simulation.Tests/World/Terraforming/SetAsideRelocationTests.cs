using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// What the segments have set aside in a stockpile follows it when it is emptied (terraforming, rule 5; story 016c-3).
public class SetAsideRelocationTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const long Held = 10_000_000;
    private const long Kept = 4_000_000;
    private const int DeepWaterMm = 500;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    [Fact]
    public void Apply_TheEmptying_TheReservationOfAFillNamesTheReceiver()
    {
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        var near = game.Stockpile(0, Cell(30, 20));
        var fill = game.FillWithFreeEarth(trodden, Kept);

        game.Empty(trodden);

        Assert.Equal([new EarthSource(game.SiteOf(near), game.Earth, Kept)], game.SourcesOf(fill));
        Assert.Equal(Kept, game.ReservedAt(near));
    }

    [Fact]
    public void Cancel_AfterTheEmptying_GivesTheReservationBackFreeAtTheReceiver()
    {
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        var near = game.Stockpile(0, Cell(30, 20));
        var fill = game.FillWithFreeEarth(trodden, Kept);
        game.Empty(trodden);

        game.Cancel(fill);

        Assert.Equal(0, game.ReservedAt(near));
        Assert.Equal(Held, game.Storage.FreeAt(game.SiteOf(near), game.Earth));
    }

    [Fact]
    public void Apply_TheEmptying_TheCommittedEarthOfACutNamesTheReceiver()
    {
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        var near = game.Stockpile(0, Cell(30, 20));
        var (cut, _) = game.FinishedCutKeeping(trodden, Kept);

        game.Empty(trodden);

        Assert.Equal([new EarthSource(game.SiteOf(near), game.Earth, Kept, cut)], game.CommittedOf(cut));
        Assert.Equal(Kept, game.CommittedAt(near, cut));
    }

    [Fact]
    public void Cancel_AfterTheEmptying_GivesTheEarthOfACutBackToItsGroupAtTheReceiver()
    {
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        var near = game.Stockpile(0, Cell(30, 20));
        var (cut, fill) = game.FinishedCutKeeping(trodden, Kept);
        game.ReserveFromCut(cut, fill);

        game.Empty(trodden);

        var moved = new EarthSource(game.SiteOf(near), game.Earth, Kept, cut);
        Assert.Equal([moved], game.SourcesOf(fill));
        game.Return(fill);
        Assert.Equal([moved], game.CommittedOf(cut));
        Assert.Equal(Kept, game.CommittedAt(near, cut));
        Assert.Equal(0, game.ReservedAt(near));
    }

    [Fact]
    public void Apply_TheEmptying_SplitsAReservationThatDoesNotFitInTheFirstReceiver()
    {
        const long RoomInNear = 1_000_000;
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        var near = game.Stockpile(game.Stockpiles.Capacity.CubicCentimetres - RoomInNear, Cell(30, 20));
        var far = game.Stockpile(0, Cell(50, 20));
        var fill = game.FillWithFreeEarth(trodden, Kept);

        game.Empty(trodden);

        Assert.Equal(
            [
                new EarthSource(game.SiteOf(near), game.Earth, RoomInNear),
                new EarthSource(game.SiteOf(far), game.Earth, Kept - RoomInNear),
            ],
            game.SourcesOf(fill));
        Assert.Equal(RoomInNear, game.ReservedAt(near));
        Assert.Equal(Kept - RoomInNear, game.ReservedAt(far));
    }

    [Fact]
    public void Apply_TheEmptying_JoinsWhatTheCutAlreadyKeptAtTheReceiver()
    {
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        var near = game.Stockpile(Held, Cell(30, 20));
        var (cut, _) = game.FinishedCutKeeping(trodden, Kept);
        game.AlsoKeep(cut, near, Kept);

        game.Empty(trodden);

        Assert.Equal([new EarthSource(game.SiteOf(near), game.Earth, 2 * Kept, cut)], game.CommittedOf(cut));
        Assert.Equal(2 * Kept, game.CommittedAt(near, cut));
    }

    // A finished wall keeps its reservation, so its batch may not be forgotten: the group it was reserved for is the
    // batch's.
    [Fact]
    public void Apply_TheEmptying_MovesTheReservationOfAWallWhoseBatchIsForgotten()
    {
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        var near = game.Stockpile(0, Cell(30, 20));
        var (cut, wall) = game.FinishedWallOfAForgottenBatch(trodden, Kept);

        game.Empty(trodden);

        Assert.Equal([new EarthSource(game.SiteOf(near), game.Earth, Kept, cut)], game.SourcesOf(wall));
        Assert.Equal(Kept, game.ReservedAt(near));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Apply_TheEmptyingThatCannotBeDone_TouchesNothing(bool isWet)
    {
        var game = new Game();
        var trodden = game.Stockpile(Held, Cell(20, 20));
        if (isWet)
        {
            game.Stockpile(0, Cell(30, 20));
            game.Wet(Cell(20, 20));
        }

        var fill = game.FillWithFreeEarth(trodden, Kept);
        var (cut, _) = game.FinishedCutKeeping(trodden, Kept);

        game.Empty(trodden);

        Assert.Equal([new EarthSource(game.SiteOf(trodden), game.Earth, Kept)], game.SourcesOf(fill));
        Assert.Equal([new EarthSource(game.SiteOf(trodden), game.Earth, Kept, cut)], game.CommittedOf(cut));
        Assert.Equal(Kept, game.ReservedAt(trodden));
        Assert.Equal(Kept, game.CommittedAt(trodden, cut));
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private sealed class Game
    {
        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly WorkOrders _orders = new();
        private readonly TerrainGrid _terrain = Flat();
        private readonly ApplySegmentHandler _handler;

        public Game()
        {
            Stockpiles = SurplusDoubles.Empty(_resources);
            Storage = new StorageSites(_resources);
            Earth = Lot.Create(SurplusDoubles.Catalogue, "earth", Held, [("substrate", "silt"), ("soil", "without")])
                .Variant;
            var surplus = SurplusDoubles.Surplus(_terrain, _orders, Stockpiles, ["silt"], [Soil()], Side);
            var placement = new StockpilePlacement(_terrain, new NoObstacles(), _orders, Stockpiles);
            var clearing = new ClearingOfStores(Stockpiles, placement, new Carrier(Storage), new NoStorages());
            _handler = new ApplySegmentHandler(
                _terrain, new TerrainEditor(_terrain), _orders, surplus, Storage, TerraformingSamples.Parameters,
                clearing);
        }

        public Stockpiles Stockpiles { get; }

        public StorageSites Storage { get; }

        public LotVariant Earth { get; }

        public StockpileId Stockpile(long held, params CellIndex[] cells)
        {
            var site = Storage.Create();
            var id = Stockpiles.Add([.. cells], site);
            Stockpiles.MarkPrepared(id);
            if (held > 0)
            {
                Storage.Enter(
                    site,
                    Lot.Create(SurplusDoubles.Catalogue, "earth", held, [("substrate", "silt"), ("soil", "without")]));
            }

            return id;
        }

        public SiteId SiteOf(StockpileId id)
        {
            Assert.True(Stockpiles.TryGet(id, out var stockpile));
            return stockpile.Site;
        }

        public void Wet(CellIndex cell) => Stockpiles.EvaluateWater(new WaterAt(cell));

        public SegmentId FillWithFreeEarth(StockpileId from, long quantity)
        {
            var fill = SegmentOf(_orders.Create([Definition(SegmentTask.Fill, Cell(5, 5))]), 0);
            Storage.Reserve(SiteOf(from), Earth, quantity);
            _orders.Segments.Reserve(fill, new EarthReservation([], [new EarthSource(SiteOf(from), Earth, quantity)]));
            return fill;
        }

        public (SegmentId Cut, SegmentId Fill) FinishedCutKeeping(StockpileId at, long quantity)
        {
            var order = _orders.Create([Definition(SegmentTask.Cut, Cell(8, 8)), Definition(SegmentTask.Fill, Cell(9, 9))]);
            var cut = SegmentOf(order, 0);
            Assert.True(_orders.TryMove(cut, SegmentState.InProgress));
            Assert.True(_orders.TryMove(cut, SegmentState.Finished));
            Storage.Commit(SiteOf(at), Earth, GroupOf(cut), quantity);
            _orders.Segments.Keep(cut, [new EarthSource(SiteOf(at), Earth, quantity, cut)]);
            return (cut, SegmentOf(order, 1));
        }

        public void AlsoKeep(SegmentId cut, StockpileId at, long quantity)
        {
            Storage.Commit(SiteOf(at), Earth, GroupOf(cut), quantity);
            _orders.Segments.Keep(
                cut, _orders.Segments.CommittedOf(cut).Add(new EarthSource(SiteOf(at), Earth, quantity, cut)));
        }

        public void ReserveFromCut(SegmentId cut, SegmentId fill)
        {
            var sources = _orders.Segments.CommittedOf(cut);
            foreach (var source in sources)
            {
                Storage.Reserve(source.Site, source.Variant, source.Quantity, GroupOf(cut));
            }

            var reservation = new EarthReservation([], sources);
            _orders.Segments.Reserve(fill, reservation);
            CommittedEarth.Take(_orders.Segments, reservation);
        }

        public (SegmentId Cut, SegmentId Wall) FinishedWallOfAForgottenBatch(StockpileId at, long quantity)
        {
            // Not the first of the batch nor alone in it, so that the group of the batch is not its own.
            var first = _orders.Create([Definition(SegmentTask.Cut, Cell(7, 7))]);
            var order = _orders.Create([Definition(SegmentTask.Cut, Cell(8, 8)), Definition(SegmentTask.Wall, Cell(9, 9))]);
            _orders.JoinBatch([first, order]);
            var cut = SegmentOf(order, 0);
            var wall = SegmentOf(order, 1);
            var batchGroup = GroupOf(cut);
            Storage.Commit(SiteOf(at), Earth, batchGroup, quantity);
            _orders.Segments.Keep(cut, [new EarthSource(SiteOf(at), Earth, quantity, cut)]);
            ReserveFromCut(cut, wall);
            Assert.True(_orders.TryMove(cut, SegmentState.InProgress));
            Assert.True(_orders.TryMove(cut, SegmentState.Finished));
            Assert.True(_orders.TryMove(wall, SegmentState.InProgress));
            Assert.True(_orders.TryMove(wall, SegmentState.Finished));
            Assert.True(_orders.TryMove(order, WorkOrderState.Started));
            Assert.True(_orders.TryMove(order, WorkOrderState.Finished));
            Assert.True(_orders.TryMove(first, WorkOrderState.Cancelled));
            return (cut, wall);
        }

        public void Return(SegmentId fill) => CommittedEarth.Return(
            _orders.Segments, _orders.Segments.ReservationOf(fill)!.Value, Storage, GroupOf(fill));

        public void Cancel(SegmentId segment)
        {
            _orders.Segments.TryGet(segment, out var found);
            new CancelWorkOrderHandler(_orders, Storage, SurplusMaterials(), TerraformingSamples.Parameters)
                .Cancel(found.Order);
        }

        public void Empty(StockpileId stockpile)
        {
            Assert.True(Stockpiles.TryGet(stockpile, out var store));
            var order = _orders.Create(
            [
                new SegmentDefinition(
                    SegmentTask.Emptying,
                    default,
                    [.. store.Cells.Select(at => new TargetCell(at, _terrain.Surface(at)))]),
            ]);
            _handler.Apply(new ApplySegmentCommand(SegmentOf(order, 0), 0, HasSoil: false), default);
        }

        public ImmutableArray<EarthSource> SourcesOf(SegmentId id) => _orders.Segments.ReservationOf(id)!.Value.Sources;

        public ImmutableArray<EarthSource> CommittedOf(SegmentId id) => _orders.Segments.CommittedOf(id);

        public long ReservedAt(StockpileId id) => _resources.Sites.ReservedAt(SiteOf(id), Earth);

        public long CommittedAt(StockpileId id, SegmentId cut) =>
            _resources.Sites.CommittedAt(SiteOf(id), Earth, GroupOf(cut));

        private ExcavatedMaterials SurplusMaterials() =>
            SurplusDoubles.Surplus(_terrain, _orders, Stockpiles, ["silt"], [Soil()], Side).Materials;

        private CommitGroupId GroupOf(SegmentId id)
        {
            _orders.Segments.TryGet(id, out var segment);
            return CommittedEarth.GroupOf(_orders, segment.Order);
        }

        private SegmentId SegmentOf(WorkOrderId order, int at) => _orders.Segments.Of(order)[at];

        private static SegmentDefinition Definition(SegmentTask task, CellIndex cell) =>
            new(task, new Duration(1), [new TargetCell(cell, new Elevation(Ground))]);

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
                BottomTop = surface.Select(level => level - Elevation.UnitsPerMetre).ToArray(),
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
    }

    private sealed class Carrier(StorageSites storage) : IReservationCarrier
    {
        public void Follow(SiteId source, SiteId destination, LotVariant variant, long quantity)
        {
            storage.Unreserve(source, variant, quantity);
            storage.Move(source, destination, variant, quantity);
            storage.Reserve(destination, variant, quantity);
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

    private sealed class WaterAt(CellIndex wet) : IStockpileWater
    {
        public int DepthMm(CellIndex cell) => cell == wet ? DeepWaterMm : 0;
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }
}
