using System;

namespace TheGrass.Simulation.Entities;

/// <summary>What a system that does not own a child table sees of it (ADR-0006, D2).</summary>
public sealed class ReadOnlyChildTable<TParentId, TRow>
    where TParentId : unmanaged, IEntityId<TParentId>
    where TRow : struct
{
    internal ReadOnlyChildTable()
    {
    }

    public int Count => throw new NotImplementedException();

    public ReadOnlySpan<TParentId> Parents => throw new NotImplementedException();

    public ReadOnlySpan<int> Orders => throw new NotImplementedException();

    public ReadOnlySpan<TRow> Rows => throw new NotImplementedException();

    public ReadOnlySpan<TRow> RowsOf(TParentId parent) => throw new NotImplementedException();

    public ReadOnlySpan<int> OrdersOf(TParentId parent) => throw new NotImplementedException();
}
