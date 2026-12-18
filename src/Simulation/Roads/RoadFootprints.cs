using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The roads as terraforming reads them: the sections that have an order, over the network.</summary>
public sealed class RoadFootprints(RoadNetwork network, IRoadWorkOrderReader orders, ITerrainReader terrain)
    : IRoadFootprintReader
{
    public RoadNetwork Network { get; } = network;

    public IRoadWorkOrderReader Orders { get; } = orders;

    public ITerrainReader Terrain { get; } = terrain;

    public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => throw new NotImplementedException();
}
