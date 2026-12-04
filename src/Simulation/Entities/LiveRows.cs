using System;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// The traversal of a table: rows in ascending order, skipping the ones marked for removal. Rows
/// may be marked while it runs, but adding or compacting makes its next step throw (ADR-0006, D5).
/// </summary>
public readonly ref struct LiveRows<TId>
    where TId : unmanaged, IEntityId<TId>
{
    private readonly EntityTable<TId> _table;

    internal LiveRows(EntityTable<TId> table) => _table = table;

    public LiveRowEnumerator<TId> GetEnumerator() => new(_table);
}

public ref struct LiveRowEnumerator<TId>
    where TId : unmanaged, IEntityId<TId>
{
    private readonly EntityTable<TId> _table;
    private readonly int _startVersion;

    internal LiveRowEnumerator(EntityTable<TId> table)
    {
        _table = table;
        _startVersion = table.StructureVersion;
        Current = -1;
    }

    public int Current { get; private set; }

    public bool MoveNext()
    {
        if (_table.StructureVersion != _startVersion)
        {
            throw new InvalidOperationException(
                "The table was added to or compacted during a traversal; do it after the traversal ends.");
        }

        while (++Current < _table.Count)
        {
            if (!_table.IsRemoved(Current))
            {
                return true;
            }
        }

        return false;
    }
}
