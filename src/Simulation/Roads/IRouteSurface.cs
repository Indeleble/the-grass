using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The ground that is walked on, cell by cell, as a step reads it. The walls are the finished walls and the rock
/// faces. Only cells inside the map are asked for.
/// </summary>
public interface IRouteSurface : IWallFaces
{
    /// <summary>What the cell is closed to; only the walking bit matters to a step.</summary>
    CellOccupancy Occupancy(int x, int z);

    /// <summary>The water state of the cell: it stays impassable until the water falls far enough (rule 8).
    /// </summary>
    bool IsWaterImpassable(int x, int z);

    /// <summary>The level of the surface walked on: the road or the deck if there is one, the terrain otherwise.
    /// A section still being built adds nothing to it.</summary>
    int WalkedHeightTenthMm(int x, int z);

    /// <summary>Whether both cells are on one built road, or on two built sections joined by a node.</summary>
    bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ);
}
