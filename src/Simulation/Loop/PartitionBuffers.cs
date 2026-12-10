using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Loop;

public sealed class PartitionBuffers<T>
{
    public PartitionBuffers(int partitionCount) => throw new NotImplementedException();

    public void Add(int partition, in T item) => throw new NotImplementedException();

    public IReadOnlyList<T> Combine() => throw new NotImplementedException();

    public IReadOnlyList<T> LowestKeyPerTarget<TTarget, TKey>(Func<T, TTarget> targetOf, Func<T, TKey> keyOf)
        where TTarget : IEquatable<TTarget>
        where TKey : struct, IComparable<TKey> => throw new NotImplementedException();
}
