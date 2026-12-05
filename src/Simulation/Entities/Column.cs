using System;

namespace TheGrass.Simulation.Entities;

/// <summary>What a table tells its attached columns so they stay aligned row by row.</summary>
internal interface IAttachedColumn
{
    void AppendRow();

    void RemoveRows(ReadOnlySpan<bool> removed);
}

/// <summary>A column that can also follow a table that adds rows in the middle.</summary>
internal interface IInsertableColumn : IAttachedColumn
{
    /// <summary>
    /// Inserts a new row at <paramref name="row"/>; it and the following ones move one place up.
    /// </summary>
    void InsertRow(int row);
}

/// <summary>
/// A column attached to a table and written by a single system: only the owner keeps this object,
/// everyone else gets <see cref="ReadOnlyView"/> (ADR-0006, D2).
/// </summary>
/// <remarks>
/// Traversal rule: <see cref="Rows"/> spans every row from 0 to <see cref="Count"/>, including the
/// ones marked for removal, and nothing guards it. Either walk the table's
/// <see cref="RowTable.LiveRows"/> or check <see cref="RowTable.IsRemoved"/> while
/// marks are pending. A span or a ref is only valid until the next add or compaction.
/// </remarks>
public sealed class Column<T> : IInsertableColumn
    where T : struct
{
    private readonly ColumnStorage<T> _storage = new();
    private readonly T _initialValue;

    internal Column(string ownerSystemId, T initialValue)
    {
        OwnerSystemId = ownerSystemId;
        _initialValue = initialValue;
        ReadOnlyView = new ReadOnlyColumn<T>(this);
    }

    public string OwnerSystemId { get; }

    public ReadOnlyColumn<T> ReadOnlyView { get; }

    public int Count => _storage.Count;

    public Span<T> Rows => _storage.Values;

    public ref T this[int row] => ref _storage[row];

    void IAttachedColumn.AppendRow() => _storage.Append(_initialValue);

    void IInsertableColumn.InsertRow(int row) => _storage.InsertAt(row, _initialValue);

    void IAttachedColumn.RemoveRows(ReadOnlySpan<bool> removed) => _storage.RemoveRows(removed);
}

/// <summary>What a system that does not own a column sees of it, with the same traversal rule.</summary>
public sealed class ReadOnlyColumn<T>
    where T : struct
{
    private readonly Column<T> _column;

    internal ReadOnlyColumn(Column<T> column) => _column = column;

    public string OwnerSystemId => _column.OwnerSystemId;

    public int Count => _column.Count;

    public ReadOnlySpan<T> Rows => _column.Rows;

    public ref readonly T this[int row] => ref _column[row];
}
