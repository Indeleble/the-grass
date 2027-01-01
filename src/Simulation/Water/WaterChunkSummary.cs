using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The water of one chunk at the end of a step.</summary>
/// <param name="MaxDepthTenthsOfMillimetre">The deepest sheet of the chunk.</param>
/// <param name="VolumeUnits">The water of the chunk, in units of 0.1 L.</param>
/// <param name="WetCells">Cells with water.</param>
/// <param name="MaxSurface">The highest water surface; meaningful only with wet cells.</param>
/// <param name="MaxChannelDepthTenthsOfMillimetre">
/// The deepest water over the floor of a ditch of the chunk (ADR-0020 D4); 0 without ditches.
/// </param>
public readonly record struct ChunkWater(
    int MaxDepthTenthsOfMillimetre,
    long VolumeUnits,
    int WetCells,
    Elevation MaxSurface,
    int MaxChannelDepthTenthsOfMillimetre = 0);

/// <summary>What the simulation reads back after every step, chunk by chunk (ADR-0001 D5).</summary>
public sealed class WaterChunkSummary
{
    private readonly ChunkWater[] _chunks;

    public WaterChunkSummary(long step, IReadOnlyList<ChunkWater> chunks)
    {
        ArgumentNullException.ThrowIfNull(chunks);

        Step = step;
        _chunks = chunks.ToArray();
    }

    public long Step { get; }

    /// <summary>The units served to each withdrawal of the step, in the order of the input.</summary>
    public IReadOnlyList<int> ServedWithdrawals { get; init; } = [];

    /// <summary>The units served to each transfer of the step, in the order of the input.</summary>
    public IReadOnlyList<int> ServedTransfers { get; init; } = [];

    /// <summary>River water that entered the map during the step, in units of 0.1 L.</summary>
    public long RiverInflowUnits { get; init; }

    /// <summary>Water that left the map through the outlets during the step, in units of 0.1 L.</summary>
    public long OutflowUnits { get; init; }

    public int ChunkCount => _chunks.Length;

    public ChunkWater At(TerrainChunk chunk)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk.Value, _chunks.Length, nameof(chunk));

        return _chunks[chunk.Value];
    }
}
