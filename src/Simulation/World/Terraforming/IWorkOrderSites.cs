using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the validation reads of the orders in being: who holds a cell, what a road shares with another
/// and the walls already standing. The state answers it from its orders; a capture answers it from what it has
/// published (ADR-0016, D8: the same evaluator over both).</summary>
internal interface IWorkOrderSites
{
    /// <summary>Whether an unfinished order that does not go together with the site holds the cell.</summary>
    bool IsOverlapped(CellIndex cell, in RoadSite site);

    /// <summary>Whether an unfinished order that goes with the site already holds the cell, which is then its
    /// own to change.</summary>
    bool IsOfEarlierSegment(CellIndex cell, in RoadSite site);

    /// <summary>Whether an unfinished order that goes with the site already takes the cell to that level.
    /// </summary>
    bool IsPlannedByRoad(in RoadSite site, in TargetCell planned);

    /// <summary>Whether what the order has in a cell does not get in the way of the site.</summary>
    bool GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site);

    /// <summary>The sections of walls whose segment is finished.</summary>
    IEnumerable<StandingWall> FinishedWalls();
}

/// <summary>The stockpiles and storages the footprint of an order treads on, which its first segments empty
/// (terraforming, rule 5).</summary>
public interface IStoreSites
{
    /// <summary>The stockpiles, then the storages, that have a cell in the footprint.</summary>
    IReadOnlyList<ClearingStore> StoresOn(IReadOnlyCollection<CellIndex> footprint);
}
