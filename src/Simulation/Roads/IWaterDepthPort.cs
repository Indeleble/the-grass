using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The water on a cell, in millimetres.</summary>
public readonly record struct CellDepth(CellIndex Cell, int DepthMm);

/// <summary>What roads read of the water of hydrology to keep the state of its sites. Hydrology keeps the depth;
/// roads never ask for the whole sheet.</summary>
public interface IWaterDepthPort
{
    /// <summary>The cells whose water is deeper than the depth, in ascending cell order.</summary>
    ReadOnlySpan<CellDepth> CellsDeeperThan(int depthMm);

    int DepthMm(CellIndex cell);
}
