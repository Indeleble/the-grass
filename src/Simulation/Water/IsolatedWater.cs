using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The visible water that does not reach the river.</summary>
/// <param name="Bodies">How many bodies of water there are, each of cells that share a side.</param>
/// <param name="Units">Their water, in units of 0.1 L.</param>
/// <param name="LargestCell">The first cell of the body with most water; meaningless without bodies.</param>
/// <param name="LargestUnits">The water of that body.</param>
public readonly record struct IsolatedWaterFound(int Bodies, int Cells, long Units, GridCell LargestCell, long LargestUnits);

/// <summary>
/// Looks in a sheet for the visible water that no way through visible water joins with where the river enters or
/// leaves the map (story montaje 047). It keeps its buffers, so it is for one thread at a time.
/// </summary>
/// <param name="river">The cells where the river enters and leaves.</param>
/// <param name="visibleUnits">The least water of a cell that is seen as water.</param>
public sealed class IsolatedWater(GridShape shape, IReadOnlyList<CellIndex> river, int visibleUnits)
{
    public IsolatedWaterFound In(WaterSheet sheet) =>
        throw new NotImplementedException($"{shape} {river.Count} {visibleUnits} {sheet.Step}");
}
