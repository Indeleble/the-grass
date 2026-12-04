using System;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// An attached column holding a fixed number of values per row, stored row after row
/// (ADR-0006, D4). Ownership and traversal rule are those of <see cref="Column{T}"/>.
/// </summary>
public sealed class WideColumn<T> : IAttachedColumn
    where T : struct
{
    private readonly ColumnStorage<T> _storage;
    private readonly T _initialValue;

    internal WideColumn(string ownerSystemId, int width, T initialValue)
    {
        _storage = new ColumnStorage<T>(width);
        OwnerSystemId = ownerSystemId;
        _initialValue = initialValue;
        ReadOnlyView = new ReadOnlyWideColumn<T>(this);
    }

    public string OwnerSystemId { get; }

    public ReadOnlyWideColumn<T> ReadOnlyView { get; }

    public int Width => _storage.Width;

    /// <summary>Number of rows, not of values.</summary>
    public int Count => _storage.Count;

    /// <summary>All <c>Count × Width</c> values.</summary>
    public Span<T> Values => _storage.Values;

    public Span<T> RowAt(int row) => _storage.RowAt(row);

    void IAttachedColumn.AppendRow() => _storage.Append(_initialValue);

    void IAttachedColumn.RemoveRows(ReadOnlySpan<bool> removed) => _storage.RemoveRows(removed);
}

/// <summary>What a system that does not own a wide column sees of it.</summary>
public sealed class ReadOnlyWideColumn<T>
    where T : struct
{
    private readonly WideColumn<T> _column;

    internal ReadOnlyWideColumn(WideColumn<T> column) => _column = column;

    public string OwnerSystemId => _column.OwnerSystemId;

    public int Width => _column.Width;

    public int Count => _column.Count;

    public ReadOnlySpan<T> Values => _column.Values;

    public ReadOnlySpan<T> RowAt(int row) => _column.RowAt(row);
}
