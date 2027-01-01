using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Roads;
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
    private const long TenCubicMetres = 10_000_000;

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

    // CA-H146-5: a built road whose parts have no order is not cut by the closing either.
    [Fact]
    public void Cancel_BesideARoadSplitWithoutOrders_LeavesAStepAndDoesNotCutIt()
    {
        var game = new ClosingGame(SplitRoadOverRowOne);
        var (order, _, undone) = game.StartedOrder();

        game.Cancel(order);

        var closing = game.ClosingSegments(order);
        Assert.All(undone, cell => Assert.DoesNotContain(closing, id => game.Touches(id, cell)));
        Assert.Contains(game.Orders.OpenStepsOf(order), step => step.Cause == OpenStepCause.Treads);
        foreach (var id in closing)
        {
            game.Apply(id);
        }

        Assert.All(undone, cell => Assert.Equal(Ground, game.Terrain.Surface(cell).Units));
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
        // Takes what the cut gives, which would otherwise make a stockpile in the way of the batters.
        game.Stockpile(0, ClosingGame.Cell(40, 40));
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

    // CA-H043-2 (cancelling with water): the only earth is in a wet stockpile, which no fill can reserve from, so
    // the border is left open for want of earth and the order does not wait for the stockpile to dry.
    [Fact]
    public void Cancel_WhenTheOnlyEarthIsInAWetStockpile_LeavesAStepForWantOfEarthAndNothingWaits()
    {
        var game = new ClosingGame();
        var (order, _) = game.StartedOrderWithACutAndAFill(rise: 1);
        game.SoakEveryStockpile(300);

        game.Cancel(order);

        Assert.Contains(game.Orders.OpenStepsOf(order), step => step.Cause == OpenStepCause.NoEarth);
        // The closing is carried out as planned: its cuts are applied, its fills reserve and are applied, and the
        // order ends without any wait for the stockpile to dry.
        var closing = game.ClosingSegments(order);
        foreach (var cut in closing.Where(id => game.TaskOf(id) == SegmentTask.Cut))
        {
            game.Apply(cut);
        }

        foreach (var fill in closing.Where(id => game.TaskOf(id) == SegmentTask.Fill))
        {
            Assert.Equal(1, game.Reserve(fill));
            Assert.NotNull(game.Orders.Segments.ReservationOf(fill));
            game.Apply(fill);
        }

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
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

    // CA-94h: the batter over a dry stockpile is ordered behind its emptying.
    [Fact]
    public void Cancel_AClosingOverADryStockpile_EmptiesItBeforeTheBattersThatTouchIt()
    {
        var game = new ClosingGame();
        var far = game.Stockpile(0, ClosingGame.Cell(40, 40));
        var (order, _, _) = game.StartedOrder();
        var trodden = game.Stockpile(TenCubicMetres, ClosingGame.Cell(2, 1));

        game.Cancel(order);

        var closing = game.ClosingSegments(order);
        Assert.Equal(SegmentTask.Emptying, game.TaskOf(closing[0]));
        Assert.Single(closing, id => game.TaskOf(id) == SegmentTask.Emptying);
        var touching = closing.Skip(1).Where(id => game.Touches(id, ClosingGame.Cell(2, 1))).ToArray();
        Assert.NotEmpty(touching);
        Assert.All(touching, id => Assert.False(game.TryApply(id)));
        foreach (var id in closing)
        {
            game.Apply(id);
        }

        Assert.False(game.Stockpiles.TryGet(trodden, out _));
        Assert.True(game.Stockpiles.ContentOf(far) >= TenCubicMetres);
        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
    }

    [Fact]
    public void Cancel_AClosingThatTreadsNoStockpile_HasNoEmptying()
    {
        var game = new ClosingGame();
        var (order, _, _) = game.StartedOrder();
        game.Stockpile(TenCubicMetres, ClosingGame.Cell(40, 40));

        game.Cancel(order);

        Assert.DoesNotContain(game.ClosingSegments(order), id => game.TaskOf(id) == SegmentTask.Emptying);
    }

    // CA-94h (water): the water is on the other cell of the stockpile, so it is the stockpile that stops the border.
    [Theory]
    [InlineData(69, false)]
    [InlineData(70, true)]
    public void Cancel_AClosingOverAStockpileWithWater_LeavesTheBorderOpenFromTheThreshold(int depthMm, bool isOpen)
    {
        var game = new ClosingGame();
        var (order, _, _) = game.StartedOrder();
        var trodden = game.Stockpile(TenCubicMetres, ClosingGame.Cell(2, 1), ClosingGame.Cell(2, 10));
        game.Stockpile(0, ClosingGame.Cell(40, 40));
        game.Stockpile(0, ClosingGame.Cell(42, 40));
        game.Water.Set([ClosingGame.Cell(2, 10)], depthMm);
        game.Stockpiles.EvaluateWater(game.Water);

        game.Cancel(order);

        var closing = game.ClosingSegments(order);
        Assert.Equal(isOpen, game.Orders.OpenStepsOf(order).Any(step => step.Cause == OpenStepCause.UnderWater));
        Assert.Equal(isOpen, !closing.Any(id => game.Touches(id, ClosingGame.Cell(2, 1))));
        Assert.Equal(TenCubicMetres, game.Stockpiles.ContentOf(trodden));
    }

    // An emptying with nowhere to carry to would wait for ever, so the border is left as it is and closing ends.
    [Theory]
    [InlineData(TenCubicMetres)]
    [InlineData(1)]
    public void Cancel_AClosingOverAStockpileWithNoRoomElsewhere_LeavesAStepThatTreads(long held)
    {
        var game = new ClosingGame();
        var (order, _, _) = game.StartedOrder();
        game.FillEveryStockpile();
        game.Stockpile(held, ClosingGame.Cell(2, 1));

        game.Cancel(order);

        var closing = game.ClosingSegments(order);
        Assert.DoesNotContain(closing, id => game.Touches(id, ClosingGame.Cell(2, 1)));
        Assert.Contains(game.Orders.OpenStepsOf(order), step => step.Cause == OpenStepCause.Treads);
        foreach (var id in closing)
        {
            game.Apply(id);
        }

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
    }

    // Each of the two would fit in the other, but both go: the room has to be outside all that the batters tread.
    [Fact]
    public void Cancel_AClosingOverTwoStockpilesThatOnlyFitInEachOther_StillEnds()
    {
        var game = new ClosingGame();
        var (order, _, _) = game.StartedOrder();
        game.FillEveryStockpile();
        game.Stockpile(1, ClosingGame.Cell(1, 1));
        game.Stockpile(1, ClosingGame.Cell(4, 1));

        game.Cancel(order);

        foreach (var id in game.ClosingSegments(order))
        {
            game.Apply(id);
        }

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
    }

    // An empty stockpile needs no room: its emptying only takes it away.
    [Fact]
    public void Cancel_AClosingOverAnEmptyStockpile_TakesItAway()
    {
        var game = new ClosingGame();
        var (order, _, _) = game.StartedOrder();
        var trodden = game.Stockpile(0, ClosingGame.Cell(2, 1));

        game.Cancel(order);

        var closing = game.ClosingSegments(order);
        Assert.Equal(SegmentTask.Emptying, game.TaskOf(closing[0]));
        game.Apply(closing[0]);
        Assert.False(game.Stockpiles.TryGet(trodden, out _));
    }

    // Water that reaches the stockpile after the cancellation gives up the emptying and the batters that wait for
    // it, or they would be laid over its content; the closing still ends.
    [Fact]
    public void Underwater_AClosingEmptying_GivesUpTheBattersThatTouchItsStockpile()
    {
        var game = new ClosingGame();
        var (order, _, _) = game.StartedOrder();
        var trodden = game.Stockpile(TenCubicMetres, ClosingGame.Cell(2, 1), ClosingGame.Cell(2, 10));
        game.Stockpile(0, ClosingGame.Cell(40, 40));
        game.Stockpile(0, ClosingGame.Cell(42, 40));
        game.Cancel(order);
        var closing = game.ClosingSegments(order);
        var touching = closing.Where(id => game.Touches(id, ClosingGame.Cell(2, 1))).ToArray();
        Assert.Contains(touching, id => game.TaskOf(id) == SegmentTask.Cut);
        game.Water.Set([ClosingGame.Cell(2, 10)], 70);

        game.RunWater();

        Assert.All(touching, id => Assert.Equal(SegmentState.Cancelled, game.StateOf(id)));
        var rest = closing.Except(touching).ToArray();
        foreach (var id in rest)
        {
            game.Apply(id);
        }

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        Assert.Equal(TenCubicMetres, game.Stockpiles.ContentOf(trodden));
    }

    // Earth reserved before the emptying would stay named at a site that is about to go.
    [Fact]
    public void Cancel_AClosingWithAnEmptying_ReservesTheEarthOfItsFillsAfterwards()
    {
        var game = new ClosingGame();
        game.Stockpile(0, ClosingGame.Cell(40, 40));
        var (order, _) = game.StartedOrderWithACutAndAFill(rise: 1);
        game.Stockpile(TenCubicMetres, ClosingGame.Cell(2, 4));

        game.Cancel(order);

        var closing = game.ClosingSegments(order);
        var fills = closing.Where(id => game.TaskOf(id) == SegmentTask.Fill).ToArray();
        Assert.NotEmpty(fills);
        Assert.Contains(closing, id => game.TaskOf(id) == SegmentTask.Emptying);
        Assert.All(fills, id => Assert.Null(game.Orders.Segments.ReservationOf(id)));
    }

    // What the order had kept for its fills in a stockpile that is emptied is free again, or it would stay kept at a
    // site that no longer exists.
    [Fact]
    public void Cancel_AClosingWithAnEmptying_FreesWhatTheOrderKeptInThatStockpile()
    {
        var game = new ClosingGame();
        var far = game.Stockpile(0, ClosingGame.Cell(40, 40));
        var (order, segments) = game.StartedOrderWithACutAndAFill(rise: 1);
        var trodden = game.Stockpile(TenCubicMetres, ClosingGame.Cell(2, 4));
        game.Keep(trodden, order, segments[0], TenCubicMetres);

        game.Cancel(order);

        Assert.Empty(CommittedEarth.Of(game.Orders, order));
        var emptying = game.ClosingSegments(order).Single(id => game.TaskOf(id) == SegmentTask.Emptying);
        game.Apply(emptying);
        Assert.False(game.Stockpiles.TryGet(trodden, out _));
        Assert.True(game.Stockpiles.ContentOf(far) >= TenCubicMetres);
    }

    // Story hydraulic works 056, the cut: a two metre bank reaches past the order, where a ditch has locked a column.
    [Fact]
    public void Cancel_AClosingCutThatReachesADitch_LeavesThatBorderOpenAndEnds()
    {
        var game = new ClosingGame();
        var order = game.Orders.Create(
            [ClosingGame.Dig(ClosingGame.Row(0), depthM: 2), ClosingGame.Dig(ClosingGame.Row(1), depthM: 2)],
            [.. ClosingGame.Row(0), .. ClosingGame.Row(1)]);
        game.Apply(game.Orders.Segments.Of(order).ToArray()[0]);
        var face = game.Ditch(ClosingGame.Cell(2, 2));

        game.Cancel(order);
        game.CarryOut(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        game.AssertLeftOpenBesideTheDitch(order, face);
    }

    // Story hydraulic works 056, the fill.
    [Fact]
    public void Cancel_AClosingFillThatReachesADitch_LeavesThatBorderOpenAndEnds()
    {
        var game = new ClosingGame();
        for (var pile = 0; pile < 8; pile++)
        {
            game.Stockpile(0, ClosingGame.Cell(40 + (2 * pile), 40));
        }

        game.FillEveryStockpile();
        var order = game.Orders.Create(
            [ClosingGame.Raise(ClosingGame.Row(3), 2), ClosingGame.Raise(ClosingGame.Row(4), 2)],
            [.. ClosingGame.Row(3), .. ClosingGame.Row(4)]);
        game.Apply(game.Orders.Segments.Of(order).ToArray()[0]);
        var face = game.Ditch(ClosingGame.Cell(2, 5));

        game.Cancel(order);
        game.CarryOut(order);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(order));
        game.AssertLeftOpenBesideTheDitch(order, face);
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

    // A built road along row 1, clear of row 0, and split in two: neither part has an order.
    private static RoadFootprints SplitRoadOverRowOne(ITerrainReader terrain)
    {
        const int AxisZ = 3_000;
        const int WidthMm = 1_500;
        var network = new RoadNetwork(4, 4, 32_000);
        var road = network.AddRoad();
        var (west, middle, east) = (new Mm2(0, AxisZ), new Mm2(6_000, AxisZ), new Mm2(12_000, AxisZ));
        var (start, cut, end) = (network.AddNode(west, 0), network.AddNode(middle, 0), network.AddNode(east, 0));

        RoadSectionDraft Draft(RoadNodeId from, Mm2 at, RoadNodeId to, Mm2 until) => new(
            road, from, to, 0, WidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(at), new(until)], [default(Primitive)]));

        var whole = network.AddSection(Draft(start, west, end, east));
        network.Transition(whole, RoadSectionState.UnderConstruction);
        network.Transition(whole, RoadSectionState.Built);
        network.Split(whole, [Draft(start, west, cut, middle), Draft(cut, middle, end, east)]);

        return new RoadFootprints(network, new NoRoadOrders(), terrain, RoadRulesOfData.Rules);
    }

    private sealed class NoRoads : IRoadFootprintReader
    {
        public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => [];
    }

    private sealed class NoRoadOrders : IRoadWorkOrderReader
    {
        public IRoadEarthworksReader InPlaceOf(ImmutableArray<WorkOrderId> replaced) => throw new NotSupportedException();

        public bool TryGetState(WorkOrderId order, out WorkOrderState state) => throw new NotSupportedException();

        public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            throw new NotSupportedException();

        public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
            throw new NotSupportedException();

        public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests) =>
            throw new NotSupportedException();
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
        private readonly StorageSites _storage;
        private readonly UnderwaterProcess _underwater;
        private long _applied;

        public ClosingGame(Func<ITerrainReader, IRoadFootprintReader>? roads = null)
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
            var storage = _storage = new StorageSites(resources);
            var stockpiles = Stockpiles = SurplusDoubles.Empty(resources);
            var placement = new StockpilePlacement(Terrain, new NoObstacles(), Orders, stockpiles);
            var clearing = new ClearingOfStores(stockpiles, placement, new Carrier(storage), new NoStorages());
            var materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, Substrates, SubstrateIds, new SurplusDoubles.FixedSoil());
            var surplus = SurplusDoubles.Surplus(Terrain, Orders, stockpiles, SubstrateIds, Substrates, Side);
            var around = new ClosingSurroundings(
                Terrain, roads?.Invoke(Terrain) ?? new NoRoads(), new NoObstacles(), Orders, stockpiles, Water, TerraformingSamples.Parameters);
            var closing = new ClosingBatters(Terrain, Substrates, TerraformingSamples.Parameters, around);
            var types = new CommandTypeRegistry();
            ApplySegment.Register(types);
            CancelWorkOrder.Register(types);
            ReserveEarth.Register(types);
            ReleaseEndedOrder.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["works"], []));
            _queue.RegisterHandler(new ReleaseEndedOrderHandler(Orders, storage, materials, TerraformingSamples.Parameters));
            _underwater = new UnderwaterProcess(
                Orders, Terrain, stockpiles, Water, TerraformingSamples.Parameters, _queue.SinkForSystem("works"));
            _queue.RegisterHandler(new ApplySegmentHandler(
                Terrain, new TerrainEditor(Terrain), Orders, surplus, storage, TerraformingSamples.Parameters, clearing));
            var reservations = new EarthReservations(stockpiles, placement, materials, TerraformingSamples.Parameters);
            _queue.RegisterHandler(new CancelWorkOrderHandler(Orders, storage, reservations, closing, clearing));
            _queue.RegisterHandler(new ReserveEarthHandler(Terrain, Orders, reservations, storage));
        }

        public TerrainGrid Terrain { get; }

        public Stockpiles Stockpiles { get; }

        public StockpileId Stockpile(long held, params CellIndex[] cells)
        {
            var site = _storage.Create();
            var id = Stockpiles.Add([.. cells], site);
            Stockpiles.MarkPrepared(id);
            if (held > 0)
            {
                _storage.Enter(site, Lot.Create(
                    SurplusDoubles.Catalogue, "earth", held, [("substrate", "silt"), ("soil", "without")]));
            }

            return id;
        }

        public void FillEveryStockpile()
        {
            foreach (var id in Stockpiles.Ids)
            {
                Stockpiles.TryGet(id, out var stockpile);
                _storage.Enter(stockpile.Site, Lot.Create(
                    SurplusDoubles.Catalogue,
                    "earth",
                    Stockpiles.Capacity.CubicCentimetres - Stockpiles.ContentOf(id),
                    [("substrate", "silt"), ("soil", "without")]));
            }
        }

        public void Keep(StockpileId stockpile, WorkOrderId order, SegmentId cut, long quantity)
        {
            Stockpiles.TryGet(stockpile, out var kept);
            var variant = Stockpiles.LotsOf(stockpile)[0].Variant;
            _storage.Commit(kept.Site, variant, CommittedEarth.GroupOf(Orders, order), quantity);
            Orders.Segments.Keep(cut, [new EarthSource(kept.Site, variant, quantity, cut)]);
        }

        public void SoakEveryStockpile(int depthMm)
        {
            foreach (var id in Stockpiles.Ids)
            {
                Stockpiles.TryGet(id, out var stockpile);
                Water.Set(stockpile.Cells, depthMm);
            }

            Stockpiles.EvaluateWater(Water);
        }

        public void RunWater() => _underwater.Run(default);

        public bool Touches(SegmentId segment, CellIndex cell) =>
            Orders.Segments.CellsOf(segment).ToArray().Any(target => target.Cell == cell);

        public bool TryApply(SegmentId segment) => Send(
            _queue.SinkForSystem("works").Emit(new ApplySegmentCommand(segment, 0, HasSoil: false))).Applied;

        public WorkOrders Orders { get; } = new();

        public Water Water { get; } = new();

        public static CellIndex Cell(int x, int z) => new((z * Side) + x);

        public static CellIndex[] Row(int z) => [.. Enumerable.Range(0, RowLength).Select(x => Cell(x, z))];

        public static SegmentDefinition Dig(CellIndex[] cells, int depthM = 1) => new(
            SegmentTask.Cut,
            new Duration(1),
            [.. cells.Select(cell => new TargetCell(cell, new Elevation(Ground - (depthM * Metre))))]);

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

        public FaceIndex Ditch(CellIndex cell)
        {
            var face = Terrain.Shape.EastFace(cell);
            new TerrainEditor(Terrain).Apply(TerrainEdit.ChannelPlacement(
                new[] { new FaceChannelRow(face, 50, Ground - (Metre / 2), 2_000, 1_000, false) }));
            Assert.True(Terrain.IsColumnLocked(cell));
            return face;
        }

        /// <summary>What the validation mode would send of a closing, once: a refused segment stays as it is.</summary>
        public void CarryOut(WorkOrderId order)
        {
            foreach (var id in ClosingSegments(order))
            {
                if (TaskOf(id) == SegmentTask.Fill && Orders.Segments.ReservationOf(id) is null)
                {
                    Reserve(id);
                }

                TryApply(id);
            }
        }

        public void AssertLeftOpenBesideTheDitch(WorkOrderId order, FaceIndex face)
        {
            Assert.Contains(Orders.OpenStepsOf(order), step => step.Cause == OpenStepCause.Treads);
            Assert.True(Terrain.TryGetChannel(face, out _));
            var (owner, neighbour) = new FaceChannels(Terrain.Shape).CellsOf(face);
            Assert.Equal(Ground, Terrain.Surface(owner).Units);
            Assert.Equal(Ground, Terrain.Surface(neighbour).Units);
        }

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
