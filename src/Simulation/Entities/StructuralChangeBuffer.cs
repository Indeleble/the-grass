using System;

namespace TheGrass.Simulation.Entities;

/// <summary>The adds and removals of a section by partitions of a table.</summary>
public sealed class StructuralChangeBuffer<TId, TAddition> : IDisposable
    where TId : unmanaged, IEntityId<TId>
{
    public PartitionChanges<TAddition> this[int partition] => throw new NotImplementedException();

    public void Apply(Action<int, TAddition> onAdded) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}

/// <summary>What one partition asks to change.</summary>
public sealed class PartitionChanges<TAddition>
{
    public void MarkRemoved(int row) => throw new NotImplementedException();

    public void Add(TAddition addition) => throw new NotImplementedException();
}
