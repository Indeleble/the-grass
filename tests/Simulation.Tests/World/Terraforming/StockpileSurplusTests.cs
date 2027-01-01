using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Where the excavated material goes (terraforming, rules 4, 5 and 11).
public class StockpileSurplusTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Silt = 0;
    private const byte Granite = 2;

    // A cell of 2 x 2 m dug 1 m deep, in cubic centimetres.
    private const long CellCube = 4_000_000;
    private const long Capacity = 2_000_000_000;
    private const long HundredCubicMetres = 100_000_000;

    // Apart on purpose: where a stockpile is born looks at the water that is seen, not at the depth works stop at.
    private const int VisibleDepthMm = 50;
    private const double WorksMinDepthM = 0.08;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // The amount that enters is exactly the one that leaves the ground.
    [Fact]
    public void Cut_WithoutAStockpile_LeavesTheEarthInAnAutomaticOne()
    {
        var game = new Game();

        game.Cut(Metre, Cell(20, 20));

        var id = Assert.Single(game.Stockpiles.Ids);
        Assert.True(game.Stockpiles.TryGet(id, out var stockpile));
        Assert.True(stockpile.IsAutomatic);
        Assert.True(stockpile.IsPrepared);
        Assert.Equal(CellCube, game.Stockpiles.ContentOf(id));
        Assert.True(game.IsClosed(Assert.Single(stockpile.Cells)));
        var lot = Assert.Single(game.Stockpiles.LotsOf(id));
        Assert.Equal(SurplusDoubles.Catalogue.IdOf("earth"), lot.Variant.ResourceId);
        Assert.Contains(("substrate", "silt"), lot.DiscreteValues());
        Assert.Empty(game.Violations());
    }

    [Fact]
    public void Cut_KeepsEarthWithSoilApartFromEarthWithout()
    {
        var game = new Game();
        game.Raise(Metre, hasSoil: false, Cell(20, 20));

        game.Cut(2 * Metre, Cell(20, 20));

        var lots = game.Stockpiles.LotsOf(Assert.Single(game.Stockpiles.Ids));
        Assert.Equal(2 * CellCube, lots.Sum(lot => lot.Quantity));
        var bare = Assert.Single(lots, lot => lot.DiscreteValues().Contains(("soil", "without")));
        Assert.False(bare.Carries("organic_matter_pct"));
        Assert.False(bare.Carries("ph"));
        var soil = Assert.Single(lots, lot => lot.DiscreteValues().Contains(("soil", "with")));
        Assert.Equal(new Ratio(3, 1), soil.ValueOf("organic_matter_pct"));
        Assert.Equal(new Ratio(13, 2), soil.ValueOf("ph"));
    }

    [Fact]
    public void Cut_OfRock_EntersAsStone()
    {
        var game = new Game(top: Granite);

        game.Cut(Metre, Cell(20, 20));

        var lot = Assert.Single(game.Stockpiles.LotsOf(Assert.Single(game.Stockpiles.Ids)));
        Assert.Equal(SurplusDoubles.Catalogue.IdOf("stone"), lot.Variant.ResourceId);
        Assert.Equal(CellCube, lot.Quantity);
        Assert.Empty(game.Violations());
    }

    [Fact]
    public void Fill_LeavesNothingInAnyStockpile()
    {
        var game = new Game();

        game.Raise(Metre, hasSoil: false, Cell(20, 20));

        Assert.Empty(game.Stockpiles.Ids);
    }

    [Fact]
    public void Cut_WithEveryCellAlreadyAtItsTarget_LeavesNothing()
    {
        var game = new Game();

        game.Cut(0, Cell(20, 20));

        Assert.Empty(game.Stockpiles.Ids);
    }

    // CA-29a
    [Fact]
    public void Automatic_IsAtTheNearestCellFreeOfOrdersBuildingsRoadsAndWater()
    {
        var game = new Game();
        game.OrderOver(Cell(19, 20));
        game.Obstacles[Cell(21, 20)] = StockpileObstacle.Building;
        game.RoadsAndWetPiles.Add(Cell(20, 19));
        game.Water[Cell(20, 21)] = 300;

        game.Cut(Metre, Cell(20, 20));

        Assert.Equal([Cell(19, 19)], game.OnlyStockpile().Cells);
    }

    // Hydraulic works, rule 3: neither of the two cells of a face with a canal takes an automatic one.
    [Fact]
    public void Automatic_SkipsTheCellsWithADitch()
    {
        var game = new Game();
        game.DitchEastOf(Cell(20, 19));

        game.Cut(Metre, Cell(20, 20));

        Assert.Equal([Cell(19, 20)], game.OnlyStockpile().Cells);
    }

    // CA-24i
    [Theory]
    [InlineData(49, 20, 19)]
    [InlineData(50, 19, 20)]
    public void Automatic_ACellIsFreeBelowTheVisibleDepth(int depthMm, int x, int z)
    {
        var game = new Game();
        game.Water[Cell(20, 19)] = depthMm;

        game.Cut(Metre, Cell(20, 20));

        Assert.Equal([Cell(x, z)], game.OnlyStockpile().Cells);
    }

    // CA-24i
    [Fact]
    public void Automatic_NeverOnAWetPile()
    {
        var game = new Game();
        game.RoadsAndWetPiles.Add(Cell(20, 19));

        game.Cut(Metre, Cell(20, 20));

        Assert.Equal([Cell(19, 20)], game.OnlyStockpile().Cells);
    }

    // CA-29b
    [Fact]
    public void Surplus_AtTheSameDistance_GoesToTheLowerId()
    {
        var game = new Game();
        var first = game.Prepared(Cell(25, 20));
        var second = game.Prepared(Cell(15, 20));

        game.Cut(Metre, Cell(20, 20));

        Assert.Equal(CellCube, game.Stockpiles.ContentOf(first));
        Assert.Equal(0, game.Stockpiles.ContentOf(second));
        Assert.True(game.IsClosed(Cell(25, 20)));
    }

    // CA-29c
    [Fact]
    public void Surplus_WhatDoesNotFit_GoesToTheNextByNearness()
    {
        var game = new Game();
        var near = game.Prepared(Cell(28, 32));
        var next = game.Prepared(Cell(20, 32));
        game.Fill(near, "stone", Capacity - HundredCubicMetres);

        game.Cut(Metre, Block(30, 30, width: 15, depth: 5));

        Assert.Equal(Capacity, game.Stockpiles.ContentOf(near));
        Assert.Equal(2 * HundredCubicMetres, game.Stockpiles.ContentOf(next));
        Assert.Equal(2, game.Stockpiles.Ids.Count);
    }

    // CA-29c
    [Fact]
    public void Surplus_WithNoOtherWithRoom_GoesToANewAutomaticOne()
    {
        var game = new Game();
        var near = game.Prepared(Cell(28, 32));
        game.Fill(near, "stone", Capacity - HundredCubicMetres);

        game.Cut(Metre, Block(30, 30, width: 15, depth: 5));

        var made = Assert.Single(game.Stockpiles.Ids, id => id != near);
        Assert.Equal(2 * HundredCubicMetres, game.Stockpiles.ContentOf(made));
    }

    [Fact]
    public void Surplus_OverTheCapacityOfOne_MakesAsManyAsItTakes()
    {
        var game = new Game();

        game.Cut(10 * Metre, Block(30, 30, width: 8, depth: 8));

        Assert.Equal(
            [Capacity, (640 * CellCube) - Capacity],
            game.Stockpiles.Ids.Select(game.Stockpiles.ContentOf));
        Assert.Empty(game.Violations());
    }

    // CA-93g: the cut.
    [Fact]
    public void Surplus_SkipsTheStockpileWithWater()
    {
        var game = new Game();
        var wet = game.Prepared(Cell(22, 20));
        var dry = game.Prepared(Cell(30, 20));
        game.Water[Cell(22, 20)] = 300;
        game.EvaluateWater();

        game.Cut(Metre, Cell(20, 20));

        Assert.Equal(0, game.Stockpiles.ContentOf(wet));
        Assert.Equal(CellCube, game.Stockpiles.ContentOf(dry));
    }

    // CA-94g
    [Fact]
    public void Surplus_SkipsTheStockpileUnderAnUnfinishedOrder()
    {
        var game = new Game();
        var under = game.Prepared(Cell(22, 20));
        var clear = game.Prepared(Cell(30, 20));
        game.OrderOver(Cell(22, 20));

        game.Cut(Metre, Cell(20, 20));

        Assert.Equal(0, game.Stockpiles.ContentOf(under));
        Assert.Equal(CellCube, game.Stockpiles.ContentOf(clear));
    }

    // CA-29f: the double of hydraulic works digs a ditch of 3 m3.
    [Fact]
    public void Ditch_ItsEarthIsBornAsAStockpileByTheSegment()
    {
        var game = new Game();

        game.Cut(7_500, Cell(20, 20));

        Assert.Equal([Cell(20, 19)], game.OnlyStockpile().Cells);
        Assert.Equal(3_000_000, game.Stockpiles.ContentOf(game.OnlyStockpile().Id));
    }

    // CA-29d
    [Fact]
    public void Automatic_DisappearsOnceEmptyWithoutReservations()
    {
        var game = new Game();
        game.Cut(Metre, Cell(20, 20));
        var made = game.OnlyStockpile();
        var other = game.Prepared(Cell(30, 20));
        var variant = game.Stockpiles.LotsOf(made.Id).Single().Variant;
        Assert.True(game.Sites.TryReserve(made.Site, variant, 1));

        game.Empty(made.Id);
        game.DeliverHauls();

        Assert.Contains(made.Id, game.Stockpiles.Ids);

        game.Sites.Unreserve(made.Site, variant, 1, default);
        game.Empty(made.Id);
        game.DeliverHauls();

        Assert.Equal([other], game.Stockpiles.Ids);
        Assert.False(game.Sites.Exists(made.Site));
        Assert.False(game.IsClosed(made.Cells[0]));
        Assert.Empty(game.Violations());
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static CellIndex[] Block(int x, int z, int width, int depth) =>
    [
        .. Enumerable.Range(0, width * depth).Select(at => Cell(x + (at % width), z + (at / width))),
    ];

    // Flat silt with soil, or rock, the two handlers and doubles of what is not there yet.
    private sealed class Game
    {
        private static readonly IReadOnlyList<Substrate> Substrates =
            [Make(SubstrateType.Soil), Make(SubstrateType.Soil), Make(SubstrateType.Rock)];

        private readonly ConservationAudit _audit = new(SurplusDoubles.Catalogue);
        private readonly ResourceState _resources;
        private readonly WorkOrders _orders = new();
        private readonly TerrainGrid _terrain;
        private readonly CommandQueue _queue;
        private readonly WaterDouble _water = new();
        private readonly ObstaclesDouble _obstacles = new();
        private readonly GroundDouble _ground = new();
        private readonly HaulageDouble _haulage = new();
        private long _step;

        public Game(byte top = Silt)
        {
            _terrain = Flat(top);
            _resources = new ResourceState(SurplusDoubles.Catalogue, _audit);
            Stockpiles = new Stockpiles(Sites, new RecordedClosures(), TerraformingSamples.Parameters, WorksMinDepthM);
            var types = new CommandTypeRegistry();
            StockpileCommands.Register(types, new LotVariantCodec(SurplusDoubles.Catalogue));
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["haulage", "works"], []));
            var editor = new TerrainEditor(_terrain);
            var storage = new StorageSites(_resources);
            var placement = new StockpilePlacement(_terrain, _obstacles, _orders, Stockpiles);
            var surplus = new StockpileSurplus(
                Stockpiles,
                placement,
                new ExcavatedMaterials(
                    SurplusDoubles.Catalogue,
                    Substrates,
                    ["silt", "gravel", "granite"],
                    new SurplusDoubles.FixedSoil()),
                new SurplusGround(new SurplusDoubles.BruteForceSearch(Side), _ground, _water, VisibleDepthMm));
            var handler = new StockpileHandler(Stockpiles, placement, storage, editor, _water, _haulage);
            _queue.RegisterHandler<PlaceStockpileCommand>(handler);
            _queue.RegisterHandler<PrepareStockpileCommand>(handler);
            _queue.RegisterHandler<StockpileReceiveCommand>(handler);
            _queue.RegisterHandler<EmptyStockpileCommand>(handler);
            _queue.RegisterHandler<RetireStockpileCommand>(handler);
            _queue.RegisterHandler(new ApplySegmentHandler(
                _terrain, editor, _orders, surplus, storage, TerraformingSamples.Parameters));
        }

        public Stockpiles Stockpiles { get; }

        public ResourceSites Sites => _resources.Sites;

        public Dictionary<CellIndex, int> Water => _water.DepthsMm;

        public Dictionary<CellIndex, StockpileObstacle> Obstacles => _obstacles.ByCell;

        public HashSet<CellIndex> RoadsAndWetPiles => _ground.Taken;

        public IReadOnlyList<ConservationViolation> Violations() => _audit.Check(Sites);

        public Stockpile OnlyStockpile()
        {
            Assert.True(Stockpiles.TryGet(Assert.Single(Stockpiles.Ids), out var stockpile));
            return stockpile;
        }

        public void DitchEastOf(CellIndex cell) => new TerrainEditor(_terrain).Apply(TerrainEdit.ChannelPlacement(
            new[] { new FaceChannelRow(Shape.EastFace(cell), 40, 3_000, 2_000, 1_000, false) }));

        public void Cut(int depth, params CellIndex[] cells) => Work(SegmentTask.Cut, -depth, false, cells);

        public void Raise(int thickness, bool hasSoil, params CellIndex[] cells) =>
            Work(SegmentTask.Fill, thickness, hasSoil, cells);

        public void OrderOver(CellIndex cell) => _orders.Create(
            [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(cell, new Elevation(0))])],
            [cell]);

        public StockpileId Prepared(params CellIndex[] cells)
        {
            var outcome = Send(_queue.PlayerInbox.Submit(new PlaceStockpileCommand([.. cells])));
            var id = new StockpileId(outcome.ResultValue);
            Send(_queue.SinkForSystem("works").Emit(new PrepareStockpileCommand(id)));
            return id;
        }

        public void Fill(StockpileId id, string resource, long quantity)
        {
            var lot = Lot.Create(SurplusDoubles.Catalogue, resource, quantity);
            var variant = lot.Variant;
            var source = Sites.DropOnPile(Cell(60, 60), lot);
            _audit.Entered(variant, quantity);
            Receive(source, id, variant, quantity);
        }

        public void Empty(StockpileId id) => Send(_queue.PlayerInbox.Submit(new EmptyStockpileCommand(id)));

        public void DeliverHauls()
        {
            foreach (var haul in _haulage.Hauls)
            {
                Receive(haul.From, haul.To, haul.Variant, haul.Quantity);
            }

            _haulage.Hauls.Clear();
        }

        public void EvaluateWater() => Stockpiles.EvaluateWater(_water);

        public bool IsClosed(CellIndex cell) => _terrain.Occupancy(cell).HasFlag(CellOccupancy.NoWalking);

        private void Work(SegmentTask task, int rise, bool hasSoil, CellIndex[] cells)
        {
            var order = _orders.Create(
                [new SegmentDefinition(
                    task,
                    new Duration(1),
                    [.. cells.Select(cell => new TargetCell(
                        cell, new Elevation(_terrain.Surface(cell).Units + rise)))])],
                cells);
            var segment = _orders.Segments.Of(order)[0];
            Send(_queue.SinkForSystem("works").Emit(new ApplySegmentCommand(segment, Silt, hasSoil)));
        }

        private void Receive(SiteId from, StockpileId to, LotVariant variant, long quantity) =>
            Send(_queue.SinkForSystem("haulage").Emit(new StockpileReceiveCommand(from, to, variant, quantity)));

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied, $"Rejected with {outcome.Reason}.");
            return outcome;
        }

        private static Substrate Make(SubstrateType type) => new()
        {
            Type = type,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = 25,
        };

        private static TerrainGrid Flat(byte top)
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt", "gravel", "granite"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(top, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(top, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - (20 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }

    private sealed class WaterDouble : IStockpileWater
    {
        public Dictionary<CellIndex, int> DepthsMm { get; } = [];

        public int DepthMm(CellIndex cell) => DepthsMm.GetValueOrDefault(cell);
    }

    private sealed class ObstaclesDouble : IStockpileObstacles
    {
        public Dictionary<CellIndex, StockpileObstacle> ByCell { get; } = [];

        public StockpileObstacle At(CellIndex cell) => ByCell.GetValueOrDefault(cell);
    }

    private sealed class GroundDouble : IAutomaticStockpileGround
    {
        public HashSet<CellIndex> Taken { get; } = [];

        public bool IsRoadOrWetPile(CellIndex cell) => Taken.Contains(cell);
    }

    private sealed class HaulageDouble : IStockpileHaulage
    {
        public List<StockpileHaul> Hauls { get; } = [];

        public void Haul(in StockpileHaul haul) => Hauls.Add(haul);
    }
}
