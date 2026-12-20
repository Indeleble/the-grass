using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// What an order does with the stockpiles and storages its footprint treads on (terraforming, rule 5).
public class ClearingOfStoresTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const long FortyCubicMetres = 40_000_000;
    private const long TenCubicMetres = 10_000_000;
    private const int WaterMm = 70;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly ContentTable<ResourceDefinition> Catalogue = ResourceFixtures.Catalogue();

    // CA-94d
    [Fact]
    public void Clear_AStockpileWithReservations_CarriesAllToTheNearestOne_AndRetiresIt()
    {
        var game = new Game();
        var trodden = game.Stockpile(FortyCubicMetres, TenCubicMetres, Cell(20, 20), Cell(21, 20));
        var near = game.Stockpile(0, 0, Cell(30, 20));
        var far = game.Stockpile(0, 0, Cell(50, 20));
        var before = game.TotalEverywhere();

        var outcome = game.Clear(game.SiteOf(trodden), [Cell(20, 20)]);

        Assert.Equal(ClearingOutcome.Cleared, outcome);
        Assert.Equal(FortyCubicMetres, game.Stockpiles.ContentOf(near));
        Assert.Equal(0, game.Stockpiles.ContentOf(far));
        Assert.Equal(TenCubicMetres, game.ReservedAt(near));
        Assert.Equal(ImmutableArray.Create(near, far), game.Stockpiles.Ids.ToImmutableArray());
        Assert.Equal(before, game.TotalEverywhere());
        Assert.False(game.IsClosed(Cell(20, 20)));
        Assert.False(game.IsClosed(Cell(21, 20)));
        Assert.True(game.IsClosed(Cell(30, 20)));
    }

    [Fact]
    public void Clear_SkipsTheStockpilesInTheFootprintAndTheWetOnes()
    {
        var game = new Game();
        var trodden = game.Stockpile(FortyCubicMetres, 0, Cell(20, 20));
        var alsoTrodden = game.Stockpile(0, 0, Cell(22, 20));
        var wet = game.Stockpile(0, 0, Cell(23, 20));
        var free = game.Stockpile(0, 0, Cell(50, 20));
        game.Water[Cell(23, 20)] = WaterMm;
        game.EvaluateWater();

        var outcome = game.Clear(game.SiteOf(trodden), [Cell(20, 20), Cell(22, 20)]);

        Assert.Equal(ClearingOutcome.Cleared, outcome);
        Assert.Equal(FortyCubicMetres, game.Stockpiles.ContentOf(free));
        Assert.Equal(0, game.Stockpiles.ContentOf(alsoTrodden));
        Assert.Equal(0, game.Stockpiles.ContentOf(wet));
    }

    // CA-94e
    [Fact]
    public void Clear_AStockpileUnderWater_MovesNothingUntilTheWaterGoes()
    {
        var game = new Game();
        var trodden = game.Stockpile(FortyCubicMetres, TenCubicMetres, Cell(20, 20));
        var other = game.Stockpile(0, 0, Cell(30, 20));
        game.Water[Cell(20, 20)] = WaterMm;
        game.EvaluateWater();

        var waiting = game.Clear(game.SiteOf(trodden), [Cell(20, 20)]);

        Assert.Equal(ClearingOutcome.UnderWater, waiting);
        Assert.Equal(FortyCubicMetres, game.Stockpiles.ContentOf(trodden));
        Assert.Equal(0, game.Stockpiles.ContentOf(other));

        game.Water.Clear();
        game.EvaluateWater();

        Assert.Equal(ClearingOutcome.Cleared, game.Clear(game.SiteOf(trodden), [Cell(20, 20)]));
        Assert.Equal(FortyCubicMetres, game.Stockpiles.ContentOf(other));
    }

    // Nothing is ever lost.
    [Fact]
    public void Clear_WithNoRoomElsewhere_KeepsEverythingWhereItIs()
    {
        var game = new Game();
        var trodden = game.Stockpile(FortyCubicMetres, TenCubicMetres, Cell(20, 20));
        game.Stockpile(game.Stockpiles.Capacity.CubicCentimetres, 0, Cell(30, 20));

        var outcome = game.Clear(game.SiteOf(trodden), [Cell(20, 20)]);

        Assert.Equal(ClearingOutcome.NoRoom, outcome);
        Assert.Equal(FortyCubicMetres, game.Stockpiles.ContentOf(trodden));
        Assert.Equal(TenCubicMetres, game.ReservedAt(trodden));
        Assert.True(game.IsClosed(Cell(20, 20)));
    }

    [Fact]
    public void StoresOn_ListsTheStockpilesAndThenTheStoragesOfTheFootprint()
    {
        var game = new Game();
        var first = game.Stockpile(0, 0, Cell(20, 20), Cell(21, 20));
        game.Stockpile(0, 0, Cell(40, 40));
        var storage = new ClearingStore(new SiteId(900), [Cell(25, 20)]);
        game.Port.Stores.Add(storage);

        var stores = game.Clearing.StoresOn([Cell(21, 20), Cell(25, 20), Cell(1, 1)]);

        Assert.Equal([game.SiteOf(first), storage.Site], stores.Select(store => store.Site));
        Assert.Equal([Cell(20, 20), Cell(21, 20)], stores[0].Cells);
    }

    // CA-94i
    [Fact]
    public void Clear_AStorage_IsEmptiedByItsOwner()
    {
        var game = new Game();
        var storage = new ClearingStore(new SiteId(900), [Cell(25, 20)]);
        game.Port.Stores.Add(storage);

        var outcome = game.Clear(storage.Site, [Cell(25, 20)]);

        Assert.Equal(ClearingOutcome.Cleared, outcome);
        Assert.Equal([(storage.Site, 1)], game.Port.Emptied.Select(call => (call.Site, call.Cells)));
    }

    // CA-94j
    [Fact]
    public void Clear_AStorageUnderWater_WaitsAndTouchesNothing()
    {
        var game = new Game();
        var storage = new ClearingStore(new SiteId(900), [Cell(25, 20)]);
        game.Port.Stores.Add(storage);
        game.Port.Wet.Add(storage.Site);

        var outcome = game.Clear(storage.Site, [Cell(25, 20)]);

        Assert.Equal(ClearingOutcome.UnderWater, outcome);
        Assert.Empty(game.Port.Emptied);
    }

    // CA-94f: a stockpile over the cells of a road closes them while it holds something and opens them as it is
    // emptied, without waiting to be retired.
    [Fact]
    public void Stockpile_OverAnyCells_ClosesThemOnlyWhileItHoldsSomething()
    {
        var game = new Game();
        var onRoad = game.Stockpile(FortyCubicMetres, 0, Cell(20, 20), Cell(21, 20));
        var other = game.Stockpile(0, 0, Cell(30, 20));

        Assert.True(game.IsClosed(Cell(20, 20)) && game.IsClosed(Cell(21, 20)));

        game.Clear(game.SiteOf(onRoad), [Cell(20, 20)]);

        Assert.False(game.IsClosed(Cell(20, 20)));
        Assert.Equal(FortyCubicMetres, game.Stockpiles.ContentOf(other));
    }

    // Rule 3, point 1: the clearing goes before the segments that touch the store.
    [Fact]
    public void Plan_PutsAClearingBeforeTheSegments_AndSaysWhichOnesWaitForIt()
    {
        PlannedCell[] cells =
        [
            new(Cell(1, 1), new Elevation(Ground), new Elevation(Ground - 10)),
            new(Cell(40, 40), new Elevation(Ground), new Elevation(Ground - 10)),
        ];
        var store = new ClearingStore(new SiteId(7), [Cell(1, 1)]);

        var plan = SegmentPlan.Of(Shape, TerraformingSamples.Parameters, cells).WithClearings([store]);

        Assert.Equal([store.Site], plan.Clearings.Select(clearing => clearing.Site));
        Assert.Equal(2, plan.Segments.Count);
        var waiting = plan.SegmentsTouching(0);
        Assert.Equal([plan.Segments.Single(segment => segment.Cells.Any(cell => cell.Cell == Cell(1, 1))).Id], waiting);
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private sealed class Game
    {
        private readonly ResourceState _resources = new(Catalogue);
        private readonly WaterDouble _water = new();

        public Game()
        {
            Terrain = Flat();
            Stockpiles = new Stockpiles(_resources.Sites, new RecordedClosures(), TerraformingSamples.Parameters, visibleMinDepthM: 0.05);
            Storage = new StorageSites(_resources);
            Editor = new TerrainEditor(Terrain);
            var placement = new StockpilePlacement(Terrain, Obstacles, new WorkOrders(), Stockpiles);
            Clearing = new ClearingOfStores(Stockpiles, placement, new CarrierDouble(Storage), Port);
        }

        // What the handler of the clearing does: ask, and apply the edits it is given.
        public ClearingOutcome Clear(SiteId store, IReadOnlyCollection<CellIndex> footprint)
        {
            var result = Clearing.Clear(store, footprint, Storage, new WorkOrders());
            foreach (var edit in result.Edits)
            {
                StockpileHandler.KeepOccupancy(Editor, edit);
            }

            return result.Outcome;
        }

        public TerrainGrid Terrain { get; }

        public Stockpiles Stockpiles { get; }

        public StorageSites Storage { get; }

        public TerrainEditor Editor { get; }

        public ObstaclesDouble Obstacles { get; } = new();

        public PortDouble Port { get; } = new();

        public ClearingOfStores Clearing { get; }

        public Dictionary<CellIndex, int> Water => _water.DepthsMm;

        public StockpileId Stockpile(long held, long reserved, params CellIndex[] cells)
        {
            var site = Storage.Create();
            var id = Stockpiles.Add([.. cells], site);
            Stockpiles.MarkPrepared(id);
            if (held > 0)
            {
                var lot = Lot.Create(Catalogue, "earth", held, [("substrate", "silt"), ("soil", "without")]);
                Storage.Enter(site, lot);
                if (reserved > 0)
                {
                    Storage.Reserve(site, lot.Variant, reserved);
                }
            }

            StockpileHandler.KeepOccupancy(Editor, Stockpiles.OccupancyOf(id));
            return id;
        }

        public SiteId SiteOf(StockpileId id)
        {
            Assert.True(Stockpiles.TryGet(id, out var stockpile));
            return stockpile.Site;
        }

        public long ReservedAt(StockpileId id) =>
            Stockpiles.LotsOf(id).Sum(lot => _resources.Sites.ReservedAt(SiteOf(id), lot.Variant));

        public void EvaluateWater() => Stockpiles.EvaluateWater(_water);

        public bool IsClosed(CellIndex cell) => Terrain.Occupancy(cell).HasFlag(CellOccupancy.NoWalking);

        public long TotalEverywhere() =>
            _resources.Sites.Ids.Sum(site => _resources.Sites.LotsOf(site).Sum(lot => lot.Quantity));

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
    }

    // What the owner of reservations does: the amount and its reservation go together.
    private sealed class CarrierDouble(StorageSites storage) : IReservationCarrier
    {
        public void Follow(SiteId source, SiteId destination, LotVariant variant, long quantity)
        {
            storage.Unreserve(source, variant, quantity);
            storage.Move(source, destination, variant, quantity);
            storage.Reserve(destination, variant, quantity);
        }
    }

    private sealed class PortDouble : IStoragePort
    {
        public List<ClearingStore> Stores { get; } = [];

        public HashSet<SiteId> Wet { get; } = [];

        public List<(SiteId Site, int Cells)> Emptied { get; } = [];

        public IReadOnlyList<ClearingStore> StoragesOn(IReadOnlyCollection<CellIndex> footprint) =>
            [.. Stores.Where(store => store.Cells.Any(footprint.Contains)).OrderBy(store => store.Site)];

        public bool IsWet(SiteId storage) => Wet.Contains(storage);

        public void Empty(SiteId storage, IReadOnlyCollection<CellIndex> footprint) =>
            Emptied.Add((storage, footprint.Count));
    }

    private sealed class WaterDouble : IStockpileWater
    {
        public Dictionary<CellIndex, int> DepthsMm { get; } = [];

        public int DepthMm(CellIndex cell) => DepthsMm.GetValueOrDefault(cell);
    }

    private sealed class ObstaclesDouble : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }
}
