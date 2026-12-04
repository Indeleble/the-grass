using System;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// Rows are always sorted by ascending id. A row index is not an identity: it is only valid until
/// the next structural change (ADR-0006, D3).
/// </summary>
public sealed class EntityTable<TId>
    where TId : unmanaged, IEntityId<TId>
{
    public EntityTable()
    {
    }

    public EntityTable(long nextId)
    {
    }

    public int Count => throw new NotImplementedException();

    public long NextId => throw new NotImplementedException();

    public ReadOnlySpan<TId> Ids => throw new NotImplementedException();

    public TId Add() => throw new NotImplementedException();

    public TId IdAt(int row) => throw new NotImplementedException();

    public bool TryGetRow(TId id, out int row) => throw new NotImplementedException();
}
