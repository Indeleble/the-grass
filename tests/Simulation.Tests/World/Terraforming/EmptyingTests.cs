using System;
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

// The emptying segment inside an order (terraforming, rule 5; story 016c-1): it is made, put first and applied.
public class EmptyingTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const long TenCubicMetres = 10_000_000;
    private const int DeepWaterMm = 500;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // Rule 3, point 1: the clearings go before the walls, the cuts and the fills.
    [Fact]
    public void Order_PutsTheEmptyingsFirst()
    {
        PlannedCell[] cells = [new(Cell(1, 1), new Elevation(Ground), new Elevation(Ground - 10))];
        var plan = SegmentPlan.Of(Shape, TerraformingSamples.Parameters, cells)
            .WithClearings([new ClearingStore(new SiteId(7), [Cell(1, 1)]), new ClearingStore(new SiteId(8), [Cell(2, 1)])]);

        var order = SegmentOrder.Of(plan, [3]);

        Assert.Equal(
            [
                new OrderStep(OrderStepKind.Emptying, 0),
                new OrderStep(OrderStepKind.Emptying, 1),
                new OrderStep(OrderStepKind.Wall, 3),
                new OrderStep(OrderStepKind.Segment, 0),
            ],
            order);
    }

    // CA-94d: an order that treads a stockpile is buildable and starts with its emptying.
    [Fact]
    public void Evaluate_AnAreaOverAStockpile_StartsWithItsEmptying()
    {
        var game = new Game();
        game.Stockpile(TenCubicMetres, Cell(20, 20), Cell(21, 20));

        var evaluation = game.Validation.Evaluate(Level(Cell(20, 20), Ground - (Metre / 2)).AsSpan());

        Assert.True(evaluation.IsBuildable);
        Assert.Equal(SegmentTask.Emptying, evaluation.Segments[0].Task);
        Assert.Equal([Cell(20, 20), Cell(21, 20)], evaluation.Segments[0].Cells.Select(cell => cell.Cell));
        Assert.Single(evaluation.Segments, segment => segment.Task == SegmentTask.Emptying);
        Assert.Contains(evaluation.Segments, segment => segment.Task == SegmentTask.Cut);
    }

    [Fact]
    public void Evaluate_AnAreaThatTreadsNoStore_HasNoEmptying()
    {
        var game = new Game();
        game.Stockpile(TenCubicMetres, Cell(40, 40));

        var evaluation = game.Validation.Evaluate(Level(Cell(20, 20), Ground - (Metre / 2)).AsSpan());

        Assert.DoesNotContain(evaluation.Segments, segment => segment.Task == SegmentTask.Emptying);
    }

    // CA-94d: the emptying carries the content to the nearest stockpile and the segments that touch it go after.
    [Fact]
    public void Apply_TheEmptying_MovesTheContentAndLetsTheCutThrough()
    {
        var game = new Game();
        var trodden = game.Stockpile(TenCubicMetres, Cell(20, 20));
        var near = game.Stockpile(0, Cell(30, 20));
        var (emptying, cut) = game.OrderOver(trodden);

        Assert.False(game.Handler.Validate(Command(cut), default).IsValid);

        Assert.True(game.Handler.Validate(Command(emptying), default).IsValid);
        game.Handler.Apply(Command(emptying), default);

        Assert.Equal(SegmentState.Finished, game.StateOf(emptying));
        Assert.Equal(TenCubicMetres, game.Stockpiles.ContentOf(near));
        Assert.Equal([near], game.Stockpiles.Ids);
        Assert.True(game.Handler.Validate(Command(cut), default).IsValid);
    }

    // CA-94e: with water on the stockpile the emptying waits under water and the cut does not start.
    [Fact]
    public void Underwater_AnEmptyingWithWater_WaitsAndTheCutDoesNotStart_UntilTheWaterGoes()
    {
        var game = new Game();
        var trodden = game.Stockpile(TenCubicMetres, Cell(20, 20));
        var near = game.Stockpile(0, Cell(30, 20));
        var (emptying, cut) = game.OrderOver(trodden);
        game.Water[Cell(20, 20)] = DeepWaterMm;

        game.RunWater();

        Assert.Equal(SegmentState.Underwater, game.StateOf(emptying));
        Assert.False(game.Handler.Validate(Command(emptying), default).IsValid);
        Assert.False(game.Handler.Validate(Command(cut), default).IsValid);
        Assert.Equal(0, game.Stockpiles.ContentOf(near));

        game.Water.Clear();
        game.RunWater();

        Assert.Equal(SegmentState.Pending, game.StateOf(emptying));
        game.Handler.Apply(Command(emptying), default);
        Assert.Equal(TenCubicMetres, game.Stockpiles.ContentOf(near));
    }

    // Nothing is lost: with no room elsewhere the emptying stays pending and the stockpile keeps its content.
    [Fact]
    public void Apply_TheEmptyingWithNoRoomElsewhere_StaysPendingAndKeepsTheContent()
    {
        var game = new Game();
        var trodden = game.Stockpile(TenCubicMetres, Cell(20, 20));
        var (emptying, _) = game.OrderOver(trodden);

        game.Handler.Apply(Command(emptying), default);

        Assert.Equal(SegmentState.Pending, game.StateOf(emptying));
        Assert.Equal(TenCubicMetres, game.Stockpiles.ContentOf(trodden));
    }

    private static ApplySegmentCommand Command(SegmentId segment) => new(segment, 0, HasSoil: false);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static ImmutableArray<TargetCell> Level(CellIndex cell, int units) => [new(cell, new Elevation(units))];

    private sealed class Game
    {
        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly WaterDouble _water = new();
        private readonly UnderwaterProcess _underwater;

        public Game()
        {
            Terrain = Flat();
            Stockpiles = SurplusDoubles.Empty(_resources);
            Storage = new StorageSites(_resources);
            var editor = new TerrainEditor(Terrain);
            Substrates = [Soil()];
            var surplus = SurplusDoubles.Surplus(Terrain, Orders, Stockpiles, ["silt"], Substrates, Side);
            var placement = new StockpilePlacement(Terrain, new NoObstacles(), Orders, Stockpiles);
            var clearing = new ClearingOfStores(Stockpiles, placement, new Carrier(Storage), new NoStorages());
            Validation = new WorkOrderValidation(
                Terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus, clearing);
            Handler = new ApplySegmentHandler(
                Terrain, editor, Orders, surplus, Storage, TerraformingSamples.Parameters, clearing);
            _underwater = new UnderwaterProcess(
                Orders, Terrain, Stockpiles, _water, TerraformingSamples.Parameters, new NoCommands());
        }

        // Nothing these tests put under water ends an order.
        private sealed class NoCommands : ICommandSink
        {
            public CommandTicket Emit<TCommand>(in TCommand command)
                where TCommand : struct => throw new InvalidOperationException("No command was expected.");
        }

        public TerrainGrid Terrain { get; }

        public Stockpiles Stockpiles { get; }

        public StorageSites Storage { get; }

        public WorkOrders Orders { get; } = new();

        public WorkOrderValidation Validation { get; }

        public ApplySegmentHandler Handler { get; }

        public Dictionary<CellIndex, int> Water => _water.DepthsMm;

        private IReadOnlyList<Substrate> Substrates { get; }

        public StockpileId Stockpile(long held, params CellIndex[] cells)
        {
            var site = Storage.Create();
            var id = Stockpiles.Add([.. cells], site);
            Stockpiles.MarkPrepared(id);
            if (held > 0)
            {
                Storage.Enter(site, Lot.Create(SurplusDoubles.Catalogue, "earth", held, [("substrate", "silt"), ("soil", "without")]));
            }

            return id;
        }

        // The emptying of a stockpile and a cut that touches its first cell, as the validation would make them.
        public (SegmentId Emptying, SegmentId Cut) OrderOver(StockpileId stockpile)
        {
            Stockpiles.TryGet(stockpile, out var store);
            var cell = store.Cells[0];
            var order = Orders.Create(
            [
                new SegmentDefinition(
                    SegmentTask.Emptying, default, [.. store.Cells.Select(at => new TargetCell(at, Terrain.Surface(at)))]),
                new SegmentDefinition(SegmentTask.Cut, new Duration(1), Level(cell, Ground - (Metre / 2))),
            ]);
            var segments = Orders.Segments.Of(order);
            return (segments[0], segments[1]);
        }

        public SegmentState StateOf(SegmentId segment)
        {
            Orders.Segments.TryGet(segment, out var found);
            return found.State;
        }

        public void RunWater() => _underwater.Run(default);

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
                BottomTop = surface.Select(level => level - Metre).ToArray(),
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

    private sealed class WaterDouble : IStockpileWater
    {
        public Dictionary<CellIndex, int> DepthsMm { get; } = [];

        public int DepthMm(CellIndex cell) => DepthsMm.GetValueOrDefault(cell);
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }
}
