using System;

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

    private readonly Column<TId> _ids = new();
    private readonly Column<bool> _removed = new();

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

    /// <summary>The raw id column, ascending by row; it still holds the marked rows.</summary>
    public ReadOnlySpan<TId> Ids => _ids.Rows;

    /// <summary>The only traversal order: ascending row, which is ascending id.</summary>
    public LiveRows<TId> LiveRows => new(this);

    /// <summary>Changes whenever rows may have appeared or moved, so a traversal can detect it.</summary>
    internal int StructureVersion { get; private set; }

    public Column<T> AddColumn<T>(string ownerSystemId, T initialValue = default)
        where T : struct => throw new NotImplementedException();

    public WideColumn<T> AddWideColumn<T>(string ownerSystemId, int width, T initialValue = default)
        where T : struct => throw new NotImplementedException();

    public void CloseColumnRegistry() => throw new NotImplementedException();

    public TId Add()
    {
        var following = checked(NextId + 1);
        var id = TId.FromValue(NextId);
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

        _ids.RemoveRows(_removed.Rows);
        _removed.RemoveRows(_removed.Rows);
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

    private readonly struct ById(long value) : IComparable<TId>
    {
        public int CompareTo(TId other) => value.CompareTo(other.Value);
    }
}
