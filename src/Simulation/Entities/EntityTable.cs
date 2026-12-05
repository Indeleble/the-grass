using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// Rows are always sorted by ascending id. A row index is not an identity: it is only valid until
/// the next structural change (ADR-0006, D3).
/// </summary>
public sealed class EntityTable<TId>
    where TId : unmanaged, IEntityId<TId>
{
    // 0 means "none", so no table ever issues it (ADR-0006, D1).
    private const long FirstId = 1;

    private readonly ColumnStorage<TId> _ids = new();
    private readonly ColumnStorage<bool> _removed = new();

    // A list, so columns follow the table in registration order.
    private readonly List<IAttachedColumn> _attached = [];
    private bool _isColumnRegistryClosed;

    public EntityTable()
        : this(FirstId)
    {
    }

    /// <summary>An empty table whose counter has already advanced; ids below it are never issued.</summary>
    public EntityTable(long nextId)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(nextId, FirstId);
        NextId = nextId;
    }

    /// <summary>Number of rows, including the ones marked for removal and not yet compacted.</summary>
    public int Count => _ids.Count;

    public int MarkedCount { get; private set; }

    /// <summary>State: an id is never reused, so the counter must be hashed and saved.</summary>
    public long NextId { get; private set; }

    /// <summary>
    /// The raw id column, ascending by row; it still holds the marked rows, under the traversal rule
    /// of <see cref="Column{T}"/>.
    /// </summary>
    public ReadOnlySpan<TId> Ids => _ids.Values;

    /// <summary>The only traversal order: ascending row, which is ascending id.</summary>
    public LiveRows<TId> LiveRows => new(this);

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
        Attach(column);
        return column;
    }

    /// <summary>Like <see cref="AddColumn"/>, with <paramref name="width"/> values per row.</summary>
    public WideColumn<T> AddWideColumn<T>(string ownerSystemId, int width, T initialValue = default)
        where T : struct
    {
        EnsureColumnCanBeAdded(ownerSystemId);
        var column = new WideColumn<T>(ownerSystemId, width, initialValue);
        Attach(column);
        return column;
    }

    /// <summary>Ends the wiring of the table: no column can be attached afterwards.</summary>
    public void CloseColumnRegistry() => _isColumnRegistryClosed = true;

    /// <summary>All or nothing: if a column cannot take the row, the table is left as it was.</summary>
    public TId Add()
    {
        var following = checked(NextId + 1);
        var id = TId.FromValue(NextId);

        // The table's own storages grow first, so nothing can fail once the columns have the row.
        _ids.ReserveRow();
        _removed.ReserveRow();
        AppendRowToColumns();
        _ids.Append(id);
        _removed.Append(false);

        NextId = following;
        StructureVersion++;
        return id;
    }

    public TId IdAt(int row) => _ids[row];

    public bool IsRemoved(int row) => _removed[row];

    public bool TryGetRow(TId id, out int row)
    {
        var found = Ids.BinarySearch(new ById(id.Value));
        var isLive = found >= 0 && !IsRemoved(found);
        row = isLive ? found : 0;
        return isLive;
    }

    /// <summary>Marking a row twice is a single removal. No row moves until <see cref="Compact"/>.</summary>
    public void MarkRemoved(int row)
    {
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

        _ids.RemoveRows(_removed.Values);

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

    // A column that fails leaves itself unchanged, so only the ones before it have to be undone.
    private void AppendRowToColumns()
    {
        var appended = 0;
        try
        {
            foreach (var column in _attached)
            {
                column.AppendRow();
                appended++;
            }
        }
        catch
        {
            RemoveNewRowFromColumns(appended);
            throw;
        }
    }

    private void RemoveNewRowFromColumns(int columnCount)
    {
        // Allocated only on failure: the removal flags of the table may hold marks that must survive.
        var isNewRow = new bool[Count + 1];
        isNewRow[Count] = true;
        for (var column = 0; column < columnCount; column++)
        {
            _attached[column].RemoveRows(isNewRow);
        }
    }

    private void EnsureColumnCanBeAdded(string ownerSystemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerSystemId);
        if (_isColumnRegistryClosed)
        {
            throw new InvalidOperationException(
                $"The column registry of the table is closed; '{ownerSystemId}' cannot attach a column.");
        }
    }

    // Internal so tests can attach a column that fails on demand.
    internal void Attach(IAttachedColumn column)
    {
        for (var row = 0; row < Count; row++)
        {
            column.AppendRow();
        }

        _attached.Add(column);
    }

    private readonly struct ById(long value) : IComparable<TId>
    {
        public int CompareTo(TId other) => value.CompareTo(other.Value);
    }
}
