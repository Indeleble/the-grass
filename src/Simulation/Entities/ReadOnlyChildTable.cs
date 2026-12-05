using System;

namespace TheGrass.Simulation.Entities;

/// <summary>What a system that does not own a child table sees of it (ADR-0006, D2).</summary>
/// <remarks>A span is only valid until the next insertion or removal.</remarks>
public sealed class ReadOnlyChildTable<TParentId, TRow>
    where TParentId : unmanaged, IEntityId<TParentId>
    where TRow : struct
{
    private readonly ChildTable<TParentId, TRow> _table;

    internal ReadOnlyChildTable(ChildTable<TParentId, TRow> table) => _table = table;

    public int Count => _table.Count;

    public ReadOnlySpan<TParentId> Parents => _table.Parents;

    public ReadOnlySpan<int> Orders => _table.Orders;

    public ReadOnlySpan<TRow> Rows => _table.Rows;

    /// <inheritdoc cref="ChildTable{TParentId, TRow}.RowsOf"/>
    public ReadOnlySpan<TRow> RowsOf(TParentId parent) => _table.RowsOf(parent);

    /// <inheritdoc cref="ChildTable{TParentId, TRow}.OrdersOf"/>
    public ReadOnlySpan<int> OrdersOf(TParentId parent) => _table.OrdersOf(parent);
}
