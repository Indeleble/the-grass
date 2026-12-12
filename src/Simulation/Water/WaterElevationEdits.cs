using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The elevation edits of a step, out of the cells the terrain grid published (agua-nucleo §8).</summary>
public static class WaterElevationEdits
{
    public static IReadOnlyList<BedElevationEdit> From(ITerrainReader terrain, ReadOnlySpan<CellIndex> changedCells) =>
        throw new NotImplementedException();
}
