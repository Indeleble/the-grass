using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The replica of one grid layer: its values by chunk and the version of each chunk.</summary>
public abstract class MirrorLayer
{
    private readonly long[] _versions;

    private protected MirrorLayer(LayerId id, int chunkCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkCount);
        Id = id;
        _versions = new long[chunkCount];
    }

    public LayerId Id { get; }

    public int ChunkCount => _versions.Length;

    internal long VersionOf(int chunkIndex)
    {
        Check(chunkIndex);
        return _versions[chunkIndex];
    }

    internal void Apply(ChunkDeltaSet chunks, in ChunkHeader header)
    {
        Check(header.ChunkIndex);
        Copy(chunks, in header);
        _versions[header.ChunkIndex] = header.Version;
    }

    private protected abstract void Copy(ChunkDeltaSet chunks, in ChunkHeader header);

    private protected void Check(int chunkIndex)
    {
        if ((uint)chunkIndex >= (uint)_versions.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(chunkIndex), chunkIndex, $"Layer {Id.Value} has {_versions.Length} chunks.");
        }
    }
}

public sealed class MirrorLayer<T> : MirrorLayer
    where T : unmanaged
{
    private readonly T[] _values;

    public MirrorLayer(LayerId id, int chunkCount)
        : base(id, chunkCount) => _values = new T[chunkCount * ChunkDeltaSet.ValuesPerChunk];

    public ReadOnlySpan<T> Chunk(int chunkIndex)
    {
        Check(chunkIndex);
        return _values.AsSpan(chunkIndex * ChunkDeltaSet.ValuesPerChunk, ChunkDeltaSet.ValuesPerChunk);
    }

    private protected override void Copy(ChunkDeltaSet chunks, in ChunkHeader header) =>
        chunks.Values<T>(in header)
            .CopyTo(_values.AsSpan(header.ChunkIndex * ChunkDeltaSet.ValuesPerChunk, ChunkDeltaSet.ValuesPerChunk));
}
