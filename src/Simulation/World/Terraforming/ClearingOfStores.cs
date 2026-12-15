using System;
using System.Collections.Generic;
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

/// <summary>The clearing segment of an order: it empties the stockpiles and storages that its footprint treads on
/// before the segments that touch them (terraforming, rule 5).</summary>
public sealed class ClearingOfStores(
    Stockpiles stockpiles,
    StockpilePlacement placement,
    IStorageSites storage,
    ITerrainEditor editor,
    IReservationCarrier reservations,
    IStoragePort port)
{
    /// <summary>The stockpiles, then the storages, that have a cell in the footprint.</summary>
    public IReadOnlyList<ClearingStore> StoresOn(IReadOnlyCollection<CellIndex> footprint)
    {
        _ = (stockpiles, placement, storage, editor, reservations, port);
        throw new NotImplementedException();
    }

    public ClearingOutcome Clear(SiteId store, IReadOnlyCollection<CellIndex> footprint) =>
        throw new NotImplementedException();
}
