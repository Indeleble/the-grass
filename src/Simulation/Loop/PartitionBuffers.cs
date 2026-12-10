using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// What the partitions of a parallel section have for the rest of the step: one buffer each, read once the section
/// has ended and always in partition order, whichever partition finished first (ADR-0002 D6). Commands and alerts
/// go here and are emitted afterwards.
/// </summary>
public sealed class PartitionBuffers<T>
{
    private readonly List<T>[] _buffers;

    public PartitionBuffers(int partitionCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partitionCount);

        _buffers = new List<T>[partitionCount];
        for (var partition = 0; partition < partitionCount; partition++)
        {
            _buffers[partition] = [];
        }
    }

    /// <summary>Each partition adds only to its own buffer, which is what makes this safe in parallel.</summary>
    public void Add(int partition, in T item) => _buffers[partition].Add(item);

    /// <summary>Everything added, in partition order and, within each one, in the order it was added.</summary>
    public IReadOnlyList<T> Combine() => _buffers.SelectMany(buffer => buffer).ToList();

    /// <summary>
    /// Settles the claims on the same target: of each one, only that of the lowest key stays. The winners come in
    /// key order, and claims with equal keys in partition order. A key is a number or a tuple of numbers: text
    /// inside a tuple would compare by the machine's language.
    /// </summary>
    public IReadOnlyList<T> LowestKeyPerTarget<TTarget, TKey>(Func<T, TTarget> targetOf, Func<T, TKey> keyOf)
        where TTarget : IEquatable<TTarget>
        where TKey : struct, IComparable<TKey>
    {
        var claimed = new HashSet<TTarget>();

        // OrderBy is stable, which settles the equal keys.
        return Combine().OrderBy(keyOf).Where(item => claimed.Add(targetOf(item))).ToList();
    }
}
