using System.Collections.Generic;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The orders in being and the standing walls of a capture, read from what the step published. A capture
/// does not demolish walls: that needs the orders of the state, so the validation over it never asks.</summary>
internal sealed class CaptureWorkOrderSites(PublishedEarthworks earthworks) : IWorkOrderSites
{
    public bool IsOverlapped(CellIndex cell, in RoadSite site) => earthworks.IsOverlapped(cell, site);

    public bool IsOfEarlierSegment(CellIndex cell, in RoadSite site) => earthworks.IsOfEarlierSegment(cell, site);

    public bool IsPlannedByRoad(in RoadSite site, in TargetCell planned) => earthworks.IsPlannedByRoad(site, planned);

    public bool GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site) =>
        earthworks.GoesWith(order, cell, site);

    public IEnumerable<StandingWall> FinishedWalls() => earthworks.Walls;
}
