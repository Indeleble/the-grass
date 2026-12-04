using System;

namespace TheGrass.Simulation.Entities;

/// <summary>Variable-length data of an entity, one row per (parent id, order) key (ADR-0006, D4).</summary>
public sealed class ChildTable<TParentId, TRow>
    where TParentId : unmanaged, IEntityId<TParentId>
    where TRow : struct
{
    public int Count => throw new NotImplementedException();

    public ReadOnlySpan<TParentId> Parents => throw new NotImplementedException();

    public ReadOnlySpan<int> Orders => throw new NotImplementedException();

    public Span<TRow> Rows => throw new NotImplementedException();

    public void Insert(TParentId parent, int order, TRow row) => throw new NotImplementedException();

    public Span<TRow> RowsOf(TParentId parent) => throw new NotImplementedException();

    public void RemoveParent(TParentId parent) => throw new NotImplementedException();
}
