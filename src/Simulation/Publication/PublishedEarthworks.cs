using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Publication;

/// <summary>A work order as published: an unfinished one, or one of a road, whose nodes and footprint are still
/// asked for after it has ended.</summary>
public sealed class PublishedWorkOrder
{
    internal PublishedWorkOrder(
        WorkOrderId id,
        bool isUnfinished,
        WorkOrders.RoadTie road,
        ImmutableArray<int> footprint,
        ImmutableArray<SegmentId> segments,
        ImmutableArray<TargetCell> targets)
    {
        (Id, IsUnfinished, Road) = (id.Value, isUnfinished, road);
        (Footprint, Segments, Targets) = (footprint, segments, targets);
    }

    public long Id { get; }

    public bool IsUnfinished { get; }

    /// <summary>The road the order is of; 0 if none.</summary>
    public long RoadGroup => Road.Group;

    /// <summary>Its cells, ascending. Those of an order that has ended are in nobody's way: only its road still
    /// has them.</summary>
    public ImmutableArray<int> Footprint { get; }

    /// <summary>The cells of all its segments with the level each one ends at, segment by segment; empty once it
    /// has ended.</summary>
    public ImmutableArray<TargetCell> Targets { get; }

    internal WorkOrders.RoadTie Road { get; }

    // The cells of a segment never change, so the same ids are the same targets.
    internal ImmutableArray<SegmentId> Segments { get; }
}

/// <summary>What one order has dug, as published.</summary>
/// <param name="Order">Ascending with the time of confirmation.</param>
/// <param name="Shapes">As drawn; empty if the order was given none, as that of a road.</param>
/// <param name="Cells">Those of its finished cuts, closing ones apart; ascending.</param>
public sealed record PublishedExcavation(
    long Order, ImmutableArray<ExcavationShape> Shapes, ImmutableArray<CellIndex> Cells)
{
    /// <summary>Those of its finished fills, closing ones too; ascending.</summary>
    public ImmutableArray<CellIndex> Filled { get; init; } = [];
}

/// <param name="Cells">Ascending.</param>
/// <param name="FreeRoomCm3">Its capacity less everything it holds, set aside or not.</param>
public readonly record struct PublishedStockpile(
    long Id, long Site, ImmutableArray<CellIndex> Cells, bool IsPrepared, bool IsWet, long FreeRoomCm3);

/// <summary>
/// The work orders, standing walls, stockpiles and storages of one step, shared by reference (ADR-0010, note of
/// 2026-12-02) as a single object: an order is priced reading all of them from the same step.
/// </summary>
public sealed class PublishedEarthworks : SharedSnapshot, ISurplusForecast
{
    // In the order of Orders, so that an id is found by binary search.
    private readonly long[] _orderIds;

    internal PublishedEarthworks(
        ImmutableArray<PublishedWorkOrder> orders,
        ImmutableArray<StandingWall> walls,
        ImmutableArray<PublishedStockpile> stockpiles,
        ImmutableArray<ClearingStore> storages,
        long stockpileCapacityCm3)
    {
        (Orders, Walls, Stockpiles, Storages) = (orders, walls, stockpiles, storages);
        StockpileCapacityCm3 = stockpileCapacityCm3;
        _orderIds = [.. orders.Select(order => order.Id)];
    }

    /// <summary>By ascending id.</summary>
    public ImmutableArray<PublishedWorkOrder> Orders { get; }

    /// <summary>The finished sections, in the order the state gives them.</summary>
    public ImmutableArray<StandingWall> Walls { get; }

    /// <summary>By ascending id.</summary>
    public ImmutableArray<PublishedStockpile> Stockpiles { get; }

    /// <summary>The piles and warehouses, by ascending site.</summary>
    public ImmutableArray<ClearingStore> Storages { get; }

    public long StockpileCapacityCm3 { get; }

    /// <summary>What has been dug with a shape, order by order by ascending id; ended orders stay. An order
    /// cancelled without having dug is not here, so entries may also leave from the middle. A shape holds in a cell
    /// that is still at its bottom, unless the cells of a later entry have it: then only the shapes from the last
    /// entry that has the cell onwards hold. It also holds where the ground is below its bottom and another shape
    /// holds, if an entry no later than its own cut the cell that far down and no entry from that one onwards has
    /// filled it.</summary>
    public ImmutableArray<PublishedExcavation> Excavations { get; init; } = [];

    /// <summary>The stockpiles, then the storages, that have a cell in the footprint.</summary>
    public IReadOnlyList<ClearingStore> StoresOn(IReadOnlyCollection<CellIndex> footprint)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        var trodden = footprint.ToHashSet();
        return
        [
            .. Stockpiles.Where(stockpile => stockpile.Cells.Any(trodden.Contains))
                .Select(stockpile => new ClearingStore(new(stockpile.Site), stockpile.Cells)),
            .. Storages.Where(storage => storage.Cells.Any(trodden.Contains)),
        ];
    }

    public IReadOnlyList<int> AutomaticsFor(IReadOnlyList<long> cuts, IReadOnlyList<CellIndex> footprint)
    {
        ArgumentNullException.ThrowIfNull(cuts);
        ArgumentNullException.ThrowIfNull(footprint);
        var trodden = footprint.ToHashSet();
        var free = Stockpiles
            .Where(stockpile => stockpile is { IsPrepared: true, IsWet: false }
                && !stockpile.Cells.Any(cell => trodden.Contains(cell) || IsUnderAWorkOrder(cell)))
            .Sum(stockpile => stockpile.FreeRoomCm3);

        return StockpileSurplus.AutomaticsFor(cuts, free, StockpileCapacityCm3);
    }

    internal bool IsOverlapped(CellIndex cell, in RoadSite site)
    {
        foreach (var order in Orders)
        {
            if (Holds(order, cell) && !order.Road.GoesWith(cell, site))
            {
                return true;
            }
        }

        return false;
    }

    internal bool IsOfEarlierSegment(CellIndex cell, in RoadSite site)
    {
        foreach (var order in Orders)
        {
            if (Holds(order, cell) && order.Road.GoesWith(cell, site))
            {
                return true;
            }
        }

        return false;
    }

    internal bool IsPlannedByRoad(in RoadSite site, in TargetCell planned)
    {
        foreach (var order in Orders)
        {
            if (Holds(order, planned.Cell)
                && order.Road.GoesWith(planned.Cell, site)
                && order.Targets.Contains(planned))
            {
                return true;
            }
        }

        return false;
    }

    internal bool GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site)
    {
        return OrderOf(order.Value)?.Road.GoesWith(cell, site) == true;
    }

    /// <summary>The order with that id; null if it is not published.</summary>
    internal PublishedWorkOrder? OrderOf(long id)
    {
        var row = Array.BinarySearch(_orderIds, id);

        return row >= 0 ? Orders[row] : null;
    }

    // One that has ended keeps its footprint, but it holds no cell any more.
    private static bool Holds(PublishedWorkOrder order, CellIndex cell) =>
        order.IsUnfinished && order.Footprint.BinarySearch(cell.Value) >= 0;

    private bool IsUnderAWorkOrder(CellIndex cell) => Orders.Any(order => Holds(order, cell));
}
