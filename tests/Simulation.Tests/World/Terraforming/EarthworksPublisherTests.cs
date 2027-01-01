using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story herramientas-de-trazado 023: orders, walls and stockpiles as one immutable object of the publication.
public sealed class EarthworksPublisherTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const long Node = 7;
    private const long OtherNode = 8;

    private static readonly CellIndex OfFirstRoad = new(10);
    private static readonly CellIndex OfSharedNode = new(11);
    private static readonly CellIndex OfSecondRoad = new(12);
    private static readonly CellIndex OfPlainOrder = new(30);
    private static readonly CellIndex OfFinishedOrder = new(40);
    private static readonly CellIndex OfWall = new(50);
    private static readonly CellIndex Free = new(60);

    private static readonly RoadGroupId FirstRoad = new(1);
    private static readonly RoadGroupId SecondRoad = new(2);
    private static readonly RoadGroupId ThirdRoad = new(3);

    private static readonly RoadNodeCells SharedNode = new(Node, [OfSharedNode]);

    private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
    private readonly StorageSites _sites;
    private readonly WorkOrders _orders = new(new WorkOrderSaveContent(SurplusDoubles.Catalogue, ["silt"], ["stone"]));
    private readonly Stockpiles _stockpiles;
    private readonly List<ClearingStore> _storages = [];
    private readonly PublisherRegistry _registry = new();
    private readonly WorkOrderId _first, _second, _plain, _finished, _walled;
    private readonly SegmentId _wallSegment, _plainSegment;
    private long _step;

    // Two unfinished roads that meet in a node, an order of no road, a finished one and one of a third road with
    // a wall that is not built yet.
    public EarthworksPublisherTests()
    {
        _sites = new StorageSites(_resources);
        _stockpiles = SurplusDoubles.Empty(_resources);
        _registry.Register(new EarthworksPublisher(_orders, _stockpiles, () => [.. _storages]));
        _first = Order(FirstRoad, [OfFirstRoad, OfSharedNode]);
        _orders.JoinNodes(_first, [SharedNode]);
        _second = Order(SecondRoad, [OfSharedNode, OfSecondRoad]);
        _orders.JoinNodes(_second, [SharedNode]);
        _plain = Order(default, [OfPlainOrder]);
        _plainSegment = _orders.Segments.Of(_plain)[0];
        _finished = _orders.Create([], [OfFinishedOrder]);
        var wall = new PlannedWall(
            StepDirection.North,
            0,
            [OfWall],
            [new PlannedSection(OfWall, new Elevation(Ground), new Elevation(Ground + 100)) { LengthMm = 2_000 }]);
        _walled = _orders.Create(
            [new SegmentDefinition(SegmentTask.Wall, new Duration(1))], [OfWall], [wall], ThirdRoad);
        _orders.JoinNodes(_walled, [new RoadNodeCells(OtherNode, [OfWall])]);
        _wallSegment = _orders.Segments.Of(_walled)[0];
    }

    [Fact]
    public void Publish_SharesTheUnfinishedOrdersByAscendingIdWithTheirFootprints()
    {
        var published = Publish();

        Assert.Equal(
            [_first.Value, _second.Value, _plain.Value, _walled.Value],
            published.Orders.Where(order => order.IsUnfinished).Select(order => order.Id));
        Assert.Equal(
            [OfFirstRoad.Value, OfSharedNode.Value],
            published.Orders.Single(order => order.Id == _first.Value).Footprint);
    }

    [Fact]
    public void Publish_SharesTheRoadGroupAndTheTargetLevelsOfTheSegments()
    {
        var published = Publish();

        var second = published.Orders.Single(order => order.Id == _second.Value);
        Assert.Equal(SecondRoad.Value, second.RoadGroup);
        Assert.Equal([Target(OfSharedNode), Target(OfSecondRoad)], second.Targets);
    }

    [Fact]
    public void IsOverlapped_AnswersAsTheStateForEveryCellAndSite()
    {
        var published = Publish();

        Assert.Equal(Answers((cell, site) => _orders.IsOverlapped(cell, site)), Answers(
            (cell, site) => published.IsOverlapped(cell, site)));
    }

    [Fact]
    public void IsOfEarlierSegment_AnswersAsTheStateForEveryCellAndSite()
    {
        var published = Publish();

        Assert.Equal(Answers((cell, site) => _orders.IsOfEarlierSegment(cell, site)), Answers(
            (cell, site) => published.IsOfEarlierSegment(cell, site)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void IsPlannedByRoad_AnswersAsTheStateForEveryCellSiteAndLevel(int offset)
    {
        var published = Publish();

        Assert.Equal(
            Answers((cell, site) => _orders.IsPlannedByRoad(site, Target(cell, offset))),
            Answers((cell, site) => published.IsPlannedByRoad(site, Target(cell, offset))));
    }

    [Fact]
    public void GoesWith_AnswersAsTheStateForEveryOrderCellAndSite()
    {
        var published = Publish();

        foreach (var order in new[] { _first, _second, _plain, _finished, _walled, new WorkOrderId(999) })
        {
            Assert.Equal(
                Answers((cell, site) => _orders.GoesWith(order, cell, site)),
                Answers((cell, site) => published.GoesWith(order, cell, site)));
        }
    }

    // The owner of a standing wall is finished, and its road is still asked for when the wall may lose its support.
    [Fact]
    public void GoesWith_ForTheFinishedOrderOfAStandingWall_AnswersAsTheState()
    {
        BuildTheWall();
        var published = Publish();
        var site = new RoadSite(ThirdRoad);

        Assert.True(_orders.GoesWith(_walled, OfWall, site));
        Assert.True(published.GoesWith(_walled, OfWall, site));
    }

    [Fact]
    public void Publish_TheEndedOrderOfARoad_KeepsItsFootprint()
    {
        BuildTheWall();

        var ended = Publish().Orders.Single(order => order.Id == _walled.Value);

        Assert.False(ended.IsUnfinished);
        Assert.Equal([OfWall.Value], ended.Footprint);
    }

    [Fact]
    public void TheEndedOrderOfARoad_IsInNobodysWayAsInTheState()
    {
        BuildTheWall();
        var stockpile = _stockpiles.Add([OfWall], _sites.Create());
        _stockpiles.MarkPrepared(stockpile);
        long[] cuts = [_stockpiles.Capacity.CubicCentimetres];
        var surplus = SurplusDoubles.Surplus(Terrain(), _orders, _stockpiles, ["silt"], [], Side);

        var published = Publish();

        Assert.False(published.IsOverlapped(OfWall, default));
        Assert.Equal(
            Answers((cell, site) => _orders.IsOverlapped(cell, site)),
            Answers((cell, site) => published.IsOverlapped(cell, site)));
        Assert.Equal(
            Answers((cell, site) => _orders.IsOfEarlierSegment(cell, site)),
            Answers((cell, site) => published.IsOfEarlierSegment(cell, site)));
        Assert.Equal(
            Answers((cell, site) => _orders.IsPlannedByRoad(site, Target(cell))),
            Answers((cell, site) => published.IsPlannedByRoad(site, Target(cell))));
        Assert.Equal(surplus.AutomaticsFor(cuts, [Free]), published.AutomaticsFor(cuts, [Free]));
    }

    [Fact]
    public void Publish_SharesTheStandingWallsInTheOrderOfTheState()
    {
        Assert.Empty(Publish().Walls);
        BuildTheWall();

        var published = Publish();

        Assert.NotEmpty(published.Walls);
        Assert.Equal(StandingWalls.Finished(_orders), published.Walls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("100")]
    [InlineData("201")]
    [InlineData("300 100 200")]
    [InlineData("100 400")]
    public void StoresOn_GivesWhatTheClearingGivesInTheSameOrder(string cells)
    {
        Stockpile(new CellIndex(200), new CellIndex(201));
        Stockpile(new CellIndex(100));
        _storages.Add(new ClearingStore(new SiteId(900), [new CellIndex(300)]));
        _storages.Add(new ClearingStore(new SiteId(901), [new CellIndex(100)]));
        CellIndex[] footprint =
        [
            .. cells.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(cell => new CellIndex(int.Parse(cell, CultureInfo.InvariantCulture))),
        ];
        var clearing = new ClearingOfStores(_stockpiles, Placement(), null!, new Port(_storages));

        var published = Publish();

        Assert.Equal(Described(clearing.StoresOn(footprint)), Described(published.StoresOn(footprint)));
    }

    [Fact]
    public void Publish_SharesTheStockpilesByIdWithTheirCellsAndFreeRoom()
    {
        var id = Stockpile(new CellIndex(100));
        Fill(id, 25);

        var published = Assert.Single(Publish().Stockpiles);

        Assert.Equal(id.Value, published.Id);
        Assert.Equal([new CellIndex(100)], published.Cells);
        Assert.Equal(_stockpiles.Capacity.CubicCentimetres - 25, published.FreeRoomCm3);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("free")]
    [InlineData("partly full")]
    [InlineData("unprepared")]
    [InlineData("wet")]
    [InlineData("under an order")]
    [InlineData("in the footprint")]
    public void AutomaticsFor_GivesWhatTheSurplusOfTheStateGives(string kind)
    {
        var capacity = _stockpiles.Capacity.CubicCentimetres;
        if (kind != "none")
        {
            var cell = kind == "under an order" ? OfPlainOrder : Free;
            var site = _sites.Create();
            var id = _stockpiles.Add([cell], site);
            if (kind != "unprepared")
            {
                _stockpiles.MarkPrepared(id);
            }

            if (kind == "wet")
            {
                _stockpiles.EvaluateWater(id, new Flooded());
            }

            if (kind == "partly full")
            {
                Fill(id, capacity - 10);
            }
        }

        CellIndex[] footprint = kind == "in the footprint" ? [Free] : [new CellIndex(70)];
        long[] cuts = [10, capacity / 2, capacity, (2 * capacity) + 1];
        var surplus = SurplusDoubles.Surplus(Terrain(), _orders, _stockpiles, ["silt"], [], Side);

        var published = Publish();

        Assert.Equal(surplus.AutomaticsFor(cuts, footprint), published.AutomaticsFor(cuts, footprint));
    }

    [Fact]
    public void Publish_WithoutChanges_SharesTheSameReference()
    {
        Stockpile(new CellIndex(100));
        _storages.Add(new ClearingStore(new SiteId(900), [new CellIndex(300)]));
        BuildTheWall();
        var first = Publish();

        Assert.Same(first, Publish());
    }

    [Fact]
    public void Publish_AfterAConfirmedOrder_SharesANewObjectAndThePreviousDoesNotChange()
    {
        var first = Publish();

        var added = Order(default, [Free]);
        var second = Publish();

        Assert.NotSame(first, second);
        Assert.DoesNotContain(first.Orders, order => order.Id == added.Value);
        Assert.Contains(second.Orders, order => order.Id == added.Value);
    }

    [Fact]
    public void Publish_AfterAnOrderAdvancesToFinished_SharesANewObjectAndThePreviousDoesNotChange()
    {
        var first = Publish();

        Finish(_plainSegment);
        Assert.True(_orders.TryMove(_plain, WorkOrderState.Started));
        Assert.True(_orders.TryMove(_plain, WorkOrderState.Finished));
        var second = Publish();

        Assert.True(first.IsOverlapped(OfPlainOrder, default));
        Assert.False(second.IsOverlapped(OfPlainOrder, default));
    }

    [Fact]
    public void Publish_AfterACancelledOrder_SharesANewObjectAndThePreviousDoesNotChange()
    {
        var first = Publish();

        Assert.True(_orders.TryMove(_plain, WorkOrderState.Cancelled));
        var second = Publish();

        Assert.True(first.IsOverlapped(OfPlainOrder, default));
        Assert.False(second.IsOverlapped(OfPlainOrder, default));
    }

    [Fact]
    public void Publish_AfterAChangeOfFootprint_SharesANewObject()
    {
        var first = Publish();

        Assert.True(_orders.SetFootprint(_plain, [Free]));
        var second = Publish();

        Assert.False(first.IsOverlapped(Free, default));
        Assert.True(second.IsOverlapped(Free, default));
    }

    [Fact]
    public void Publish_AfterAClosingSegment_SharesItsTargets()
    {
        Assert.True(_orders.TryMove(_plain, WorkOrderState.Started));
        var first = Publish();

        Assert.True(_orders.TryMove(_plain, WorkOrderState.Closing));
        _orders.AddClosingSegment(_plain, new SegmentDefinition(SegmentTask.Cut, new Duration(1), [Target(Free)]));
        var second = Publish();

        Assert.DoesNotContain(Target(Free), first.Orders.Single(order => order.Id == _plain.Value).Targets);
        Assert.Contains(Target(Free), second.Orders.Single(order => order.Id == _plain.Value).Targets);
    }

    [Fact]
    public void Publish_AfterTheNodesOfAnOrderChange_SharesANewObject()
    {
        var site = new RoadSite(FirstRoad, [new RoadNodeCells(OtherNode, [OfSecondRoad])]);
        var first = Publish();

        _orders.JoinNodes(_second, [new RoadNodeCells(OtherNode, [OfSecondRoad])]);
        var second = Publish();

        Assert.True(first.IsOverlapped(OfSecondRoad, site));
        Assert.False(second.IsOverlapped(OfSecondRoad, site));
    }

    [Fact]
    public void Publish_AfterAWallIsFinished_SharesANewObjectAndThePreviousDoesNotChange()
    {
        var first = Publish();

        Finish(_wallSegment);
        var second = Publish();

        Assert.Empty(first.Walls);
        Assert.Single(second.Walls);
    }

    [Fact]
    public void Publish_AfterANewStockpile_SharesANewObjectAndThePreviousDoesNotChange()
    {
        var first = Publish();

        Stockpile(new CellIndex(100));
        var second = Publish();

        Assert.Empty(first.Stockpiles);
        Assert.Single(second.Stockpiles);
    }

    [Fact]
    public void Publish_AfterAStockpileReceives_SharesItsNewFreeRoom()
    {
        var id = Stockpile(new CellIndex(100));
        var first = Publish();

        Fill(id, 25);
        var second = Publish();

        Assert.Equal(25, Assert.Single(first.Stockpiles).FreeRoomCm3 - Assert.Single(second.Stockpiles).FreeRoomCm3);
    }

    [Fact]
    public void Publish_AfterAStockpileGetsWet_SharesANewObject()
    {
        var id = Stockpile(new CellIndex(100));
        var first = Publish();

        _stockpiles.EvaluateWater(id, new Flooded());
        var second = Publish();

        Assert.False(Assert.Single(first.Stockpiles).IsWet);
        Assert.True(Assert.Single(second.Stockpiles).IsWet);
    }

    [Fact]
    public void Publish_AfterAStockpileIsPrepared_SharesANewObject()
    {
        var id = _stockpiles.Add([new CellIndex(100)], _sites.Create());
        var first = Publish();

        _stockpiles.MarkPrepared(id);
        var second = Publish();

        Assert.False(Assert.Single(first.Stockpiles).IsPrepared);
        Assert.True(Assert.Single(second.Stockpiles).IsPrepared);
    }

    [Fact]
    public void Publish_AfterAStockpileIsRemoved_SharesANewObjectWithoutIt()
    {
        var id = Stockpile(new CellIndex(100));
        var first = Publish();

        _stockpiles.Remove(id);
        var second = Publish();

        Assert.Single(first.Stockpiles);
        Assert.Empty(second.Stockpiles);
    }

    [Fact]
    public void Publish_AfterAStorageChangesItsCells_SharesANewObject()
    {
        _storages.Add(new ClearingStore(new SiteId(900), [new CellIndex(300)]));
        var first = Publish();

        _storages[0] = new ClearingStore(new SiteId(900), [new CellIndex(301)]);
        var second = Publish();

        Assert.Equal([new CellIndex(300)], Assert.Single(first.Storages).Cells);
        Assert.Equal([new CellIndex(301)], Assert.Single(second.Storages).Cells);
    }

    [Fact]
    public void TheHash_IsTheSameWithAndWithoutThePublisher()
    {
        Stockpile(new CellIndex(100));
        BuildTheWall();
        var before = Export();

        var published = Publish();
        Publish();

        Assert.Equal(4, published.Orders.Count(order => order.IsUnfinished) + published.Walls.Length);
        Assert.Equal(before, Export());
    }

    [Fact]
    public void WhatIsPublished_IsNotSaved()
    {
        Assert.False(typeof(ISavableState).IsAssignableFrom(typeof(PublishedEarthworks)));
        Assert.False(typeof(ISavableState).IsAssignableFrom(typeof(EarthworksPublisher)));
    }

    private static TargetCell Target(CellIndex cell, int offset = 0) => new(cell, new Elevation(Ground - 10 + offset));

    // Every cell of interest against no road, each road alone and each road at the shared node.
    private static List<bool> Answers(Func<CellIndex, RoadSite, bool> ask)
    {
        CellIndex[] cells = [OfFirstRoad, OfSharedNode, OfSecondRoad, OfPlainOrder, OfFinishedOrder, OfWall, Free];
        RoadSite[] sites =
        [
            default,
            new(FirstRoad),
            new(FirstRoad, [SharedNode]),
            new(SecondRoad, [SharedNode]),
            new(ThirdRoad),
            new(ThirdRoad, [SharedNode]),
            new(ThirdRoad, [new RoadNodeCells(OtherNode, [OfSharedNode])]),
        ];

        return [.. sites.SelectMany(site => cells.Select(cell => ask(cell, site)))];
    }

    private static string[] Described(IReadOnlyList<ClearingStore> stores) =>
        [.. stores.Select(store => $"{store.Site.Value}:{string.Join(',', store.Cells.Select(cell => cell.Value))}")];

    private static TerrainGrid Terrain()
    {
        var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
        return new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(Side, Side, chunkSideCells: 16),
            SubstrateIds = ["silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[Side * Side],
            BottomSubstrate = new byte[Side * Side],
            BottomTop = surface.Select(level => level - Elevation.UnitsPerMetre).ToArray(),
            Occupancy = new byte[Side * Side],
        });
    }

    private WorkOrderId Order(RoadGroupId group, CellIndex[] cells) => _orders.Create(
        [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [.. cells.Select(cell => Target(cell))])],
        cells,
        default,
        group);

    private void Finish(SegmentId segment)
    {
        Assert.True(_orders.TryMove(segment, SegmentState.InProgress));
        Assert.True(_orders.TryMove(segment, SegmentState.Finished));
    }

    private void BuildTheWall()
    {
        Finish(_wallSegment);
        Assert.True(_orders.TryMove(_walled, WorkOrderState.Started));
        Assert.True(_orders.TryMove(_walled, WorkOrderState.Finished));
    }

    private StockpileId Stockpile(params CellIndex[] cells)
    {
        var id = _stockpiles.Add([.. cells], _sites.Create());
        _stockpiles.MarkPrepared(id);
        return id;
    }

    private void Fill(StockpileId id, long quantity)
    {
        Assert.True(_stockpiles.TryGet(id, out var stockpile));
        _sites.Enter(stockpile.Site, Lot.Create(SurplusDoubles.Catalogue, "stone", quantity));
    }

    private StockpilePlacement Placement() => new(Terrain(), new NoObstacles(), _orders, _stockpiles);

    private byte[] Export()
    {
        var writer = new CanonicalWriter();
        _stockpiles.WriteState(writer);
        _orders.WriteState(writer);

        return writer.WrittenBytes.ToArray();
    }

    private PublishedEarthworks Publish()
    {
        var context = default(StepContext) with { Step = ++_step };
        _registry.Publish(in context);
        Assert.True(_registry.View.TryTakeNext(out var publication));
        var published = Assert.Single(publication.Shared<PublishedEarthworks>().ToArray());
        _registry.View.Release(publication);

        return published;
    }

    private sealed class Flooded : IStockpileWater
    {
        public int DepthMm(CellIndex cell) => 300;
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class Port(List<ClearingStore> stores) : IStoragePort
    {
        public IReadOnlyList<ClearingStore> StoragesOn(IReadOnlyCollection<CellIndex> footprint) =>
            [.. stores.Where(store => store.Cells.Any(footprint.Contains)).OrderBy(store => store.Site)];

        public bool IsWet(SiteId storage) => false;

        public void Empty(SiteId storage, IReadOnlyCollection<CellIndex> footprint) =>
            throw new NotSupportedException();
    }
}
