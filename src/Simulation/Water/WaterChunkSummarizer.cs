using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Sums up the water of each chunk at the end of a step (ADR-0001 D5).</summary>
/// <param name="shape">The grid of the solver.</param>
/// <param name="bed">The effective bed of every cell in water units of depth; the solver edits it.</param>
/// <param name="unitsPerElevationUnit">Water units of depth in one unit of elevation.</param>
internal sealed class WaterChunkSummarizer(GridShape shape, long[] bed, long unitsPerElevationUnit)
{
    /// <summary>The chunks left out are dry, which is what an empty summary says.</summary>
    public ChunkWater[] Summarize(ActiveChunks active, WaterState state)
    {
        var chunks = new ChunkWater[shape.ChunkCount];
        for (var i = 0; i < active.Count; i++)
        {
            var chunk = active[i];
            shape.ForEachCellOf(chunk, cell =>
            {
                var water = state.WaterAt(new CellIndex(cell));
                if (water > 0)
                {
                    chunks[chunk] = With(chunks[chunk], cell, water);
                }
            });
        }

        return chunks;
    }

    // Depths round up, so that a film never reads as dry.
    private ChunkWater With(ChunkWater chunk, int cell, int water)
    {
        var depth = (int)((water + unitsPerElevationUnit - 1) / unitsPerElevationUnit);
        var surface = new Elevation((int)(bed[cell] / unitsPerElevationUnit) + depth);
        var highest = chunk.WetCells == 0 || surface.Units > chunk.MaxSurface.Units ? surface : chunk.MaxSurface;

        return new ChunkWater(
            Math.Max(chunk.MaxDepthTenthsOfMillimetre, depth),
            chunk.VolumeUnits + water,
            chunk.WetCells + 1,
            highest);
    }
}
