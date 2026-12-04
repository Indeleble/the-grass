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

    public int Count => _ids.Count;

    /// <summary>State: an id is never reused, so the counter must be hashed and saved.</summary>
    public long NextId { get; private set; }

    /// <summary>The only traversal order: ascending row, which is ascending id.</summary>
    public ReadOnlySpan<TId> Ids => _ids.Rows;

    public TId Add()
    {
        var following = checked(NextId + 1);
        var id = TId.FromValue(NextId);
        _ids.Append(id);
        NextId = following;
        return id;
    }

    public TId IdAt(int row) => _ids[row];

    public int MarkedCount => throw new NotImplementedException();

    public LiveRows<TId> LiveRows => throw new NotImplementedException();

    public bool IsRemoved(int row) => throw new NotImplementedException();

    public void MarkRemoved(int row) => throw new NotImplementedException();

    public void Compact() => throw new NotImplementedException();

    public void EnsureNoMarkedRows() => throw new NotImplementedException();

    public bool TryGetRow(TId id, out int row)
    {
        var found = Ids.BinarySearch(new ById(id.Value));
        row = Math.Max(found, 0);
        return found >= 0;
    }

    private readonly struct ById(long value) : IComparable<TId>
    {
        public int CompareTo(TId other) => value.CompareTo(other.Value);
    }
}
