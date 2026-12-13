using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Sums up the water of each chunk at the end of a step (ADR-0001 D5).</summary>
/// <param name="shape">The grid of the solver.</param>
/// <param name="bed">The effective bed of every cell in water units of depth; the solver edits it.</param>
/// <param name="unitsPerElevationUnit">Water units of depth in one unit of elevation.</param>
public sealed class WaterChunkSummarizer(GridShape shape, long[] bed, long unitsPerElevationUnit)
{
    // The summary of each chunk when it was left out; only the entries of the chunks left out are read.
    private readonly ChunkWater[] _still = new ChunkWater[shape.ChunkCount];

    /// <summary>
    /// Keeps the summary of a chunk that stops being computed: only an input changes its water, and an input
    /// computes it again. Infiltration and evaporation will change it too (hidrología 018, 020, 032).
    /// </summary>
    internal void Still(int chunk, WaterState state) => _still[chunk] = Of(chunk, state);

    /// <summary>The chunks left out read as they were left; a dry one reads as an empty summary.</summary>
    internal ChunkWater[] Summarize(ActiveChunks active, WaterState state)
    {
        var chunks = (ChunkWater[])_still.Clone();
        for (var i = 0; i < active.Count; i++)
        {
            chunks[active[i]] = Of(active[i], state);
        }

        return chunks;
    }

    public static ChunkWater[] Summarize(WaterState state, long[] bedUnits) =>
        throw new NotImplementedException();

    private ChunkWater Of(int chunk, WaterState state)
    {
        var summary = default(ChunkWater);
        shape.ForEachCellOf(chunk, cell =>
        {
            var water = state.WaterAt(new CellIndex(cell));
            if (water > 0)
            {
                summary = With(summary, cell, water);
            }
        });

        return summary;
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
