using System;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// A table whose key is natural, such as a cell index, instead of an id the table issues. Rows are
/// always sorted by ascending key and a key appears once; 0 is a key like any other (ADR-0006, D4).
/// Its columns are narrow: it only attaches the ones that can take a row in the middle.
/// </summary>
public sealed class KeyedTable : RowTable
{
    private readonly ColumnStorage<int> _keys = new();

    /// <summary>
    /// The raw keys, ascending by row; they still hold the marked rows, under the traversal rule of
    /// <see cref="Column{T}"/>.
    /// </summary>
    public ReadOnlySpan<int> Keys => _keys.Values;

    /// <summary>
    /// Inserts a key in its sorted place, at linear cost, and returns its row. A marked key is still
    /// taken until <see cref="RowTable.Compact"/>. All or nothing, like
    /// <see cref="EntityTable{TId}.Add"/>.
    /// </summary>
    public int Insert(int key)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(key);
        var found = Keys.BinarySearch(key);
        if (found >= 0)
        {
            throw new InvalidOperationException($"The table already has a row with key {key}.");
        }

        var row = ~found;
        _keys.ReserveRow();
        AddRow(row);
        _keys.InsertAt(row, key);
        return row;
    }

    public int KeyAt(int row) => _keys[row];

    public bool TryGetRow(int key, out int row)
    {
        var found = Keys.BinarySearch(key);
        var isLive = found >= 0 && !IsRemoved(found);
        row = isLive ? found : 0;
        return isLive;
    }

    private protected override void RemoveKeys(ReadOnlySpan<bool> removed) => _keys.RemoveRows(removed);

    private protected override void AddRowToColumn(IAttachedColumn column, int row) =>
        ((IInsertableColumn)column).InsertRow(row);

    // Internal so tests can attach a column that fails on demand.
    internal void Attach(IInsertableColumn column) => AttachColumn(column);
}
