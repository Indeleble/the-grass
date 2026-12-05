using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// A column of owner ids, such as the building of each post, with a derived index from an owner to
/// the ids of the rows that name it (ADR-0006, D3). The column is state, exported by its owner
/// through <see cref="Owners"/>; the index is neither hashed nor saved.
/// </summary>
/// <remarks>
/// <see cref="SetOwner"/> is the only write of the column, so the index cannot fall behind it. Like
/// the raw columns, the index keeps a marked row until the compaction. A span is only valid until the
/// next add, compaction or change of owner.
/// </remarks>
public sealed class OwnerIndex<TId, TOwnerId> : IAttachedColumn
    where TId : unmanaged, IEntityId<TId>
    where TOwnerId : unmanaged, IEntityId<TOwnerId>
{
    private readonly EntityTable<TId> _table;
    private readonly Column<TOwnerId> _owners;

    // The owner each row is indexed under: the column may have compacted before this index does.
    private readonly ColumnStorage<long> _indexedOwners = new();

    // Only ever looked up: its order is not defined. Each list is sorted by ascending id.
    private readonly Dictionary<long, List<TId>> _owned = [];

    internal OwnerIndex(EntityTable<TId> table, Column<TOwnerId> owners)
    {
        _table = table;
        _owners = owners;
        ReadOnlyView = new ReadOnlyOwnerIndex<TId, TOwnerId>(this);
    }

    public string OwnerSystemId => _owners.OwnerSystemId;

    /// <summary>The owner of each row, under the traversal rule of <see cref="Column{T}"/>.</summary>
    public ReadOnlyColumn<TOwnerId> Owners => _owners.ReadOnlyView;

    /// <summary>What a system that does not own the column sees of the index.</summary>
    public ReadOnlyOwnerIndex<TId, TOwnerId> ReadOnlyView { get; }

    /// <summary>Writes the owner of a row in the column and in the index; <c>default</c> is none.</summary>
    public void SetOwner(int row, TOwnerId owner)
    {
        var previous = _indexedOwners[row];
        if (previous != owner.Value)
        {
            var id = _table.IdAt(row);
            Link(owner.Value, id);
            Unlink(previous, id);
            _indexedOwners[row] = owner.Value;
        }

        _owners[row] = owner;
    }

    /// <summary>The ids owned, ascending; empty for <c>default</c> and for an owner of nothing.</summary>
    public ReadOnlySpan<TId> OwnedBy(TOwnerId owner) =>
        _owned.TryGetValue(owner.Value, out var ids) ? CollectionsMarshal.AsSpan(ids) : [];

    // The column was attached before this index, so it already holds the row.
    void IAttachedColumn.AppendRow()
    {
        var row = _indexedOwners.Count;
        var owner = _owners[row].Value;

        _indexedOwners.ReserveRow();
        Link(owner, _table.FollowedIdAt(row));
        _indexedOwners.Append(owner);
    }

    void IAttachedColumn.RemoveRows(ReadOnlySpan<bool> removed)
    {
        for (var row = 0; row < removed.Length; row++)
        {
            if (removed[row])
            {
                Unlink(_indexedOwners[row], _table.FollowedIdAt(row));
            }
        }

        _indexedOwners.RemoveRows(removed);
    }

    // All or nothing: a list that cannot take the id is left as it was.
    private void Link(long owner, TId id)
    {
        if (owner == 0)
        {
            return;
        }

        if (_owned.TryGetValue(owner, out var ids))
        {
            ids.Insert(~PositionOf(ids, id), id);
        }
        else
        {
            _owned.Add(owner, [id]);
        }
    }

    // An owner without rows leaves no entry, as in an index built from scratch.
    private void Unlink(long owner, TId id)
    {
        if (owner == 0)
        {
            return;
        }

        var ids = _owned[owner];
        ids.RemoveAt(PositionOf(ids, id));
        if (ids.Count == 0)
        {
            _owned.Remove(owner);
        }
    }

    private static int PositionOf(List<TId> ids, TId id) =>
        CollectionsMarshal.AsSpan(ids).BinarySearch(new EntityTable<TId>.ById(id.Value));
}

/// <summary>The queries of an <see cref="OwnerIndex{TId, TOwnerId}"/>, without the right to write.</summary>
public sealed class ReadOnlyOwnerIndex<TId, TOwnerId>
    where TId : unmanaged, IEntityId<TId>
    where TOwnerId : unmanaged, IEntityId<TOwnerId>
{
    private readonly OwnerIndex<TId, TOwnerId> _index;

    internal ReadOnlyOwnerIndex(OwnerIndex<TId, TOwnerId> index) => _index = index;

    public string OwnerSystemId => _index.OwnerSystemId;

    public ReadOnlyColumn<TOwnerId> Owners => _index.Owners;

    public ReadOnlySpan<TId> OwnedBy(TOwnerId owner) => _index.OwnedBy(owner);
}
