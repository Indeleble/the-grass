using System;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// Variable-length data of an entity: one row per (parent id, order) key, always sorted by parent id
/// and then by order (ADR-0006, D4). Only the owner keeps this object, and it removes the rows of a
/// parent that ceases to exist; everyone else gets <see cref="ReadOnlyView"/> (D2).
/// </summary>
/// <remarks>A span or a ref is only valid until the next insertion or removal.</remarks>
public sealed class ChildTable<TParentId, TRow>
    where TParentId : unmanaged, IEntityId<TParentId>
    where TRow : struct
{
    private readonly ColumnStorage<TParentId> _parents = new();
    private readonly ColumnStorage<int> _orders;
    private readonly ColumnStorage<TRow> _rows;

    public ChildTable()
        : this(null)
    {
    }

    /// <summary>
    /// For tests: each action runs before the row data or the orders grow, so that growth can be
    /// made to fail.
    /// </summary>
    internal ChildTable(Action? beforeRowGrowth, Action? beforeOrderGrowth = null)
    {
        _orders = new(beforeGrowth: beforeOrderGrowth);
        _rows = new(beforeGrowth: beforeRowGrowth);
        ReadOnlyView = new ReadOnlyChildTable<TParentId, TRow>(this);
    }

    public ReadOnlyChildTable<TParentId, TRow> ReadOnlyView { get; }

    public int Count => _parents.Count;

    public ReadOnlySpan<TParentId> Parents => _parents.Values;

    public ReadOnlySpan<int> Orders => _orders.Values;

    /// <summary>The data of every row; the keys cannot be written, so the order cannot break.</summary>
    public Span<TRow> Rows => _rows.Values;

    /// <summary>Inserts in its sorted place, at linear cost.</summary>
    public void Insert(TParentId parent, int order, TRow row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        var at = InsertionRow(parent, order);

        _parents.ReserveRow();
        _orders.ReserveRow();
        _rows.ReserveRow();
        _parents.InsertAt(at, parent);
        _orders.InsertAt(at, order);
        _rows.InsertAt(at, row);
    }

    /// <summary>The rows of a parent in ascending order; empty if it has none.</summary>
    public Span<TRow> RowsOf(TParentId parent) => Rows[RangeOf(parent)];

    /// <summary>The order of each row of <see cref="RowsOf"/>, position by position.</summary>
    public ReadOnlySpan<int> OrdersOf(TParentId parent) => Orders[RangeOf(parent)];

    /// <summary>Removing a parent without rows does nothing.</summary>
    public void RemoveParent(TParentId parent)
    {
        var (first, count) = RangeOf(parent).GetOffsetAndLength(Count);
        _parents.RemoveRange(first, count);
        _orders.RemoveRange(first, count);
        _rows.RemoveRange(first, count);
    }

    private int InsertionRow(TParentId parent, int order)
    {
        var range = RangeOf(parent);
        var found = Orders[range].BinarySearch(order);
        if (found >= 0)
        {
            throw new InvalidOperationException(
                $"Parent {parent.Value} already has a row with order {order}.");
        }

        return range.Start.Value + ~found;
    }

    private Range RangeOf(TParentId parent)
    {
        // 0 means "none", which cannot own rows (ADR-0006, D1).
        ArgumentOutOfRangeException.ThrowIfZero(parent.Value, nameof(parent));
        return BoundaryRow(parent.Value, isPastParent: false)..BoundaryRow(parent.Value, isPastParent: true);
    }

    private int BoundaryRow(long parent, bool isPastParent) =>
        ~Parents.BinarySearch(new ParentBoundary(parent, isPastParent));

    // Never answers "equal", so the search always ends on the boundary and returns it complemented.
    private readonly struct ParentBoundary(long parent, bool isPastParent) : IComparable<TParentId>
    {
        public int CompareTo(TParentId other) =>
            other.Value < parent || (isPastParent && other.Value == parent) ? 1 : -1;
    }
}
