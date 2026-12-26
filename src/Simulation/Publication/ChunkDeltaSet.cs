using System;
using System.Buffers;
using System.Collections.Generic;

namespace TheGrass.Simulation.Publication;

/// <summary>Stable number of a replicated grid layer.</summary>
public readonly record struct LayerId(int Value);

/// <summary>One dirty chunk of one layer.</summary>
/// <param name="Layer">Layer the chunk belongs to.</param>
/// <param name="ChunkIndex">Row-major index of the chunk (ADR-0008 D1).</param>
/// <param name="Version">Step of its last edit (ADR-0008 D7).</param>
public readonly record struct ChunkHeader(LayerId Layer, int ChunkIndex, long Version);

/// <summary>A chunk to be written and the step of its last edit.</summary>
public readonly record struct ChunkEdit(int ChunkIndex, long Version);

/// <summary>Writes every value of a chunk. It runs on several threads at once, each with its own chunk.</summary>
public delegate void ChunkFill<T>(int chunkIndex, Span<T> values)
    where T : unmanaged;

/// <summary>
/// The dirty chunks of a publication with their full contents (ADR-0010 D4, shape C). Writing a chunk again replaces
/// it, so merged steps carry every dirty chunk once, with its newest contents. Its cost and size depend on the dirty
/// chunks only, never on the size of the map.
/// </summary>
public sealed class ChunkDeltaSet
{
    /// <summary>16 x 16 cells, the chunk common to every layer (ADR-0008 D5).</summary>
    public const int ValuesPerChunk = 256;

    private readonly Dictionary<LayerId, IChunkStore> _stores = [];

    // Every dirty chunk with the slot of its values in the store of its layer. Its order never shows: the headers are
    // sorted from it.
    private readonly Dictionary<(LayerId Layer, int ChunkIndex), (long Version, int Slot)> _dirty = [];

    // Only the sets too large to be kept rent their values; the others grow their own arrays.
    private readonly SnapshotArrayPools? _pools;

    private ChunkHeader[] _headers = [];
    private int _count;

    internal ChunkDeltaSet(SnapshotArrayPools? pools = null)
    {
        _pools = pools;
    }

    private interface IChunkStore
    {
        void Clear();

        void ReturnArray();
    }

    /// <summary>One per dirty chunk, by layer and chunk index.</summary>
    public ReadOnlySpan<ChunkHeader> Headers
    {
        get
        {
            ThrowIfReleased();
            return new ReadOnlySpan<ChunkHeader>(_headers, 0, _count);
        }
    }

    internal bool Released { get; set; }

    /// <summary>
    /// The values of one of the <see cref="Headers"/>. Throws <see cref="InvalidOperationException"/> if the values of
    /// its layer are not of type <typeparamref name="T"/>.
    /// </summary>
    public ReadOnlySpan<T> Values<T>(in ChunkHeader header)
        where T : unmanaged
    {
        ThrowIfReleased();
        return StoreOf<T>(header.Layer).Values(_dirty[(header.Layer, header.ChunkIndex)].Slot);
    }

    internal void Put<T>(LayerId layer, int chunkIndex, long version, ReadOnlySpan<T> values)
        where T : unmanaged
    {
        if (values.Length != ValuesPerChunk)
        {
            throw new ArgumentException($"A chunk has {ValuesPerChunk} values, not {values.Length}.", nameof(values));
        }

        var store = StoreOf<T>(layer);
        var slot = _dirty.TryGetValue((layer, chunkIndex), out var chunk) ? chunk.Slot : store.NewSlot();
        store.Write(slot, values);
        _dirty[(layer, chunkIndex)] = (version, slot);
    }

    /// <summary>Lists the headers in publication order, whatever order the chunks were written in.</summary>
    internal void SortHeaders()
    {
        if (_headers.Length < _dirty.Count)
        {
            _headers = new ChunkHeader[Math.Max(_dirty.Count, _headers.Length * 2)];
        }

        _count = 0;
        foreach (var ((layer, chunkIndex), (version, _)) in _dirty)
        {
            _headers[_count++] = new ChunkHeader(layer, chunkIndex, version);
        }

        _headers.AsSpan(0, _count).Sort(static (first, second) =>
            (first.Layer.Value, first.ChunkIndex).CompareTo((second.Layer.Value, second.ChunkIndex)));
    }

    internal void Clear()
    {
        _count = 0;
        _dirty.Clear();
        foreach (var store in _stores.Values)
        {
            store.Clear();
        }
    }

    /// <summary>Gives the rented values back; nothing can be read afterwards.</summary>
    internal void ReturnArrays()
    {
        Released = true;
        foreach (var store in _stores.Values)
        {
            store.ReturnArray();
        }
    }

    private ChunkStore<T> StoreOf<T>(LayerId layer)
        where T : unmanaged
    {
        if (!_stores.TryGetValue(layer, out var store))
        {
            store = new ChunkStore<T>(_pools?.ArraysOf<T>());
            _stores.Add(layer, store);
        }

        return store as ChunkStore<T> ?? throw new InvalidOperationException(
            $"The values of layer {layer.Value} are not of type {typeof(T).Name}.");
    }

    private void ThrowIfReleased()
    {
        if (Released)
        {
            throw new InvalidOperationException("The publication was released and cannot be read.");
        }
    }

    // Chunk contents of one layer, in a reused array that only grows.
    private sealed class ChunkStore<T>(ArrayPool<T>? pool) : IChunkStore
        where T : unmanaged
    {
        private T[] _values = [];
        private int _slots;

        public ReadOnlySpan<T> Values(int slot) => new(_values, slot * ValuesPerChunk, ValuesPerChunk);

        public int NewSlot()
        {
            if ((_slots + 1) * ValuesPerChunk > _values.Length)
            {
                Grow(Math.Max(ValuesPerChunk, _values.Length * 2));
            }

            return _slots++;
        }

        public void ReturnArray()
        {
            Return(_values);
            _values = [];
            _slots = 0;
        }

        private void Grow(int length)
        {
            if (pool is null)
            {
                Array.Resize(ref _values, length);
                return;
            }

            var larger = pool.Rent(length);
            _values.AsSpan(0, _slots * ValuesPerChunk).CopyTo(larger);
            Return(_values);
            _values = larger;
        }

        // The initial empty array was never rented.
        private void Return(T[] values)
        {
            if (values.Length > 0)
            {
                pool?.Return(values);
            }
        }

        public void Write(int slot, ReadOnlySpan<T> values) =>
            values.CopyTo(_values.AsSpan(slot * ValuesPerChunk, ValuesPerChunk));

        public void Clear() => _slots = 0;
    }
}
