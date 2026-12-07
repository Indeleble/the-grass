using System;

namespace TheGrass.Simulation.Indexing;

public interface IKeySource<TKey, TId>
    where TKey : unmanaged
    where TId : unmanaged
{
    bool TryGetKey(TId id, out TKey key);
}

public sealed class KeyedIndex<TKey, TId>
    where TKey : unmanaged, IComparable<TKey>
    where TId : unmanaged, IComparable<TId>, IEquatable<TId>
{
    public ReadOnlySpan<TKey> Keys => throw new NotImplementedException();

    public void MarkDirty(TId id) => throw new NotImplementedException();

    public void Refresh<TSource>(ref TSource source)
        where TSource : struct, IKeySource<TKey, TId> => throw new NotImplementedException();
}
