using System;

namespace TheGrass.Simulation.Publication;

/// <summary>Stable number of a replicated grid layer.</summary>
public readonly record struct LayerId(int Value);

/// <summary>One dirty chunk of one layer.</summary>
/// <param name="Version">Step of its last edit (ADR-0008 D7).</param>
public readonly record struct ChunkHeader(LayerId Layer, int ChunkIndex, long Version);

/// <summary>The dirty chunks of a publication with their full contents (ADR-0010 D4, shape C).</summary>
public sealed class ChunkDeltaSet
{
    /// <summary>16 x 16 cells, the chunk common to every layer (ADR-0008 D5).</summary>
    public const int ValuesPerChunk = 256;

    public ReadOnlySpan<ChunkHeader> Headers => throw new NotImplementedException();

    public ReadOnlySpan<T> Values<T>(in ChunkHeader header)
        where T : unmanaged => throw new NotImplementedException();
}
