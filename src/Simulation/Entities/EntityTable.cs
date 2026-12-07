using System;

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

    public int BlockRows
    {
        get => throw new NotImplementedException();
        init => throw new NotImplementedException();
    }

    public int PartitionCount => throw new NotImplementedException();

    public (int Start, int End) PartitionRows(int partition) => throw new NotImplementedException();

    public StructuralChangeBuffer<TId, TAddition> BeginPartitionedChanges<TAddition>() =>
        throw new NotImplementedException();

    /// <summary>Like <see cref="RowTable.AddColumn"/>, with<paramref name="width"/> values per row.</summary>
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
        var following = checked(NextId + 1);
        var id = TId.FromValue(NextId);

        _ids.ReserveRow();
        AddRow(Count);
        _ids.Append(id);

        NextId = following;
        return id;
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
