using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The elevation edits of a step, out of the cells the terrain grid published (agua-nucleo §8).</summary>
public static class WaterElevationEdits
{
    /// <summary>One edit per changed cell with its effective bed, by cell, whatever the order of arrival.</summary>
    public static IReadOnlyList<BedElevationEdit> From(ITerrainReader terrain, ReadOnlySpan<CellIndex> changedCells)
    {
        ArgumentNullException.ThrowIfNull(terrain);

        var cells = changedCells.ToArray();
        Array.Sort(cells, (first, second) => first.Value.CompareTo(second.Value));

        var edits = new List<BedElevationEdit>(cells.Length);
        for (var i = 0; i < cells.Length; i++)
        {
            if (i == 0 || cells[i] != cells[i - 1])
            {
                edits.Add(new BedElevationEdit(cells[i], terrain.Effective(cells[i])));
            }
        }

        return edits;
    }
}
