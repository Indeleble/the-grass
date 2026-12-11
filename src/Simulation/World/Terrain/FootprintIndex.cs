using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>An entity of any table: its kind and its id inside that table, which is only unique there
/// (ADR-0006 D1). The owner of each table picks its kind.</summary>
public readonly record struct FootprintOwner(byte Kind, long Id) : IComparable<FootprintOwner>
{
    public static bool operator <(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) < 0;

    public static bool operator <=(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) <= 0;

    public static bool operator >(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) > 0;

    public static bool operator >=(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) >= 0;

    public int CompareTo(FootprintOwner other) =>
        Kind != other.Kind ? Kind.CompareTo(other.Kind) : Id.CompareTo(other.Id);
}

/// <summary>
/// Derived index from a chunk to the entities whose footprint touches it, ascending (ADR-0008 D6, ADR-0015
/// D1). The owners of the entities keep it up to date and rebuild it on load; it is neither hashed nor saved.
/// A face counts for the chunk of the cell that owns it, like the channel of a face.
/// </summary>
/// <remarks>Not <see cref="Indexing.ChunkIndex{TId}"/>: that one holds each id in a single chunk, and a
/// footprint may touch several.</remarks>
public sealed class FootprintIndex(GridShape shape)
{
    // A chunk gets its list with its first entity: most of a large map never holds one.
    private readonly List<FootprintOwner>?[] _chunks = new List<FootprintOwner>?[shape.ChunkCount];

    // The chunks of every entity, to take it out without searching the map; only ever looked up.
    private readonly Dictionary<FootprintOwner, int[]> _placed = [];

    /// <exception cref="ArgumentOutOfRangeException">A footprint that leaves the map.</exception>
    /// <exception cref="InvalidOperationException">The entity is already in the index.</exception>
    public void Add(FootprintOwner owner, GridFootprint footprint)
    {
        var chunks = ChunksOf(footprint);
        if (!_placed.TryAdd(owner, chunks))
        {
            throw new InvalidOperationException($"{owner} is already in the index.");
        }

        InsertInto(chunks, owner);
    }

    /// <exception cref="InvalidOperationException">The entity is not in the index.</exception>
    public void Remove(FootprintOwner owner)
    {
        TakeOut(ChunksHolding(owner), owner);
        _placed.Remove(owner);
    }

    /// <summary>Gives an entity of the index another footprint.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A footprint that leaves the map.</exception>
    /// <exception cref="InvalidOperationException">The entity is not in the index.</exception>
    public void Move(FootprintOwner owner, GridFootprint footprint)
    {
        var chunks = ChunksOf(footprint);
        TakeOut(ChunksHolding(owner), owner);
        InsertInto(chunks, owner);
        _placed[owner] = chunks;
    }

    /// <summary>Valid only until the next change of the index.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A chunk beyond the map.</exception>
    public ReadOnlySpan<FootprintOwner> InChunk(TerrainChunk chunk)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk.Value, _chunks.Length, nameof(chunk));

        return CollectionsMarshal.AsSpan(_chunks[chunk.Value]);
    }

    // The distinct chunks of a footprint; nothing changes until all of it is known to be on the map.
    private int[] ChunksOf(GridFootprint footprint)
    {
        ArgumentNullException.ThrowIfNull(footprint);

        var chunks = new SortedSet<int>();
        foreach (var cell in footprint.Cells)
        {
            chunks.Add(shape.ChunkOf(cell).Value);
        }

        foreach (var face in footprint.Faces)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(face.Value, shape.FaceCount, nameof(footprint));
            chunks.Add(shape.ChunkOf(GridShape.CellOwning(face)).Value);
        }

        return [.. chunks];
    }

    private int[] ChunksHolding(FootprintOwner owner) => _placed.TryGetValue(owner, out var chunks)
        ? chunks
        : throw new InvalidOperationException($"{owner} is not in the index.");

    private void InsertInto(int[] chunks, FootprintOwner owner)
    {
        foreach (var chunk in chunks)
        {
            var owners = _chunks[chunk] ??= [];
            owners.Insert(~owners.BinarySearch(owner), owner);
        }
    }

    private void TakeOut(int[] chunks, FootprintOwner owner)
    {
        foreach (var chunk in chunks)
        {
            var owners = _chunks[chunk]!;
            owners.RemoveAt(owners.BinarySearch(owner));
        }
    }
}
