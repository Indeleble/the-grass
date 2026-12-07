using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// What every table of rows shares: the attached columns that follow it row by row, the removal marks
/// with their ordered compaction and the guard of its traversal (ADR-0006, D2, D5 and D6). The derived
/// table owns the keys that give the rows their order. A row index is not an identity: it is only
/// valid until the next structural change (D3).
/// </summary>
public abstract class RowTable
{
    private readonly ColumnStorage<bool> _removed = new();

    // A list, so columns follow the table in registration order.
    private readonly List<IAttachedColumn> _attached = [];
    private bool _isColumnRegistryClosed;

    // Only changes before the partitions of a section start and after they end.
    private bool _isSectionOpen;

    private protected RowTable()
    {
    }

    /// <summary>Number of rows, including the ones marked for removal and not yet compacted.</summary>
    public int Count => _removed.Count;

    public int MarkedCount { get; private set; }

    /// <summary>The only traversal order: ascending row, which is ascending key.</summary>
    public LiveRows LiveRows => new(this);

    /// <summary>Changes whenever rows may have appeared or moved, so a traversal can detect it.</summary>
    internal int StructureVersion { get; private set; }

    /// <summary>
    /// Attaches a column that follows this table row by row. Every row, present and future, starts
    /// with <paramref name="initialValue"/>. The returned object is the only way to write it.
    /// </summary>
    public Column<T> AddColumn<T>(string ownerSystemId, T initialValue = default)
        where T : struct
    {
        EnsureColumnCanBeAdded(ownerSystemId);
        var column = new Column<T>(ownerSystemId, initialValue);
        AttachColumn(column);
        return column;
    }

    /// <summary>Ends the wiring of the table: no column can be attached afterwards.</summary>
    public void CloseColumnRegistry() => _isColumnRegistryClosed = true;

    public bool IsRemoved(int row) => _removed[row];

    /// <summary>Marking a row twice is a single removal. No row moves until <see cref="Compact"/>.</summary>
    public void MarkRemoved(int row)
    {
        EnsureNoOpenSection();
        if (IsRemoved(row))
        {
            return;
        }

        _removed[row] = true;
        MarkedCount++;
    }

    /// <summary>
    /// Drops the marked rows keeping the order of the survivors. The owner of the table calls it
    /// before the process that marked them ends (ADR-0006, D5).
    /// </summary>
    public void Compact()
    {
        EnsureNoOpenSection();

        // Counted even without marks, so compacting inside a traversal fails whatever the data.
        StructureVersion++;
        if (MarkedCount == 0)
        {
            return;
        }

        foreach (var column in _attached)
        {
            column.RemoveRows(_removed.Values);
        }

        RemoveKeys(_removed.Values);

        // Last, because it is the mask of all the others.
        _removed.RemoveRows(_removed.Values);
        MarkedCount = 0;
    }

    /// <summary>The step boundary invariant: no table ends a step with marked rows (ADR-0006, D5).</summary>
    public void EnsureNoMarkedRows()
    {
        if (MarkedCount != 0)
        {
            throw new InvalidOperationException($"{MarkedCount} rows are still marked for removal.");
        }
    }

    /// <summary>Starts a section by partitions: until it ends no row appears, is marked or moves.</summary>
    internal void BeginSection()
    {
        EnsureNoOpenSection();
        _isSectionOpen = true;
    }

    internal void EndSection() => _isSectionOpen = false;

    private protected void EnsureNoOpenSection()
    {
        if (_isSectionOpen)
        {
            throw new InvalidOperationException(
                "The table is in a section by partitions; ask for the change in the buffer of the partition (ADR-0006, D7).");
        }
    }

    /// <summary>Removes from the keys of the table the rows flagged in <paramref name="removed"/>.</summary>
    private protected abstract void RemoveKeys(ReadOnlySpan<bool> removed);

    /// <summary>Adds the row at <paramref name="row"/> to one column, as this table adds rows.</summary>
    private protected abstract void AddRowToColumn(IAttachedColumn column, int row);

    /// <summary>
    /// Adds one row at <paramref name="row"/> to the marks and the columns, all or nothing. The derived
    /// table reserves room for its key before calling and writes it afterwards, so that nothing can
    /// fail in between.
    /// </summary>
    private protected void AddRow(int row)
    {
        _removed.ReserveRow();
        AddRowToColumns(row);
        _removed.InsertAt(row, false);
        StructureVersion++;
    }

    private protected void EnsureColumnCanBeAdded(string ownerSystemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerSystemId);
        if (_isColumnRegistryClosed)
        {
            throw new InvalidOperationException(
                $"The column registry of the table is closed; '{ownerSystemId}' cannot attach a column.");
        }
    }

    private protected void AttachColumn(IAttachedColumn column)
    {
        for (var row = 0; row < Count; row++)
        {
            column.AppendRow();
        }

        _attached.Add(column);
    }

    // A column that fails leaves itself unchanged, so only the ones before it have to be undone.
    private void AddRowToColumns(int row)
    {
        var added = 0;
        try
        {
            foreach (var column in _attached)
            {
                AddRowToColumn(column, row);
                added++;
            }
        }
        catch
        {
            RemoveNewRowFromColumns(added, row);
            throw;
        }
    }

    private void RemoveNewRowFromColumns(int columnCount, int newRow)
    {
        // Allocated only on failure: the removal flags of the table may hold marks that must survive.
        var isNewRow = new bool[Count + 1];
        isNewRow[newRow] = true;
        for (var column = 0; column < columnCount; column++)
        {
            _attached[column].RemoveRows(isNewRow);
        }
    }
}
