using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Sums up the water of each chunk at the end of a step (ADR-0001 D5).</summary>
public sealed class WaterChunkSummarizer
{
    private readonly GridShape _shape;
    private readonly long[] _bed;
    private readonly DitchCells? _ditches;

    // The summary of each chunk when it was left out; only the entries of the chunks left out are read.
    private readonly ChunkWater[] _still;

    // What Summarize hands back, the same array every step (m2 of the review r354).
    private readonly ChunkWater[] _chunks;

    /// <param name="shape">The grid of the solver.</param>
    /// <param name="bed">The effective bed of every cell in water units of depth; the solver edits it.</param>
    /// <param name="ditches">The ditches of the solver; null without them.</param>
    internal WaterChunkSummarizer(GridShape shape, long[] bed, DitchCells? ditches = null)
    {
        _shape = shape;
        _bed = bed;
        _ditches = ditches;
        _still = new ChunkWater[shape.ChunkCount];
        _chunks = new ChunkWater[shape.ChunkCount];
    }

    /// <summary>
    /// The summary of every chunk of a state, as the twin makes it when a step ends: a GPU solver summarizes its
    /// exported state with this, so that both read the same. It reads no ditches, so no depth in them.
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
            chunks[chunk] = Of(state.Shape, bedUnits, ditches: null, chunk, state);
        }

        return chunks;
    }

    /// <summary>
    /// Keeps the summary of a chunk that is not computed: when it stops being so, and after each soil substep, which
    /// changes the water of every chunk (hidrología 032a). An input computes it again.
    /// </summary>
    internal void Still(int chunk, WaterState state) => _still[chunk] = Of(_shape, _bed, _ditches, chunk, state);

    /// <summary>
    /// The chunks left out read as they were left; a dry one reads as an empty summary. The array is the summarizer's
    /// own, filled again by the next call: whoever keeps it copies it, as <see cref="WaterChunkSummary"/> does.
    /// </summary>
    internal ChunkWater[] Summarize(ActiveChunks active, WaterState state)
    {
        Array.Copy(_still, _chunks, _chunks.Length);
        for (var i = 0; i < active.Count; i++)
        {
            _chunks[active[i]] = Of(_shape, _bed, _ditches, active[i], state);
        }

        return _chunks;
    }

    // The cells walked here rather than through a delegate, which would be a closure per chunk and step (m2 of r354).
    private static ChunkWater Of(GridShape shape, long[] bed, DitchCells? ditches, int chunk, WaterState state)
    {
        var summary = default(ChunkWater);
        var side = shape.ChunkSideCells;
        var first = shape.FirstCellOf(chunk);
        for (var row = 0; row < side; row++)
        {
            var start = first + (row * shape.WidthCells);
            for (var cell = start; cell < start + side; cell++)
            {
                var water = state.WaterAt(new CellIndex(cell));
                if (water > 0)
                {
                    summary = With(summary, bed[cell], water);
                    if (ditches is not null && ditches.TryGet(new CellIndex(cell), out var ditch))
                    {
                        summary = WithDitch(summary, bed[cell], water, ditch);
                    }
                }
            }
        }

        return summary;
    }

    // Over the floor of the ditch, whatever stands over the cell included (ADR-0020 D4).
    private static ChunkWater WithDitch(ChunkWater chunk, long bed, int water, in DitchCell ditch)
    {
        var depth = RoundedUp(DitchLevel.Surface(bed, water, ditch) - ditch.Floor);

        return chunk with
        {
            MaxChannelDepthTenthsOfMillimetre = Math.Max(chunk.MaxChannelDepthTenthsOfMillimetre, depth),
        };
    }

    // Depths round up, so that a film never reads as dry.
    private static int RoundedUp(long units)
    {
        const long unitsPerElevationUnit = WaterKernelCoefficients.UnitsPerElevationUnit;

        return (int)((units + unitsPerElevationUnit - 1) / unitsPerElevationUnit);
    }

    private static ChunkWater With(ChunkWater chunk, long bed, int water)
    {
        const long unitsPerElevationUnit = WaterKernelCoefficients.UnitsPerElevationUnit;
        var depth = RoundedUp(water);
        var surface = new Elevation((int)(bed / unitsPerElevationUnit) + depth);
        var highest = chunk.WetCells == 0 || surface.Units > chunk.MaxSurface.Units ? surface : chunk.MaxSurface;

        return chunk with
        {
            MaxDepthTenthsOfMillimetre = Math.Max(chunk.MaxDepthTenthsOfMillimetre, depth),
            VolumeUnits = chunk.VolumeUnits + water,
            WetCells = chunk.WetCells + 1,
            MaxSurface = highest,
        };
    }
}
