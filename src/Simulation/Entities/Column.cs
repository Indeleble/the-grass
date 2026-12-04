using System;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// One contiguous column of a table. It grows by doubling and its capacity is not state
/// (ADR-0006, D5).
/// </summary>
internal sealed class Column<T>
    where T : struct
{
    // Technical value: it only decides when the first copies happen, never any result.
    private const int InitialCapacity = 4;

    private T[] _values = [];

    public int Count { get; private set; }

    public ReadOnlySpan<T> Rows => _values.AsSpan(0, Count);

    public T this[int row]
    {
        get
        {
            ThrowIfOutside(row);
            return _values[row];
        }

        set
        {
            ThrowIfOutside(row);
            _values[row] = value;
        }
    }

    /// <summary>
    /// Stable removal: survivors keep their relative order. The mask may be this column's own rows,
    /// because a row is never written before it has been read.
    /// </summary>
    public void RemoveRows(ReadOnlySpan<bool> removed)
    {
        var kept = 0;
        for (var row = 0; row < Count; row++)
        {
            if (!removed[row])
            {
                _values[kept] = _values[row];
                kept++;
            }
        }

        Count = kept;
    }

    private void ThrowIfOutside(int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Count);
    }

    public void Append(T value)
    {
        if (Count == _values.Length)
        {
            Array.Resize(ref _values, Math.Max(InitialCapacity, checked(Count * 2)));
        }

        _values[Count] = value;
        Count++;
    }
}
