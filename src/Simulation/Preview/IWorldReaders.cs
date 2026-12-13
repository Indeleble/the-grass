using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>
/// Everything a plan evaluator may read of the world (ADR-0016 D8). Each owner of a plan type adds here the
/// reading interfaces its rules need, so that the readers of the state and those of a capture offer the same.
/// </summary>
public interface IWorldReaders
{
    IRoadNetworkReader Roads { get; }

    ITerrainReader Terrain { get; }
}
