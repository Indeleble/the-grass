using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Loop;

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

    // Technical, not balance. What a buffer keeps between uses, in chunks: a step edits few, and the day that changes a
    // whole layer must not leave its size in every buffer.
    private const int KeptChunks = 256;

    // Technical: enough chunks for a thread to be worth waking.
    private const int ChunksPerPartition = 128;

    private readonly Dictionary<LayerId, IChunkStore> _stores;

    // Every dirty chunk with the slot of its values in the store of its layer. Its order never shows: the headers are
    // sorted from it.
    private Dictionary<(LayerId Layer, int ChunkIndex), (long Version, int Slot)> _dirty;

    // Only the sets too large to be kept rent their values; the others grow their own arrays.
    private readonly SnapshotArrayPools? _pools;

    private ChunkHeader[] _headers;
    private int _count;

    // Whether something was written since the headers were listed: merged steps would list a whole map each time.
    private bool _isUnlisted;

    internal ChunkDeltaSet(SnapshotArrayPools? pools = null)
    {
        _pools = pools;
        (_stores, _dirty, _headers) = ([], [], []);
    }

    /// <summary>Takes the arrays of one that was recycled and can no longer be read.</summary>
    internal ChunkDeltaSet(ChunkDeltaSet released)
    {
        _pools = released._pools;
        (_stores, _dirty, _headers) = (released._stores, released._dirty, released._headers);
    }

    private interface IChunkStore
    {
        void Clear();

        /// <summary>Lets go of an array larger than what a buffer keeps.</summary>
        void Trim();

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
        var slot = SlotFor(store, layer, new ChunkEdit(chunkIndex, version));
        store.Fit();
        values.CopyTo(store.Writable(slot));
    }

    /// <summary>Like <see cref="Put{T}"/> for many chunks, each of them once.</summary>
    internal void PutMany<T>(
        LayerId layer, ReadOnlyMemory<ChunkEdit> chunks, IPartitionRunner runner, ChunkFill<T> fill)
        where T : unmanaged
    {
        var store = StoreOf<T>(layer);
        _dirty.EnsureCapacity(_dirty.Count + chunks.Length);
        var slots = ArrayPool<int>.Shared.Rent(chunks.Length);
        for (var at = 0; at < chunks.Length; at++)
        {
            slots[at] = SlotFor(store, layer, chunks.Span[at]);
        }

        // Before the threads start: they write into the array.
        store.Fit();
        runner.Run((chunks.Length + ChunksPerPartition - 1) / ChunksPerPartition, partition =>
        {
            var edits = chunks.Span;
            var first = partition * ChunksPerPartition;
            for (var at = first; at < Math.Min(first + ChunksPerPartition, edits.Length); at++)
            {
                fill(edits[at].ChunkIndex, store.Writable(slots[at]));
            }
        });
        ArrayPool<int>.Shared.Return(slots);
    }

    /// <summary>Lists the headers in publication order, whatever order the chunks were written in.</summary>
    internal void SortHeaders()
    {
        if (!_isUnlisted)
        {
            return;
        }

        _isUnlisted = false;
        if (_headers.Length < _dirty.Count)
        {
            _headers = new ChunkHeader[Math.Max(_dirty.Count, _headers.Length * 2)];
        }

        _count = 0;
        foreach (var ((layer, chunkIndex), (version, _)) in _dirty)
        {
            _headers[_count++] = new ChunkHeader(layer, chunkIndex, version);
        }

        // Mostly written in order already, which is far cheaper to check than to sort.
        var headers = _headers.AsSpan(0, _count);
        for (var at = 1; at < headers.Length; at++)
        {
            if (InOrder(headers[at - 1], headers[at]) > 0)
            {
                headers.Sort(InOrder);
                return;
            }
        }
    }

    internal void Clear()
    {
        _count = 0;
        _isUnlisted = false;
        _dirty.Clear();
        foreach (var store in _stores.Values)
        {
            store.Clear();
        }
    }

    /// <summary>
    /// Empties it and lets go of what a day that changed a whole layer made it grow to: a buffer that is not in use
    /// keeps the size of a common step.
    /// </summary>
    internal void Recycle()
    {
        Clear();
        foreach (var store in _stores.Values)
        {
            store.Trim();
        }

        // Asking for no capacity gives the one there is.
        if (_dirty.EnsureCapacity(0) > 2 * KeptChunks)
        {
            _dirty = [];
        }

        if (_headers.Length > 2 * KeptChunks)
        {
            _headers = [];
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

    private static int InOrder(ChunkHeader first, ChunkHeader second)
    {
        var byLayer = first.Layer.Value.CompareTo(second.Layer.Value);

        return byLayer != 0 ? byLayer : first.ChunkIndex.CompareTo(second.ChunkIndex);
    }

    // The slot the chunk already had, or a new one.
    private int SlotFor<T>(ChunkStore<T> store, LayerId layer, ChunkEdit edit)
        where T : unmanaged
    {
        _isUnlisted = true;
        ref var chunk = ref CollectionsMarshal.GetValueRefOrAddDefault(
            _dirty, (layer, edit.ChunkIndex), out var exists);
        chunk = (edit.Version, exists ? chunk.Slot : store.NewSlot());

        return chunk.Slot;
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

    // Chunk contents of one layer, in a reused array: it grows while it is written, and Trim lets go of a large one when
    // the view gives the buffer back.
    private sealed class ChunkStore<T>(ArrayPool<T>? pool) : IChunkStore
        where T : unmanaged
    {
        private T[] _values = [];
        private int _slots;

        public ReadOnlySpan<T> Values(int slot) => new(_values, slot * ValuesPerChunk, ValuesPerChunk);

        /// <summary>It has no room until <see cref="Fit"/> is called.</summary>
        public int NewSlot() => _slots++;

        /// <summary>Makes room for every slot.</summary>
        public void Fit()
        {
            var needed = _slots * ValuesPerChunk;
            if (needed > _values.Length)
            {
                Grow(Math.Max(needed, _values.Length * 2));
            }
        }

        public void Trim()
        {
            if (_values.Length > KeptChunks * ValuesPerChunk)
            {
                _values = [];
            }
        }

        public void ReturnArray()
        {
            Return(_values);
            _values = [];
            _slots = 0;
        }

        private void Grow(int length)
        {
            // Not cleared: every slot is written before it is read.
            var larger = pool?.Rent(length) ?? GC.AllocateUninitializedArray<T>(length);
            _values.CopyTo(larger.AsSpan());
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

        public Span<T> Writable(int slot) => _values.AsSpan(slot * ValuesPerChunk, ValuesPerChunk);

        public void Clear() => _slots = 0;
    }
}
