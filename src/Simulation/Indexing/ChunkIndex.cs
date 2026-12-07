using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Indexing;

/// <summary>
/// Derived index from a chunk to the ids of the entities in it, ascending (ADR-0015, D1). It knows
/// neither the tables nor the grid: whoever owns a position calls <see cref="Add"/>,
/// <see cref="Remove"/> and <see cref="Move"/>, and rebuilds it on load by adding every entity again.
/// It is not state: it is neither hashed nor saved.
/// </summary>
/// <remarks>
/// Chunks are numbered by rows, <c>z * ChunksX + x</c> (ADR-0008, D1). A span is only valid until the
/// next change of the index.
/// </remarks>
public sealed class ChunkIndex<TId>
    where TId : unmanaged, IComparable<TId>, IEquatable<TId>
{
    // A chunk gets its list with its first entity: most of a large map never holds one.
    private readonly List<TId>?[] _chunks;

    // Only ever looked up, to refuse an id that is already in some chunk.
    private readonly HashSet<TId> _indexed = [];

    public ChunkIndex(int chunksX, int chunksZ, int chunkSideMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunksX);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunksZ);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSideMm);

        ChunksX = chunksX;
        ChunksZ = chunksZ;
        ChunkSideMm = chunkSideMm;
        _chunks = new List<TId>?[checked(chunksX * chunksZ)];
    }

    public int ChunksX { get; }

    public int ChunksZ { get; }

    public int ChunkSideMm { get; }

    public void Add(int chunk, TId id)
    {
        ThrowIfOutOfRange(chunk);
        if (!_indexed.Add(id))
        {
            throw new InvalidOperationException($"{id} is already in the index.");
        }

        Insert(chunk, id);
    }

    public void Remove(int chunk, TId id)
    {
        var position = PositionOf(chunk, id);

        _chunks[chunk]!.RemoveAt(position);
        _indexed.Remove(id);
    }

    public void Move(int fromChunk, int toChunk, TId id)
    {
        ThrowIfOutOfRange(toChunk);
        var position = PositionOf(fromChunk, id);
        if (fromChunk == toChunk)
        {
            return;
        }

        _chunks[fromChunk]!.RemoveAt(position);
        Insert(toChunk, id);
    }

    public ReadOnlySpan<TId> InChunk(int chunk)
    {
        ThrowIfOutOfRange(chunk);
        return CollectionsMarshal.AsSpan(_chunks[chunk]);
    }

    public int CountIn(int chunk) => InChunk(chunk).Length;

    private void Insert(int chunk, TId id)
    {
        var ids = _chunks[chunk] ??= [];
        ids.Insert(~CollectionsMarshal.AsSpan(ids).BinarySearch(id), id);
    }

    private int PositionOf(int chunk, TId id)
    {
        var position = InChunk(chunk).BinarySearch(id);
        return position >= 0
            ? position
            : throw new InvalidOperationException($"{id} is not in chunk {chunk}.");
    }

    private void ThrowIfOutOfRange(int chunk)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunk);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk, _chunks.Length);
    }
}
