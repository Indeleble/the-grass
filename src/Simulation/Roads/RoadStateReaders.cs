using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>What a roads plan is priced against when it is read from the state (ADR-0016 D8).</summary>
public sealed class RoadStateReaders(
    IRoadNetworkReader roads, ITerrainReader terrain, IRoadEarthworksReader earthworks,
    IRoadObstacleReader? obstacles = null) : IWorldReaders
{
    public IRoadObstacleReader? Obstacles => obstacles is null ? null : null;

    public IRoadNetworkReader Roads => roads;

    public ITerrainReader Terrain => terrain;

    public IRoadEarthworksReader Earthworks => earthworks;
}
