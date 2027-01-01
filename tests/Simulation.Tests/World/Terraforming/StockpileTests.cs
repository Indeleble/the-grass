using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The stockpiles the player places (terraforming, rule 5).
public class StockpileTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const long Capacity = 2_000_000_000;
    private const long HundredCubicMetres = 100_000_000;
    private const long Preparation = 28_800_000;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly ContentTable<ResourceDefinition> Catalogue = ResourceFixtures.Catalogue();

    // CA-24l
    [Theory]
    [InlineData(StockpileObstacle.Building, 2)]
    [InlineData(StockpileObstacle.Storage, 3)]
    [InlineData(StockpileObstacle.Footbridge, 4)]
    public void Place_OnWhatCannotHoldIt_IsRejectedWithItsReason(StockpileObstacle obstacle, int reason)
    {
        var game = new Game();
        game.Obstacles[Cell(21, 20)] = obstacle;

        var outcome = game.TryPlace(Cell(20, 20), Cell(21, 20));

        Assert.False(outcome.Applied);
        Assert.Equal(new ReasonCode((ushort)reason), outcome.Reason);
        Assert.Empty(game.Stockpiles.Ids);
    }

    // CA-24l: a road is nothing the placement asks about, and neither is a loose pile.
    [Fact]
    public void Place_OverALoosePile_IsAccepted()
    {
        var game = new Game();
        game.PileOf("stone", HundredCubicMetres, Cell(20, 20));

        Assert.True(game.TryPlace(Cell(20, 20)).Applied);
    }

    // Rule 5 and hydraulic works, rule 3: a canal locks the two cells of its face.
    [Theory]
    [InlineData(20, false)]
    [InlineData(21, false)]
    [InlineData(19, true)]
    [InlineData(22, true)]
    public void Place_OnACellWithADitch_IsRejectedWithItsReason(int x, bool applied)
    {
        var game = new Game();
        game.DitchEastOf(Cell(20, 20));

        var outcome = game.TryPlace(Cell(x, 20));

        Assert.Equal(applied, outcome.Applied);
        Assert.Equal(applied ? ReasonCode.None : new ReasonCode(15), outcome.Reason);
    }

    [Fact]
    public void Place_InTheFootprintOfAnUnfinishedOrder_IsRejected()
    {
        var game = new Game();
        game.OrderOver(Cell(20, 20));

        var outcome = game.TryPlace(Cell(20, 20));

        Assert.Equal(StockpileRejections.WorkOrderFootprint, outcome.Reason);
    }

    [Fact]
    public void Place_OverAnotherStockpileOrOffTheMap_IsRejected()
    {
        var game = new Game();
        game.Place(Cell(20, 20));

        Assert.Equal(StockpileRejections.StockpileInFootprint, game.TryPlace(Cell(20, 20)).Reason);
        Assert.Equal(StockpileRejections.NotOnMap, game.TryPlace(new CellIndex(Side * Side)).Reason);
    }

    // CA-69a: the part of the player.
    [Fact]
    public void Placed_CostsItsPreparation_AndReceivesNothingUntilThen()
    {
        var game = new Game();
        var id = game.Place(Cell(20, 20));
        var source = game.PileOf("stone", HundredCubicMetres, Cell(30, 30));

        Assert.Equal(new Duration(Preparation), game.Stockpiles.PreparationWorkOf(id));
        Assert.Equal(StockpileRejections.NotPrepared, game.Receive(source, id, "stone", 1).Reason);

        Assert.True(game.Prepare(id).Applied);

        Assert.Equal(new Duration(0), game.Stockpiles.PreparationWorkOf(id));
        Assert.True(game.Receive(source, id, "stone", HundredCubicMetres).Applied);
        Assert.Equal(HundredCubicMetres, game.Stockpiles.ContentOf(id));
    }

    [Fact]
    public void Prepare_TwiceOrOfNothing_IsRejected()
    {
        var game = new Game();
        var id = game.Prepared(Cell(20, 20));

        Assert.Equal(StockpileRejections.AlreadyPrepared, game.Prepare(id).Reason);
        Assert.Equal(StockpileRejections.NoSuchStockpile, game.Prepare(new StockpileId(99)).Reason);
    }

    [Theory]
    [InlineData(Capacity, true)]
    [InlineData(Capacity + 1, false)]
    public void Receive_UpToTheCapacity(long quantity, bool accepted)
    {
        var game = new Game();
        var id = game.Prepared(Cell(20, 20));
        var source = game.PileOf("stone", quantity, Cell(30, 30));

        var outcome = game.Receive(source, id, "stone", quantity);

        Assert.Equal(accepted, outcome.Applied);
        Assert.Equal(accepted ? ReasonCode.None : StockpileRejections.Full, outcome.Reason);
    }

    [Fact]
    public void Receive_MoreThanTheSourceHasFree_IsRejected()
    {
        var game = new Game();
        var id = game.Prepared(Cell(20, 20));
        var source = game.PileOf("stone", 5, Cell(30, 30));

        Assert.Equal(StockpileRejections.NotThatMuch, game.Receive(source, id, "stone", 6).Reason);
        Assert.Equal(StockpileRejections.NoSuchSite, game.Receive(new SiteId(99), id, "stone", 1).Reason);
    }

    // CA-69b: the nearest first, ties by id, and what fits nowhere stays.
    [Fact]
    public void Empty_HaulsTheContentToTheOthersByNearness_AndKeepsWhatDoesNotFit()
    {
        var game = new Game();
        var emptied = game.Prepared(Cell(20, 20));
        var far = game.Prepared(Cell(20, 40));
        var east = game.Prepared(Cell(25, 20));
        var west = game.Prepared(Cell(15, 20));
        game.Fill(emptied, "stone", Capacity);
        game.Fill(east, "stone", Capacity - HundredCubicMetres);
        game.Fill(west, "stone", Capacity - HundredCubicMetres);
        game.Fill(far, "stone", Capacity - (3 * HundredCubicMetres));
        var before = game.TotalEverywhere();

        Assert.True(game.Empty(emptied).Applied);

        Assert.Equal(
            [(east, HundredCubicMetres), (west, HundredCubicMetres), (far, 3 * HundredCubicMetres)],
            game.Haulage.Hauls.Select(haul => (haul.To, haul.Quantity)));

        game.DeliverHauls();

        Assert.Equal(Capacity - (5 * HundredCubicMetres), game.Stockpiles.ContentOf(emptied));
        Assert.Equal(Capacity, game.Stockpiles.ContentOf(far));
        Assert.Equal(before, game.TotalEverywhere());
    }

    [Fact]
    public void Empty_SkipsTheUnpreparedTheWetAndThoseUnderAnOrder()
    {
        var game = new Game();
        var emptied = game.Prepared(Cell(20, 20));
        game.Place(Cell(21, 20));
        game.Prepared(Cell(22, 20));
        game.Prepared(Cell(23, 20));
        var usable = game.Prepared(Cell(30, 20));
        game.Water[Cell(22, 20)] = 300;
        game.EvaluateWater();
        game.OrderOver(Cell(23, 20));
        game.Fill(emptied, "wood", 7);

        game.Empty(emptied);

        Assert.Equal([usable], game.Haulage.Hauls.Select(haul => haul.To));
    }

    // CA-69c
    [Fact]
    public void Retire_TheEmptyOneGoes_AndTheOneWithContentIsRejected()
    {
        var game = new Game();
        var empty = game.Prepared(Cell(20, 20));
        var full = game.Prepared(Cell(22, 20));
        game.Fill(full, "stone", 1);
        var site = game.SiteOf(empty);

        Assert.True(game.Retire(empty).Applied);
        Assert.Equal(StockpileRejections.NotEmpty, game.Retire(full).Reason);

        Assert.Equal([full], game.Stockpiles.Ids);
        Assert.False(game.Sites.Exists(site));
        Assert.True(game.TryPlace(Cell(20, 20)).Applied);
    }

    // CA-29d: the part of the player.
    [Fact]
    public void Emptied_ThePlayersStockpileStays()
    {
        var game = new Game();
        var emptied = game.Prepared(Cell(20, 20));
        game.Prepared(Cell(25, 20));
        game.Fill(emptied, "stone", 9);

        game.Empty(emptied);
        game.DeliverHauls();

        Assert.Equal(0, game.Stockpiles.ContentOf(emptied));
        Assert.Contains(emptied, game.Stockpiles.Ids);
    }

    // CA-93b
    [Fact]
    public void Place_OnWater_IsAcceptedButNotPreparedUntilTheWaterLeaves()
    {
        var game = new Game();
        game.Water[Cell(20, 20)] = 300;

        var id = game.Place(Cell(20, 20));

        Assert.Equal(StockpileRejections.UnderWater, game.Prepare(id).Reason);

        game.Water[Cell(20, 20)] = 49;
        game.EvaluateWater();

        Assert.True(game.Prepare(id).Applied);
    }

    // CA-93b
    [Fact]
    public void Wet_NothingGoesInOrOut_AndWhatItHoldsStillCounts()
    {
        var game = new Game();
        var wet = game.Prepared(Cell(20, 20));
        var dry = game.Prepared(Cell(25, 20));
        game.Fill(wet, "stone", 5);
        var source = game.PileOf("stone", 5, Cell(30, 30));
        game.Water[Cell(20, 20)] = 300;
        game.EvaluateWater();
        var before = game.TotalEverywhere();

        Assert.Equal(StockpileRejections.UnderWater, game.Receive(source, wet, "stone", 1).Reason);
        Assert.Equal(StockpileRejections.UnderWater, game.Receive(game.SiteOf(wet), dry, "stone", 1).Reason);
        Assert.Equal(StockpileRejections.UnderWater, game.Empty(wet).Reason);
        Assert.Empty(game.Haulage.Hauls);
        Assert.Equal(5, game.Stockpiles.ContentOf(wet));
        Assert.Equal(before, game.TotalEverywhere());
    }

    // CA-93f: visible from 50 mm with 20 mm of hysteresis; any cell brings it in, all have to leave.
    [Theory]
    [InlineData(70, true)]
    [InlineData(69, false)]
    public void Wet_EntersFromTheVisibleDepthPlusTheHysteresis(int depthMm, bool wet)
    {
        var game = new Game();
        var id = game.Place(Cell(20, 20), Cell(21, 20));
        game.Water[Cell(21, 20)] = depthMm;

        game.EvaluateWater();

        Assert.Equal(wet, game.IsWet(id));
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(49, false)]
    public void Wet_LeavesOnlyBelowTheVisibleDepth(int depthMm, bool wet)
    {
        var game = new Game();
        var id = game.Place(Cell(20, 20), Cell(21, 20));
        game.Water[Cell(21, 20)] = 300;
        game.EvaluateWater();
        game.Water[Cell(21, 20)] = depthMm;

        game.EvaluateWater();

        Assert.Equal(wet, game.IsWet(id));
    }

    [Fact]
    public void Walking_IsClosedWhileItHoldsSomething()
    {
        var game = new Game();
        var id = game.Prepared(Cell(20, 20), Cell(21, 20));
        var other = game.Prepared(Cell(30, 20));

        Assert.False(game.IsClosed(Cell(20, 20)));

        game.Fill(id, "stone", 3);

        Assert.True(game.IsClosed(Cell(20, 20)));
        Assert.True(game.IsClosed(Cell(21, 20)));
        Assert.Equal([Cell(20, 20), Cell(21, 20)], game.Stockpiles.ClosedCells());

        Assert.True(game.Receive(game.SiteOf(id), other, "stone", 3).Applied);

        Assert.False(game.IsClosed(Cell(20, 20)));
        Assert.False(game.IsClosed(Cell(21, 20)));
        Assert.True(game.IsClosed(Cell(30, 20)));
    }

    [Fact]
    public void State_TheSameCommandsGiveTheSameHash_AndItSeesEveryChange()
    {
        static (ulong Placed, ulong Prepared, ulong Wet) Play()
        {
            var game = new Game();
            var id = game.Place(Cell(20, 20));
            var placed = game.Hash();
            game.Prepare(id);
            var prepared = game.Hash();
            game.Water[Cell(20, 20)] = 300;
            game.EvaluateWater();
            return (placed, prepared, game.Hash());
        }

        var (placed, prepared, wet) = Play();

        Assert.Equal(3, new[] { placed, prepared, wet }.Distinct().Count());
        Assert.Equal((placed, prepared, wet), Play());
    }

    [Fact]
    public void Register_DeclaresTheCommandsOfStockpiles()
    {
        var types = Types();

        Assert.Equal(
            [
                "terraforming.place_stockpile",
                "terraforming.prepare_stockpile",
                "terraforming.stockpile_receive",
                "terraforming.empty_stockpile",
                "terraforming.retire_stockpile",
            ],
            types.Registrations.Select(registration => registration.Declaration.TextId));
        Assert.All(types.Registrations, registration =>
            Assert.Equal(ApplyStage.General, registration.Declaration.Stage));
    }

    [Fact]
    public void Codecs_WriteAndReadBackEveryCommand()
    {
        var codecs = new CommandCodecs(Types());
        StockpileCodecs.AddTo(codecs, new LotVariantCodec(Catalogue));
        var variant = Lot.Create(Catalogue, "stone", 1).Variant;
        var place = new PlaceStockpileCommand([Cell(20, 20), Cell(21, 20)]);
        var receive = new StockpileReceiveCommand(new SiteId(3), new StockpileId(2), variant, 5);

        Assert.Equal(place.Cells, ReadBack(codecs, place).Cells);
        Assert.Equal(receive, ReadBack(codecs, receive) with { Variant = variant });
        Assert.Equal(variant, ReadBack(codecs, receive).Variant);
        Assert.Equal(new StockpileId(2), ReadBack(codecs, new PrepareStockpileCommand(new StockpileId(2))).Stockpile);
        Assert.Equal(new StockpileId(3), ReadBack(codecs, new EmptyStockpileCommand(new StockpileId(3))).Stockpile);
        Assert.Equal(new StockpileId(4), ReadBack(codecs, new RetireStockpileCommand(new StockpileId(4))).Stockpile);
    }

    private static TCommand ReadBack<TCommand>(CommandCodecs codecs, TCommand command)
        where TCommand : struct
    {
        var writer = new CanonicalWriter();
        codecs.Write(in command, writer);
        return (TCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));
    }

    private static CommandTypeRegistry Types()
    {
        var types = new CommandTypeRegistry();
        StockpileCommands.Register(types, new LotVariantCodec(Catalogue));
        return types;
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    // Flat ground, resources, the handler of stockpiles and doubles of what is not there yet.
    private sealed class Game
    {
        private readonly ResourceState _resources = new(Catalogue);
        private readonly WorkOrders _orders = new();
        private readonly TerrainGrid _terrain = Flat();
        private readonly CommandQueue _queue;
        private readonly WaterDouble _water = new();
        private readonly ObstaclesDouble _obstacles = new();
        private long _step;

        public Game()
        {
            Stockpiles = new Stockpiles(Sites, new RecordedClosures(), TerraformingSamples.Parameters, visibleMinDepthM: 0.05);
            _queue = new CommandQueue(Types(), new EmitterTable(["haulage", "works"], []));
            var handler = new StockpileHandler(
                Stockpiles,
                new StockpilePlacement(_terrain, _obstacles, _orders, Stockpiles),
                new StorageSites(_resources),
                new TerrainEditor(_terrain),
                _water,
                Haulage);
            _queue.RegisterHandler<PlaceStockpileCommand>(handler);
            _queue.RegisterHandler<PrepareStockpileCommand>(handler);
            _queue.RegisterHandler<StockpileReceiveCommand>(handler);
            _queue.RegisterHandler<EmptyStockpileCommand>(handler);
            _queue.RegisterHandler<RetireStockpileCommand>(handler);
        }

        public Stockpiles Stockpiles { get; }

        public HaulageDouble Haulage { get; } = new();

        public ResourceSites Sites => _resources.Sites;

        public Dictionary<CellIndex, int> Water => _water.DepthsMm;

        public Dictionary<CellIndex, StockpileObstacle> Obstacles => _obstacles.ByCell;

        public void DitchEastOf(CellIndex cell) => new TerrainEditor(_terrain).Apply(TerrainEdit.ChannelPlacement(
            new[] { new FaceChannelRow(Shape.EastFace(cell), 40, 3_000, 2_000, 1_000, false) }));

        public CommandOutcome TryPlace(params CellIndex[] cells) =>
            Send(_queue.PlayerInbox.Submit(new PlaceStockpileCommand([.. cells])));

        public StockpileId Place(params CellIndex[] cells)
        {
            var outcome = TryPlace(cells);
            Assert.True(outcome.Applied);
            return new StockpileId(outcome.ResultValue);
        }

        public StockpileId Prepared(params CellIndex[] cells)
        {
            var id = Place(cells);
            Assert.True(Prepare(id).Applied);
            return id;
        }

        public CommandOutcome Prepare(StockpileId id) =>
            Send(_queue.SinkForSystem("works").Emit(new PrepareStockpileCommand(id)));

        public CommandOutcome Receive(SiteId from, StockpileId to, string resource, long quantity) =>
            Receive(from, to, Lot.Create(Catalogue, resource, 1, Discrete(resource)).Variant, quantity);

        public CommandOutcome Empty(StockpileId id) =>
            Send(_queue.PlayerInbox.Submit(new EmptyStockpileCommand(id)));

        public CommandOutcome Retire(StockpileId id) =>
            Send(_queue.PlayerInbox.Submit(new RetireStockpileCommand(id)));

        public void Fill(StockpileId id, string resource, long quantity)
        {
            var source = PileOf(resource, quantity, Cell(60, 60));
            Assert.True(Receive(source, id, resource, quantity).Applied);
        }

        public SiteId PileOf(string resource, long quantity, CellIndex cell) =>
            Sites.DropOnPile(cell, Lot.Create(Catalogue, resource, quantity, Discrete(resource)));

        public void DeliverHauls()
        {
            foreach (var haul in Haulage.Hauls)
            {
                Assert.True(Receive(haul.From, haul.To, haul.Variant, haul.Quantity).Applied);
            }

            Haulage.Hauls.Clear();
        }

        public void EvaluateWater() => Stockpiles.EvaluateWater(_water);

        public void OrderOver(CellIndex cell) => _orders.Create(
            [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(cell, new Elevation(0))])],
            [cell]);

        public SiteId SiteOf(StockpileId id)
        {
            Assert.True(Stockpiles.TryGet(id, out var stockpile));
            return stockpile.Site;
        }

        public bool IsWet(StockpileId id)
        {
            Assert.True(Stockpiles.TryGet(id, out var stockpile));
            return stockpile.IsWet;
        }

        public bool IsClosed(CellIndex cell) => _terrain.Occupancy(cell).HasFlag(CellOccupancy.NoWalking);

        public long TotalEverywhere() =>
            Sites.Ids.Sum(site => Sites.LotsOf(site).Sum(lot => lot.Quantity));

        public ulong Hash()
        {
            var writer = new CanonicalWriter();
            Stockpiles.WriteState(writer);
            return writer.ComputeHash();
        }

        private CommandOutcome Receive(SiteId from, StockpileId to, LotVariant variant, long quantity) =>
            Send(_queue.SinkForSystem("haulage").Emit(new StockpileReceiveCommand(from, to, variant, quantity)));

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        private static (string, string)[] Discrete(string resource) =>
            resource == "earth" ? [("substrate", "silt"), ("soil", "without")] : [];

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

    private sealed class HaulageDouble : IStockpileHaulage
    {
        public List<StockpileHaul> Hauls { get; } = [];

        public void Haul(in StockpileHaul haul) => Hauls.Add(haul);
    }
}
