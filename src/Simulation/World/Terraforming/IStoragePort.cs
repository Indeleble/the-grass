using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A stockpile or a storage that the footprint of an order treads on, with the cells that go away with
/// it: all those of a stockpile, and those the storage gives up.</summary>
/// <param name="Cells">Ascending.</param>
public readonly record struct ClearingStore(SiteId Site, ImmutableArray<CellIndex> Cells);

/// <summary>What terraforming asks of the storages of logistics: they are not its own, so it never writes their
/// state (rule 5, storage rule 14).</summary>
public interface IStoragePort
{
    /// <summary>The storages (piles and warehouses, not stockpiles) with a cell in the footprint, by ascending
    /// site.</summary>
    IReadOnlyList<ClearingStore> StoragesOn(IReadOnlyCollection<CellIndex> footprint);

    /// <summary>Whether the storage is under water, with the criterion of rule 14.</summary>
    bool IsWet(SiteId storage);

    /// <summary>Carries all it holds, with its reservations, to the other storages with room, nearest first and
    /// without those that are wet or in the footprint, and lets go of the cells of the footprint. The owner decides
    /// where it fits; what fits nowhere goes to the nearest free cell as a pile, so nothing is lost.</summary>
    void Empty(SiteId storage, IReadOnlyCollection<CellIndex> footprint);
}

/// <summary>Whoever keeps the reservations of what is stored: they follow the amount to its new site.</summary>
public interface IReservationCarrier
{
    /// <summary>Carries an amount that is set aside at <paramref name="source"/> to <paramref name="destination"/>,
    /// and its reservation with it, for the same consumer.</summary>
    void Follow(SiteId source, SiteId destination, LotVariant variant, long quantity);
}
