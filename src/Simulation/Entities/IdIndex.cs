using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// Derived index from id to row for tables looked up often (ADR-0006, D3). The table keeps it up to
/// date like a column, and attaching one to a table with rows builds it from them. It is not state:
/// it is neither hashed nor saved.
/// </summary>
public sealed class IdIndex<TId> : IAttachedColumn
    where TId : unmanaged, IEntityId<TId>
{
    private readonly EntityTable<TId> _table;

    // Keyed by the raw value and only ever looked up: its order is not defined.
    private readonly Dictionary<long, int> _rows = [];

    internal IdIndex(EntityTable<TId> table) => _table = table;

    /// <summary>Number of indexed rows, including the ones marked for removal.</summary>
    public int Count => _rows.Count;

    /// <summary>Answers like <see cref="EntityTable{TId}.TryGetRow"/>, without searching.</summary>
    public bool TryGetRow(TId id, out int row)
    {
        var isLive = _rows.TryGetValue(id.Value, out var found) && !_table.IsRemoved(found);
        row = isLive ? found : 0;
        return isLive;
    }

    // Ids are unique, so the entries are as many as the rows already followed.
    void IAttachedColumn.AppendRow()
    {
        var row = _rows.Count;
        _rows.Add(_table.FollowedIdAt(row).Value, row);
    }

    void IAttachedColumn.RemoveRows(ReadOnlySpan<bool> removed)
    {
        var kept = 0;
        for (var row = 0; row < removed.Length; row++)
        {
            var id = _table.FollowedIdAt(row).Value;
            if (removed[row])
            {
                _rows.Remove(id);
                continue;
            }

            if (kept != row)
            {
                _rows[id] = kept;
            }

            kept++;
        }
    }
}
