using System;
using TheGrass.Simulation.Numerics;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// A table whose key is the id it issues: rows are always sorted by ascending id (ADR-0006, D1).
/// </summary>
public sealed class EntityTable<TId> : RowTable
    where TId : unmanaged, IEntityId<TId>
{
    // 0 means "none", so no table ever issues it (ADR-0006, D1).
    private const long FirstId = 1;

    private readonly ColumnStorage<TId> _ids = new();
    private readonly int _blockRows;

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

    /// <summary>State: an id is never reused, so the counter must be hashed and saved.</summary>
    public long NextId { get; private set; }

    /// <summary>
    /// The raw id column, ascending by row; it still holds the marked rows, under the traversal rule
    /// of <see cref="Column{T}"/>.
    /// </summary>
    public ReadOnlySpan<TId> Ids => _ids.Values;

    /// <summary>
    /// Rows of each partition, fixed by whoever creates the table (ADR-0006, D7). A technical constant,
    /// not state: it never depends on the number of threads. A table without it has no partitions.
    /// </summary>
    public int BlockRows
    {
        get => _blockRows;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _blockRows = value;
        }
    }

    /// <summary>Blocks of <see cref="BlockRows"/> rows, the last one maybe shorter.</summary>
    public int PartitionCount => _blockRows > 0
        ? PartitionedSum.PartitionCount(Count, _blockRows)
        : throw new InvalidOperationException("The table was created without BlockRows, so it has no partitions.");

    /// <summary>The rows of a partition, from <c>Start</c> up to but not including <c>End</c>.</summary>
    public (int Start, int End) PartitionRows(int partition)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(partition);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(partition, PartitionCount);

        var start = partition * _blockRows;
        return (start, start + Math.Min(_blockRows, Count - start));
    }

    /// <summary>
    /// Starts a section by partitions. The owner of the table asks for its adds and removals through
    /// the returned buffer; <typeparamref name="TAddition"/> is what it needs to fill a new row.
    /// </summary>
    public StructuralChangeBuffer<TId, TAddition> BeginPartitionedChanges<TAddition>() => new(this);

    /// <summary>Like <see cref="RowTable.AddColumn"/>, with <paramref name="width"/> values per row.</summary>
    public WideColumn<T> AddWideColumn<T>(string ownerSystemId, int width, T initialValue = default)
        where T : struct
    {
        EnsureColumnCanBeAdded(ownerSystemId);
        var column = new WideColumn<T>(ownerSystemId, width, initialValue);
        AttachColumn(column);
        return column;
    }

    /// <summary>
    /// Attaches an index from id to row, built from the present rows. Like a column, it is wired
    /// before the registry closes.
    /// </summary>
    public IdIndex<TId> AddIdIndex(string ownerSystemId)
    {
        EnsureColumnCanBeAdded(ownerSystemId);
        var index = new IdIndex<TId>(this);
        AttachColumn(index);
        return index;
    }

    /// <summary>
    /// Attaches a column of owner ids that starts every row at <paramref name="initialOwner"/>, and an
    /// index from each owner to the ids of the rows that name it. The index keeps the column, so that
    /// nothing else can write it.
    /// </summary>
    public OwnerIndex<TId, TOwnerId> AddOwnerIndex<TOwnerId>(string ownerSystemId, TOwnerId initialOwner = default)
        where TOwnerId : unmanaged, IEntityId<TOwnerId>
    {
        // The column first: the index reads it while it follows the present rows.
        var owners = AddColumn(ownerSystemId, initialOwner);
        var index = new OwnerIndex<TId, TOwnerId>(this, owners);
        AttachColumn(index);
        return index;
    }

    /// <summary>All or nothing: if a column cannot take the row, the table is left as it was.</summary>
    public TId Add()
    {
        // Before reserving: growing the id column would move it under the partitions that read it.
        EnsureNoOpenSection();
        var following = checked(NextId + 1);
        var id = TId.FromValue(NextId);

        _ids.ReserveRow();
        AddRow(Count);
        _ids.Append(id);

        NextId = following;
        return id;
    }

    /// <summary>For the import: adds rows with saved ids to an empty table and leaves the saved counter.</summary>
    internal void RestoreRows(ReadOnlySpan<TId> ids, long nextId)
    {
        foreach (var id in ids)
        {
            // Set before adding, so that the indexes that follow the row see the saved id.
            NextId = id.Value;
            Add();
        }

        NextId = nextId;
    }

    public TId IdAt(int row) => _ids[row];

    public bool TryGetRow(TId id, out int row)
    {
        var found = Ids.BinarySearch(new ById(id.Value));
        var isLive = found >= 0 && !IsRemoved(found);
        row = isLive ? found : 0;
        return isLive;
    }

    private protected override void RemoveKeys(ReadOnlySpan<bool> removed) => _ids.RemoveRows(removed);

    // Rows are only ever added at the end, so any column can follow this table.
    private protected override void AddRowToColumn(IAttachedColumn column, int row) => column.AppendRow();

    // For the indexes, which follow the table like columns: while a row is being added its id is not
    // written yet, and it is the next one.
    internal TId FollowedIdAt(int row) => row < _ids.Count ? _ids[row] : TId.FromValue(NextId);

    // Internal so tests can attach a column that fails on demand.
    internal void Attach(IAttachedColumn column) => AttachColumn(column);

    /// <summary>Searches ids in ascending order, as the id column and the owner indexes keep them.</summary>
    internal readonly struct ById(long value) : IComparable<TId>
    {
        public int CompareTo(TId other) => value.CompareTo(other.Value);
    }
}
