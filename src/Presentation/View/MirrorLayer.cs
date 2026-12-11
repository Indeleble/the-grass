using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The replica of one grid layer: its values by chunk and the version of each chunk.</summary>
public abstract class MirrorLayer
{
    private protected MirrorLayer(LayerId id, int chunkCount)
    {
        Id = id;
        ChunkCount = chunkCount;
    }

    public LayerId Id { get; }

    public int ChunkCount { get; }
}

public sealed class MirrorLayer<T> : MirrorLayer
    where T : unmanaged
{
    public MirrorLayer(LayerId id, int chunkCount)
        : base(id, chunkCount)
    {
    }

    public ReadOnlySpan<T> Chunk(int chunkIndex) => throw new NotImplementedException();
}
