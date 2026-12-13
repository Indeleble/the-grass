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

// CA-69a, the automatic stockpile (D53): its preparation is in the hours of the order from the start.
public class StockpileSurplusForecastTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const long Capacity = 2_000_000_000;
    private const long Preparation = 28_800_000;

    [Fact]
    public void Evaluate_ACutWithNowhereToLeaveIt_AddsThePreparationOfOneStockpile()
    {
        var roomy = new Game();
        roomy.Prepared(Cell(50, 50));
        var game = new Game();

        var evaluation = game.Evaluate(-Metre, Cell(20, 20));

        Assert.Equal(
            roomy.Evaluate(-Metre, Cell(20, 20)).Work.Milliseconds + Preparation, evaluation.Work.Milliseconds);
    }

    [Fact]
    public void Confirm_TheTotalOfTheOrderHasThePreparationOnce()
    {
        var roomy = new Game();
        roomy.Prepared(Cell(50, 50));
        var game = new Game();
        CellIndex[] twoSegments = [Cell(10, 10), Cell(40, 40)];

        var work = game.Confirm(-Metre, twoSegments);

        Assert.Equal(roomy.Confirm(-Metre, twoSegments) + Preparation, work);
    }

    // CA-93a
    [Fact]
    public void Evaluate_WithAWetStockpile_IsAsBuildableAndOnlyTakesLonger()
    {
        var game = new Game();
        var id = game.Prepared(Cell(50, 50));
        var dry = game.Evaluate(-Metre, Cell(20, 20));

        game.Stockpiles.EvaluateWater(id, new Flooded());
        var wet = game.Evaluate(-Metre, Cell(20, 20));

        Assert.Equal(dry.Footprint, wet.Footprint);
        Assert.Equal(dry.Work.Milliseconds + Preparation, wet.Work.Milliseconds);
    }

    [Fact]
    public void Evaluate_AFill_AddsNothing()
    {
        var roomy = new Game();
        roomy.Prepared(Cell(50, 50));

        Assert.Equal(
            roomy.Evaluate(Metre, Cell(20, 20)).Work, new Game().Evaluate(Metre, Cell(20, 20)).Work);
    }

    [Theory]
    [InlineData("unprepared")]
    [InlineData("wet")]
    [InlineData("in the footprint")]
    public void Evaluate_AStockpileThatWillNotReceive_DoesNotCount(string kind)
    {
        var game = new Game();
        var cell = kind == "in the footprint" ? Cell(20, 20) : Cell(50, 50);
        var id = game.Stockpiles.Add([cell], game.Storage.Create());
        if (kind != "unprepared")
        {
            game.Stockpiles.MarkPrepared(id);
        }

        if (kind == "wet")
        {
            game.Stockpiles.EvaluateWater(id, new Flooded());
        }

        Assert.Equal(
            new Game().Evaluate(-Metre, Cell(20, 20)).Work, game.Evaluate(-Metre, Cell(20, 20)).Work);
        Assert.Equal([1], game.Surplus.AutomaticsFor([1], [Cell(20, 20)]));
    }

    [Fact]
    public void Automatics_TheRoomOfOneServesTheCutsThatFollow()
    {
        var game = new Game();

        var automatics = game.Surplus.AutomaticsFor([Capacity * 3 / 4, Capacity / 4, Capacity / 2], []);

        Assert.Equal([1, 0, 1], automatics);
    }

    [Fact]
    public void Automatics_ACutOverTheCapacity_CountsEachOne()
    {
        var game = new Game();

        Assert.Equal([3], game.Surplus.AutomaticsFor([(2 * Capacity) + 1], []));
    }

    [Fact]
    public void Automatics_OnlyWhatTheExistingOnesCannotTake()
    {
        var game = new Game();
        var id = game.Prepared(Cell(50, 50));
        game.Fill(id, Capacity - 10);

        Assert.Equal([0, 1], game.Surplus.AutomaticsFor([10, 1], []));
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private sealed class Flooded : IStockpileWater
    {
        public int DepthMm(CellIndex cell) => 300;
    }

    private sealed class Game
    {
        private static readonly string[] SubstrateIds = ["silt"];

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

        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly TerrainGrid _terrain = Flat();
        private readonly WorkOrders _orders = new();
        private readonly WorkOrderValidation _validation;

        public Game()
        {
            Stockpiles = SurplusDoubles.Empty(_resources);
            Storage = new StorageSites(_resources);
            Surplus = SurplusDoubles.Surplus(_terrain, _orders, Stockpiles, SubstrateIds, Substrates, Side);
            _validation = new WorkOrderValidation(
                _terrain, Substrates, TerraformingSamples.Parameters, _orders, Surplus);
        }

        public Stockpiles Stockpiles { get; }

        public StorageSites Storage { get; }

        public StockpileSurplus Surplus { get; }

        public WorkOrderEvaluation Evaluate(int rise, params CellIndex[] cells)
        {
            ImmutableArray<TargetCell> area =
                [.. cells.Select(cell => new TargetCell(cell, new Elevation(Ground + rise)))];
            var evaluation = _validation.Evaluate(area.AsSpan());
            Assert.True(evaluation.IsBuildable);
            return evaluation;
        }

        public long Confirm(int rise, params CellIndex[] cells)
        {
            var evaluation = Evaluate(rise, cells);
            var order = _orders.Create([.. evaluation.Segments], [.. evaluation.Footprint]);
            return _orders.WorkOf(order).Milliseconds;
        }

        public StockpileId Prepared(CellIndex cell)
        {
            var id = Stockpiles.Add([cell], Storage.Create());
            Stockpiles.MarkPrepared(id);
            return id;
        }

        public void Fill(StockpileId id, long quantity)
        {
            Assert.True(Stockpiles.TryGet(id, out var stockpile));
            Storage.Enter(stockpile.Site, Lot.Create(SurplusDoubles.Catalogue, "stone", quantity));
        }

        private static TerrainGrid Flat()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = new GridShape(Side, Side, chunkSideCells: 16),
                SubstrateIds = Game.SubstrateIds,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(level => level - (20 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
