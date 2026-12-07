using System;

namespace TheGrass.Simulation.Indexing;

public sealed class ChunkIndex<TId>
    where TId : unmanaged, IComparable<TId>, IEquatable<TId>
{
    public ChunkIndex(int chunksX, int chunksZ, int chunkSideMm) => throw new NotImplementedException();

    public void Add(int chunk, TId id) => throw new NotImplementedException();

    public void Remove(int chunk, TId id) => throw new NotImplementedException();

    public void Move(int fromChunk, int toChunk, TId id) => throw new NotImplementedException();

    public ReadOnlySpan<TId> InChunk(int chunk) => throw new NotImplementedException();

    public int CountIn(int chunk) => throw new NotImplementedException();
}
