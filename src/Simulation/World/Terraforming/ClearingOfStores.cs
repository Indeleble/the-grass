using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

public enum ClearingOutcome
{
    /// <summary>It holds nothing now and its trodden cells are free.</summary>
    Cleared,

    /// <summary>It is under water: nothing leaves it until the water goes (rule 14).</summary>
    UnderWater,

    /// <summary>The others have no room: nothing moved, because nothing is ever lost.</summary>
    NoRoom,
}

/// <summary>What a clearing did, and the edits of the terrain that its handler has to apply: the cells it opens and
/// those of the stockpiles that received something.</summary>
public readonly record struct ClearingResult(ClearingOutcome Outcome, IReadOnlyList<TerrainEdit> Edits);

/// <summary>The clearing segment of an order: it empties the stockpiles and storages that its footprint treads on
/// before the segments that touch them (terraforming, rule 5). The storages are emptied by their owner through the
/// port.</summary>
public sealed class ClearingOfStores(
    Stockpiles stockpiles,
    StockpilePlacement placement,
    IReservationCarrier reservations,
    IStoragePort port) : IStoreSites
{
    /// <summary>The stockpiles, then the storages, that have a cell in the footprint. A stockpile goes away whole,
    /// so all its cells count.</summary>
    public IReadOnlyList<ClearingStore> StoresOn(IReadOnlyCollection<CellIndex> footprint)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        var trodden = footprint.ToHashSet();
        return
        [
            .. stockpiles.Ids
                .Select(id => stockpiles.TryGet(id, out var stockpile) ? stockpile : default)
                .Where(stockpile => stockpile.Cells.Any(trodden.Contains))
                .Select(stockpile => new ClearingStore(stockpile.Site, stockpile.Cells)),
            .. port.StoragesOn(footprint),
        ];
    }

    /// <summary>Empties a store of what the footprint treads on, if it can be done now.</summary>
    /// <param name="orders">Their segments may have something set aside in a stockpile: it follows the content.
    /// </param>
    public ClearingResult Clear(
        SiteId store, IReadOnlyCollection<CellIndex> footprint, IStorageSites storage, WorkOrders orders)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(orders);
        return stockpiles.OfSite(store) is { } id
            ? ClearStockpile(id, footprint, storage, orders)
            : ClearStorage(store, footprint);
    }

    private ClearingResult ClearStorage(SiteId store, IReadOnlyCollection<CellIndex> footprint)
    {
        if (port.IsWet(store))
        {
            return new ClearingResult(ClearingOutcome.UnderWater, []);
        }

        port.Empty(store, footprint);
        return new ClearingResult(ClearingOutcome.Cleared, []);
    }

    private ClearingResult ClearStockpile(
        StockpileId id, IReadOnlyCollection<CellIndex> footprint, IStorageSites storage, WorkOrders orders)
    {
        stockpiles.TryGet(id, out var source);
        if (source.IsWet)
        {
            return new ClearingResult(ClearingOutcome.UnderWater, []);
        }

        var rooms = RoomsOutside(id, footprint);
        if (stockpiles.ContentOf(id) > rooms.Sum(room => room.Free))
        {
            return new ClearingResult(ClearingOutcome.NoRoom, []);
        }

        new SetAsideRelocation(orders, source.Site, rooms).Run(storage);
        foreach (var lot in stockpiles.LotsOf(id).ToArray())
        {
            Carry(source.Site, lot, rooms, storage);
        }

        // Closes the cells of the receivers and opens its own, which are empty now, before it is gone.
        var edits = rooms.Select(room => stockpiles.OccupancyOf(room.Id)).Append(stockpiles.OccupancyOf(id));
        var result = new ClearingResult(ClearingOutcome.Cleared, [.. edits]);
        storage.Retire(source.Site);
        stockpiles.Remove(id);
        return result;
    }

    // The nearest first, without those the footprint treads on, which are about to go as well.
    private List<Room> RoomsOutside(StockpileId source, IReadOnlyCollection<CellIndex> footprint) =>
    [
        .. placement.ReceiversFor(source)
            .Where(id => stockpiles.TryGet(id, out var other) && !other.Cells.Any(footprint.Contains))
            .Select(id => new Room(id, SiteOf(id), stockpiles.Capacity.CubicCentimetres - stockpiles.ContentOf(id))),
    ];

    private SiteId SiteOf(StockpileId id)
    {
        stockpiles.TryGet(id, out var stockpile);
        return stockpile.Site;
    }

    // What is still set aside, which is of no segment, goes with its reservation; the rest is free and just moves.
    private void Carry(SiteId source, Lot lot, List<Room> rooms, IStorageSites storage)
    {
        var setAside = lot.Quantity - storage.FreeAt(source, lot.Variant);
        var left = lot.Quantity;
        for (var at = 0; at < rooms.Count && left > 0; at++)
        {
            var share = Math.Min(left, rooms[at].Free);
            var withReservation = Math.Min(share, setAside);
            if (withReservation > 0)
            {
                reservations.Follow(source, rooms[at].Site, lot.Variant, withReservation);
            }

            if (share > withReservation)
            {
                storage.Move(source, rooms[at].Site, lot.Variant, share - withReservation);
            }

            setAside -= withReservation;
            left -= share;
            rooms[at] = rooms[at] with { Free = rooms[at].Free - share };
        }
    }
}
