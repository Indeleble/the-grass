using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The material of the walls and the stone a cut keeps for them (terraforming, rules 4, 5 and 9).
public class WallMaterialReservationTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const long CubicMetre = 1_000_000;
    private const int StallDays = 5;
    private const long DayMs = 86_400_000;
    private const byte Stone = 0;
    private const byte Wood = 1;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // A wall section of one metre on a cell of 2 m is a face of 2 m2: 10 m3 of stone or 2 m3 of wood.
    private static readonly TerraformingParameters Parameters = TerraformingSamples.Parameters with
    {
        WallMaterials =
        [
            new WallMaterialParameters("stone", new Ratio(4, 1), new Ratio(2, 1), 3, new Ratio(5, 1)),
            new WallMaterialParameters("wood", new Ratio(2, 1), new Ratio(1, 1), 1.5, new Ratio(1, 1)),
        ],
    };

    // CA-57
    [Fact]
    public void Reserve_AWoodWallWithoutStockpiledWood_TakesItFromTheStocksOfTheColony()
    {
        var game = new Game();
        var stocks = game.Storage("wood", 5 * CubicMetre);
        var wall = game.Wall(Wood, Cell(10, 10));

        game.Reserve(wall);

        Assert.Equal(SegmentState.Pending, game.StateOf(wall));
        Assert.Equal(2 * CubicMetre, game.Reserved(stocks));
    }

    // CA-57
    [Fact]
    public void Reserve_AWoodWall_TakesTheStockpiledWoodBeforeTheStocks()
    {
        var game = new Game();
        var stocks = game.Storage("wood", 5 * CubicMetre);
        var stockpile = game.Stockpile(Cell(20, 20), "wood", CubicMetre);
        var wall = game.Wall(Wood, Cell(10, 10));

        game.Reserve(wall);

        Assert.Equal((CubicMetre, CubicMetre), (game.Reserved(stockpile), game.Reserved(stocks)));
    }

    // CA-57
    [Fact]
    public void Reserve_TwoWorks_BothTakeWoodOfTheSameStockpile()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(20, 20), "wood", 4 * CubicMetre);
        var first = game.Wall(Wood, Cell(10, 10));
        var second = game.Wall(Wood, Cell(30, 30));

        game.Reserve(first, second);

        Assert.Equal(4 * CubicMetre, game.Reserved(stockpile));
    }

    // Rule 9: all or nothing.
    [Fact]
    public void Reserve_NotEnoughAnywhere_WaitsForMaterialAndReservesNothing()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(20, 20), "stone", 4 * CubicMetre);
        var stocks = game.Storage("stone", 5 * CubicMetre);
        var wall = game.Wall(Stone, Cell(10, 10));

        game.Reserve(wall);

        Assert.Equal(SegmentState.WaitingForMaterial, game.StateOf(wall));
        Assert.Equal((0L, 0L), (game.Reserved(stockpile), game.Reserved(stocks)));
    }

    // CA-93m
    [Fact]
    public void Reserve_StoneOnlyInAWetStockpile_WaitsUntilThereIsDryStone()
    {
        var game = new Game();
        var wet = game.Stockpile(Cell(20, 20), "stone", 20 * CubicMetre);
        game.Soak(wet, 300);
        var wall = game.Wall(Stone, Cell(10, 10));

        game.Reserve(wall);

        Assert.Equal(SegmentState.WaitingForMaterial, game.StateOf(wall));
        Assert.Equal(0, game.Reserved(wet));

        var dry = game.Stockpile(Cell(40, 40), "stone", 10 * CubicMetre);
        game.Reserve(wall);

        Assert.Equal(SegmentState.Pending, game.StateOf(wall));
        Assert.Equal((0L, 10 * CubicMetre), (game.Reserved(wet), game.Reserved(dry)));
    }

    // CA-66
    [Fact]
    public void Cut_KeepsTheStoneItsWallsAskAndNoOtherWorkTakesIt()
    {
        var game = new Game();
        var other = game.Wall(Stone, Cell(40, 40));
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cut, wall) = game.CutAndWall(RockRow(3), Stone, Cell(10, 10));

        game.Apply(cut);

        Assert.Equal((10 * CubicMetre, 2 * CubicMetre), (game.Committed(stockpile), game.Free(stockpile)));

        game.Reserve(other, wall);

        Assert.Equal(SegmentState.WaitingForMaterial, game.StateOf(other));
        Assert.Equal(SegmentState.Pending, game.StateOf(wall));
        Assert.Equal((0L, 10 * CubicMetre), (game.Committed(stockpile), game.Reserved(stockpile)));
        Assert.Equal(2 * CubicMetre, game.Free(stockpile));
    }

    // Rule 4: only stone walls keep the stone of a cut.
    [Fact]
    public void Cut_OfAnOrderWithAWoodWall_KeepsNoStone()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cut, _) = game.CutAndWall(RockRow(3), Wood, Cell(10, 10));

        game.Apply(cut);

        Assert.Equal((0L, 12 * CubicMetre), (game.Committed(stockpile), game.Free(stockpile)));
    }

    // Rule 4: free once no wall is left without its material.
    [Fact]
    public void Apply_AWallWithoutReservation_FreesTheStoneKeptForIt()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cut, wall) = game.CutAndWall(RockRow(3), Stone, Cell(10, 10));
        game.Apply(cut);

        game.Apply(wall);

        Assert.Equal((0L, 12 * CubicMetre), (game.Committed(stockpile), game.Free(stockpile)));
    }

    // Rule 4: the stone wall takes its stone from a dry stockpile, so the stone kept in the flooded one is free.
    [Fact]
    public void Reserve_TheLastStoneWall_FreesTheStoneThoughAWoodWallIsPending()
    {
        var game = new Game();
        var flooded = game.Stockpile(Cell(25, 10));
        var (cuts, walls) = game.CutsAndWalls([RockRow(3)], (Stone, Cell(10, 10)), (Wood, Cell(10, 20)));
        game.Apply(cuts[0]);
        Assert.Equal(10 * CubicMetre, game.Committed(flooded));
        game.Soak(flooded, 300);
        game.Stockpile(Cell(40, 40), "stone", 10 * CubicMetre);

        game.Reserve(walls[0]);

        Assert.Equal(SegmentState.Pending, game.StateOf(walls[1]));
        Assert.Equal((0L, 12 * CubicMetre), (game.Committed(flooded), game.Free(flooded)));
    }

    // Rule 4
    [Theory]
    [InlineData(Stone, 0L)]
    [InlineData(Wood, 10 * CubicMetre)]
    public void Apply_AWallOfStoneAndWoodWalls_OnlyTheStoneWallsHoldTheStone(byte built, long committed)
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cuts, walls) = game.CutsAndWalls([RockRow(3)], (Stone, Cell(10, 10)), (Wood, Cell(10, 20)));
        game.Apply(cuts[0]);

        game.Apply(walls[built]);

        Assert.Equal((committed, (12 * CubicMetre) - committed), (game.Committed(stockpile), game.Free(stockpile)));
    }

    // Rule 4: a batch shares its stone, but its wood walls do not hold it.
    [Fact]
    public void Cancel_TheOrderOfTheStoneWallOfABatch_FreesTheStoneThoughAWoodWallIsPending()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cut, stoneWall) = game.CutAndWall(RockRow(3), Stone, Cell(10, 10));
        var woodWall = game.Wall(Wood, Cell(10, 20));
        game.JoinBatch(stoneWall, woodWall);
        game.Apply(cut);
        Assert.Equal(2 * CubicMetre, game.Free(stockpile));

        game.CancelOrderOf(stoneWall);

        Assert.Equal(SegmentState.Pending, game.StateOf(woodWall));
        Assert.Equal(12 * CubicMetre, game.Free(stockpile));
    }

    // CA-H047-1
    [Theory]
    [InlineData(StallDays * DayMs, 10 * CubicMetre)]
    [InlineData((StallDays * DayMs) + 1, 0L)]
    public void Release_AWallStalledMoreThanTheDays_FreesTheCommittedStone(long stalledMs, long committed)
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cut, wall) = game.CutAndWall(RockRow(3), Stone, Cell(10, 10));
        game.Apply(cut);

        var outcome = game.Release(stalledMs, wall);

        Assert.True(outcome.Applied);
        Assert.Equal((committed, (12 * CubicMetre) - committed), (game.Committed(stockpile), game.Free(stockpile)));
    }

    // CA-H047-1
    [Fact]
    public void Release_EveryWallOfTheOrderStalled_FreesTheCommittedStone()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cuts, walls) = game.CutsAndWalls([RockRow(3)], Cell(10, 10), Cell(10, 20));
        game.Apply(cuts[0]);

        game.Release(30 * DayMs, walls);

        Assert.Equal((0L, 12 * CubicMetre), (game.Committed(stockpile), game.Free(stockpile)));
    }

    // CA-H047-2
    [Fact]
    public void Release_WithAWallOfTheOrderThatIsNotStalled_KeepsTheStone()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cuts, walls) = game.CutsAndWalls([RockRow(3)], Cell(10, 10), Cell(10, 20));
        game.Apply(cuts[0]);

        game.Release(30 * DayMs, walls[0]);

        Assert.Equal(12 * CubicMetre, game.Committed(stockpile));
    }

    // CA-H047-2
    [Fact]
    public void Release_AWallWhileACutOfTheOrderIsPending_KeepsTheStone()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cuts, walls) = game.CutsAndWalls([RockRow(3), RockRow(3, z: 30)], Cell(10, 10));
        game.Apply(cuts[0]);

        game.Release(30 * DayMs, walls);

        Assert.Equal(10 * CubicMetre, game.Committed(stockpile));
    }

    // CA-H047-1 and rule 4: the stone is committed with the stone walls only.
    [Theory]
    [InlineData(Stone, 0L)]
    [InlineData(Wood, 10 * CubicMetre)]
    public void Release_WithStoneAndWoodWalls_OnlyTheStoneWallsHoldTheStone(byte stalledWall, long committed)
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var (cuts, walls) = game.CutsAndWalls([RockRow(3)], (Stone, Cell(10, 10)), (Wood, Cell(10, 20)));
        game.Apply(cuts[0]);

        game.Release(30 * DayMs, walls[stalledWall]);

        Assert.Equal(committed, game.Committed(stockpile));
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    // Cells cut one metre into rock: 4 m3 of stone each.
    private static CellIndex[] RockRow(int cells, int z = 10) =>
        [.. Enumerable.Range(0, cells).Select(i => Cell(15 + i, z))];

    private sealed class Game
    {
        private const string Works = "works";

        private static readonly string[] SubstrateIds = ["rock"];
        private static readonly IReadOnlyList<Substrate> Substrates = [Rock()];

        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly StorageSites _storage;
        private readonly Stockpiles _stockpiles;
        private readonly WorkOrders _orders = new();
        private readonly CommandQueue _queue;
        private readonly CancelWorkOrderHandler _cancellation;
        private readonly Water _water = new();
        private long _applied;

        public Game()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            var terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = Game.SubstrateIds,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(level => level - Metre).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            _storage = new StorageSites(_resources);
            _stockpiles = SurplusDoubles.Empty(_resources);
            var placement = new StockpilePlacement(terrain, new NoObstacles(), _orders, _stockpiles);
            var materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, Substrates, Game.SubstrateIds, new SurplusDoubles.FixedSoil());
            var reservations = new EarthReservations(_stockpiles, placement, materials, Parameters);
            var surplus = SurplusDoubles.Surplus(
                terrain, _orders, _stockpiles, Game.SubstrateIds, Substrates, Side);

            var types = new CommandTypeRegistry();
            ReserveEarth.Register(types);
            ApplySegment.Register(types);
            ReleaseStalledEarth.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([Works], []));
            _queue.RegisterHandler(new ReserveEarthHandler(terrain, _orders, reservations, _storage));
            _queue.RegisterHandler(new ReleaseStalledEarthHandler(_orders, _storage, materials, Parameters));
            _cancellation = new CancelWorkOrderHandler(_orders, _storage, materials, Parameters);
            _queue.RegisterHandler(
                new ApplySegmentHandler(
                    terrain, new TerrainEditor(terrain), _orders, surplus, _storage, Parameters));
        }

        /// <summary>A storage of the colony that is not a stockpile.</summary>
        public SiteId Storage(string resource, long quantity)
        {
            var site = _storage.Create();
            _storage.Enter(site, Lot.Create(SurplusDoubles.Catalogue, resource, quantity));
            return site;
        }

        public SiteId Stockpile(CellIndex cell, string? resource = null, long quantity = 0)
        {
            var site = _storage.Create();
            var id = _stockpiles.Add([cell], site);
            _stockpiles.MarkPrepared(id);
            if (resource is not null)
            {
                _storage.Enter(site, Lot.Create(SurplusDoubles.Catalogue, resource, quantity));
            }

            return site;
        }

        public void Soak(SiteId site, int depthMm)
        {
            _water.Depth = depthMm;
            _stockpiles.EvaluateWater(_stockpiles.Ids.Single(id => SiteOf(id) == site), _water);
        }

        public SegmentId Wall(byte material, CellIndex cell)
        {
            var id = _orders.Create([WallSegment(cell)], walls: [Planned(material, cell)]);
            return _orders.Segments.Of(id)[0];
        }

        public (SegmentId Cut, SegmentId Wall) CutAndWall(CellIndex[] cut, byte material, CellIndex wall)
        {
            // The sections of the walls are the first segments of their order.
            var id = _orders.Create([WallSegment(wall), Dig(cut)], walls: [Planned(material, wall)]);
            var segments = _orders.Segments.Of(id);
            return (segments[1], segments[0]);
        }

        /// <summary>One order with several cuts and one stone wall in each of the given cells.</summary>
        public (SegmentId[] Cuts, SegmentId[] Walls) CutsAndWalls(CellIndex[][] cuts, params CellIndex[] walls) =>
            CutsAndWalls(cuts, [.. walls.Select(cell => (Stone, cell))]);

        public (SegmentId[] Cuts, SegmentId[] Walls) CutsAndWalls(
            CellIndex[][] cuts, params (byte Material, CellIndex Cell)[] walls)
        {
            var id = _orders.Create(
                [.. walls.Select(wall => WallSegment(wall.Cell)), .. cuts.Select(Dig)],
                walls: [.. walls.Select(wall => Planned(wall.Material, wall.Cell))]);
            var segments = _orders.Segments.Of(id).ToArray();
            return (segments[walls.Length..], segments[..walls.Length]);
        }

        // The double of the works: they say what is stopped and for how long.
        public CommandOutcome Release(long stalledMs, params SegmentId[] segments) => Send(
            _queue.SinkForSystem(Works).Emit(new ReleaseStalledEarthCommand(
                [.. segments.Select(id => new StalledSegment(id, new Duration(stalledMs)))], StallDays)));

        private static SegmentDefinition Dig(CellIndex[] cut) => new(
            SegmentTask.Cut,
            new Duration(1),
            [.. cut.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre)))]);

        public void Apply(SegmentId segment) => Assert.True(Send(
            _queue.SinkForSystem(Works).Emit(new ApplySegmentCommand(segment, 0, HasSoil: false))).Applied);

        public void Reserve(params SegmentId[] segments) => Assert.True(Send(
            _queue.SinkForSystem(Works).Emit(new ReserveEarthCommand([.. segments]))).Applied);

        public void JoinBatch(params SegmentId[] segments) => _orders.JoinBatch([.. segments.Select(OrderOf)]);

        // One order alone, as the port of the roads does.
        public void CancelOrderOf(SegmentId segment) => _cancellation.Cancel(OrderOf(segment));

        private WorkOrderId OrderOf(SegmentId id)
        {
            Assert.True(_orders.Segments.TryGet(id, out var segment));
            return segment.Order;
        }

        public SegmentState StateOf(SegmentId id)
        {
            Assert.True(_orders.Segments.TryGet(id, out var segment));
            return segment.State;
        }

        public long Reserved(SiteId site) => Sum(site, variant => _resources.Sites.ReservedAt(site, variant));

        public long Free(SiteId site) => Sum(site, variant => _storage.FreeAt(site, variant));

        // Whatever any of the few orders of a test keeps.
        public long Committed(SiteId site) => Sum(
            site,
            variant => Enumerable.Range(1, 3)
                .Sum(order => _resources.Sites.CommittedAt(site, variant, new CommitGroupId(order))));

        private long Sum(SiteId site, System.Func<LotVariant, long> amount) =>
            _resources.Sites.LotsOf(site).Sum(lot => amount(lot.Variant));

        private static SegmentDefinition WallSegment(CellIndex cell) => new(
            SegmentTask.Wall, new Duration(1), [new TargetCell(cell, new Elevation(Ground + Metre))]);

        private static PlannedWall Planned(byte material, CellIndex cell) => new(
            StepDirection.East,
            material,
            [cell],
            [
                new PlannedSection(cell, new Elevation(Ground), new Elevation(Ground + Metre))
                {
                    LengthMm = StepGeometry.LengthMm(StepDirection.East),
                },
            ]);

        private SiteId SiteOf(StockpileId id)
        {
            Assert.True(_stockpiles.TryGet(id, out var stockpile));
            return stockpile.Site;
        }

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_applied);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        private static Substrate Rock() => new()
        {
            Type = SubstrateType.Rock,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = 90,
        };
    }

    private sealed class Water : IStockpileWater
    {
        public int Depth { get; set; }

        public int DepthMm(CellIndex cell) => Depth;
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }
}
