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
    // The refresh merges the changes into the spare list and swaps the two: moving the entries one by
    // one cost 5 ms for 1,000 marks over 3,000 keys, and made a rebuild quadratic.
    private List<TKey> _keys = [];
    private List<TKey> _spare = [];

    // Only ever looked up, to find the key an id is indexed under.
    private readonly Dictionary<TId, TKey> _keyOf = [];

    // May hold an id more than once; the refresh sorts it and skips the repeats.
    private readonly List<TId> _marked = [];

    // The keys that the refresh in progress takes out and puts in.
    private readonly List<TKey> _outgoing = [];
    private readonly List<TKey> _incoming = [];

    /// <summary>The keys as of the last refresh, ascending; valid until the next one.</summary>
    public ReadOnlySpan<TKey> Keys => CollectionsMarshal.AsSpan(_keys);

    public void MarkDirty(TId id) => _marked.Add(id);

    /// <summary>Asks the source for the key of each marked id, in id order, and moves its entry.</summary>
    public void Refresh<TSource>(ref TSource source)
        where TSource : struct, IKeySource<TKey, TId>
    {
        if (_marked.Count == 0)
        {
            return;
        }

        CollectChanges(ref source);
        MergeChanges();
    }

    private void CollectChanges<TSource>(ref TSource source)
        where TSource : struct, IKeySource<TKey, TId>
    {
        var marked = CollectionsMarshal.AsSpan(_marked);
        marked.Sort();
        for (var at = 0; at < marked.Length; at++)
        {
            var id = marked[at];
            if (at > 0 && id.Equals(marked[at - 1]))
            {
                continue;
            }

            if (_keyOf.Remove(id, out var previous))
            {
                _outgoing.Add(previous);
            }

            if (source.TryGetKey(id, out var key))
            {
                _incoming.Add(key);
                _keyOf.Add(id, key);
            }
        }

        _marked.Clear();
    }

    private void MergeChanges()
    {
        CollectionsMarshal.AsSpan(_outgoing).Sort();
        CollectionsMarshal.AsSpan(_incoming).Sort();

        var outgoing = 0;
        var incoming = 0;
        _spare.Clear();
        foreach (var key in Keys)
        {
            if (outgoing < _outgoing.Count && key.CompareTo(_outgoing[outgoing]) == 0)
            {
                outgoing++;
                continue;
            }

            while (incoming < _incoming.Count && _incoming[incoming].CompareTo(key) < 0)
            {
                _spare.Add(_incoming[incoming++]);
            }

            _spare.Add(key);
        }

        _spare.AddRange(CollectionsMarshal.AsSpan(_incoming)[incoming..]);
        (_keys, _spare) = (_spare, _keys);
        _outgoing.Clear();
        _incoming.Clear();
    }
}
