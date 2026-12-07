using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// The adds and removals of a section by partitions of a table, one buffer per partition (ADR-0006,
/// D7). While it is open the table cannot change its rows, so partitions may run on any thread and in
/// any order. <see cref="Apply"/> ends the section; disposing without it discards the changes.
/// </summary>
public sealed class StructuralChangeBuffer<TId, TAddition> : IDisposable
    where TId : unmanaged, IEntityId<TId>
{
    private readonly EntityTable<TId> _table;
    private readonly PartitionChanges<TAddition>[] _partitions;
    private bool _isOpen = true;

    internal StructuralChangeBuffer(EntityTable<TId> table)
    {
        _table = table;
        _partitions = new PartitionChanges<TAddition>[table.PartitionCount];
        for (var partition = 0; partition < _partitions.Length; partition++)
        {
            _partitions[partition] = new PartitionChanges<TAddition>(table.Count);
        }

        table.BeginSection();
    }

    /// <summary>The buffer of one partition; only the thread that runs the partition writes it.</summary>
    public PartitionChanges<TAddition> this[int partition]
    {
        get
        {
            EnsureOpen();
            ArgumentOutOfRangeException.ThrowIfNegative(partition);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(partition, _partitions.Length);
            return _partitions[partition];
        }
    }

    /// <summary>
    /// Removes and compacts, then adds, taking the partitions in order and each one in the order of
    /// its calls, so the new ids do not depend on the threads. <paramref name="onAdded"/> receives the
    /// row of each new entity, to write its columns.
    /// </summary>
    public void Apply(Action<int, TAddition> onAdded)
    {
        ArgumentNullException.ThrowIfNull(onAdded);
        EnsureOpen();
        Close();

        RemoveRequestedRows();
        AddRequestedRows(onAdded);
    }

    public void Dispose()
    {
        if (_isOpen)
        {
            Close();
        }
    }

    private void RemoveRequestedRows()
    {
        foreach (var partition in _partitions)
        {
            foreach (var row in partition.Removals)
            {
                _table.MarkRemoved(row);
            }
        }

        _table.Compact();
    }

    private void AddRequestedRows(Action<int, TAddition> onAdded)
    {
        foreach (var partition in _partitions)
        {
            foreach (var addition in partition.Additions)
            {
                _table.Add();
                onAdded(_table.Count - 1, addition);
            }
        }
    }

    private void EnsureOpen()
    {
        if (!_isOpen)
        {
            throw new InvalidOperationException("The section of these changes has already ended.");
        }
    }

    private void Close()
    {
        _isOpen = false;
        foreach (var partition in _partitions)
        {
            partition.Close();
        }

        _table.EndSection();
    }
}

/// <summary>
/// What one partition asks to change. A partition walks its rows in ascending order, so the order of
/// its calls is the order of the rows that make them.
/// </summary>
public sealed class PartitionChanges<TAddition>
{
    private readonly int _tableRows;
    private readonly List<int> _removals = [];
    private readonly List<TAddition> _additions = [];
    private bool _isClosed;

    internal PartitionChanges(int tableRows) => _tableRows = tableRows;

    internal List<int> Removals => _removals;

    internal List<TAddition> Additions => _additions;

    /// <summary>Asks to remove a row of the table; asking twice is a single removal.</summary>
    public void MarkRemoved(int row)
    {
        EnsureOpen();
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, _tableRows);
        _removals.Add(row);
    }

    /// <summary>Asks for a new entity; its id is issued when the changes are applied.</summary>
    public void Add(TAddition addition)
    {
        EnsureOpen();
        _additions.Add(addition);
    }

    internal void Close() => _isClosed = true;

    private void EnsureOpen()
    {
        if (_isClosed)
        {
            throw new InvalidOperationException("The section of this partition has already ended.");
        }
    }
}
