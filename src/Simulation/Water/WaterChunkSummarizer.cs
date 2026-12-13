using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Sums up the water of each chunk at the end of a step (ADR-0001 D5).</summary>
public sealed class WaterChunkSummarizer
{
    private readonly GridShape _shape;
    private readonly long[] _bed;

    // The summary of each chunk when it was left out; only the entries of the chunks left out are read.
    private readonly ChunkWater[] _still;

    /// <param name="shape">The grid of the solver.</param>
    /// <param name="bed">The effective bed of every cell in water units of depth; the solver edits it.</param>
    internal WaterChunkSummarizer(GridShape shape, long[] bed)
    {
        _shape = shape;
        _bed = bed;
        _still = new ChunkWater[shape.ChunkCount];
    }

    /// <summary>
    /// The summary of every chunk of a state, as the twin makes it when a step ends: a GPU solver summarizes its
    /// exported state with this, so that both read the same.
    /// </summary>
    /// <param name="state">The water.</param>
    /// <param name="bedUnits">
    /// The effective bed of every cell in water units of depth: its elevation times
    /// <see cref="WaterKernelCoefficients.UnitsPerElevationUnit"/>.
    /// </param>
    /// <exception cref="ArgumentException">A bed that is not the length of the map.</exception>
    public static ChunkWater[] Summarize(WaterState state, long[] bedUnits)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bedUnits);
        if (bedUnits.Length != state.Shape.CellCount)
        {
            throw new ArgumentException("The bed is not the length of the map.", nameof(bedUnits));
        }

        var chunks = new ChunkWater[state.Shape.ChunkCount];
        for (var chunk = 0; chunk < chunks.Length; chunk++)
        {
            chunks[chunk] = Of(state.Shape, bedUnits, chunk, state);
        }

        return chunks;
    }

    /// <summary>
    /// Keeps the summary of a chunk that stops being computed: only an input changes its water, and an input
    /// computes it again. Infiltration and evaporation will change it too (hidrología 018, 020, 032).
    /// </summary>
    internal void Still(int chunk, WaterState state) => _still[chunk] = Of(_shape, _bed, chunk, state);

    /// <summary>The chunks left out read as they were left; a dry one reads as an empty summary.</summary>
    internal ChunkWater[] Summarize(ActiveChunks active, WaterState state)
    {
        var chunks = (ChunkWater[])_still.Clone();
        for (var i = 0; i < active.Count; i++)
        {
            chunks[active[i]] = Of(_shape, _bed, active[i], state);
        }

        return chunks;
    }

    private static ChunkWater Of(GridShape shape, long[] bed, int chunk, WaterState state)
    {
        var summary = default(ChunkWater);
        shape.ForEachCellOf(chunk, cell =>
        {
            var water = state.WaterAt(new CellIndex(cell));
            if (water > 0)
            {
                summary = With(summary, bed[cell], water);
            }
        });

        return summary;
    }

    // Depths round up, so that a film never reads as dry.
    private static ChunkWater With(ChunkWater chunk, long bed, int water)
    {
        const long unitsPerElevationUnit = WaterKernelCoefficients.UnitsPerElevationUnit;
        var depth = (int)((water + unitsPerElevationUnit - 1) / unitsPerElevationUnit);
        var surface = new Elevation((int)(bed / unitsPerElevationUnit) + depth);
        var highest = chunk.WetCells == 0 || surface.Units > chunk.MaxSurface.Units ? surface : chunk.MaxSurface;

        return new ChunkWater(
            Math.Max(chunk.MaxDepthTenthsOfMillimetre, depth),
            chunk.VolumeUnits + water,
            chunk.WetCells + 1,
            highest);
    }
}
