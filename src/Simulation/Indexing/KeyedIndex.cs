using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Indexing;

/// <summary>The owner of the data an index is keyed by.</summary>
public interface IKeySource<TKey, TId>
    where TKey : unmanaged
    where TId : unmanaged
{
    /// <summary>False if the id must not be in the index. The key of two ids is never equal.</summary>
    bool TryGetKey(TId id, out TKey key);
}

/// <summary>
/// Derived array sorted by a composite key that ends in an id (ADR-0015, D2). The owner marks the ids
/// it changes and refreshes at a fixed point; to rebuild the index it marks every id of a new one.
/// It is not state: it is neither hashed nor saved.
/// </summary>
public sealed class KeyedIndex<TKey, TId>
    where TKey : unmanaged, IComparable<TKey>
    where TId : unmanaged, IComparable<TId>, IEquatable<TId>
{
    private readonly List<TKey> _keys = [];

    // Only ever looked up, to find the key an id is indexed under.
    private readonly Dictionary<TId, TKey> _keyOf = [];

    // May hold an id more than once; the refresh sorts it and skips the repeats.
    private readonly List<TId> _marked = [];

    /// <summary>The keys as of the last refresh, ascending; valid until the next one.</summary>
    public ReadOnlySpan<TKey> Keys => CollectionsMarshal.AsSpan(_keys);

    public void MarkDirty(TId id) => _marked.Add(id);

    /// <summary>Asks the source for the key of each marked id, in id order, and moves its entry.</summary>
    public void Refresh<TSource>(ref TSource source)
        where TSource : struct, IKeySource<TKey, TId>
    {
        var marked = CollectionsMarshal.AsSpan(_marked);
        marked.Sort();
        for (var at = 0; at < marked.Length; at++)
        {
            if (at == 0 || !marked[at].Equals(marked[at - 1]))
            {
                Replace(marked[at], ref source);
            }
        }

        _marked.Clear();
    }

    private void Replace<TSource>(TId id, ref TSource source)
        where TSource : struct, IKeySource<TKey, TId>
    {
        if (_keyOf.Remove(id, out var previous))
        {
            _keys.RemoveAt(Keys.BinarySearch(previous));
        }

        if (source.TryGetKey(id, out var key))
        {
            _keys.Insert(~Keys.BinarySearch(key), key);
            _keyOf.Add(id, key);
        }
    }
}
