using System;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// One contiguous column of a table. It grows by doubling and its capacity is not state
/// (ADR-0006, D5).
/// </summary>
public sealed class Column<T>
    where T : struct
{
    // Technical value: it only decides when the first copies happen, never any result.
    private const int InitialCapacity = 4;

    private T[] _values = [];

    internal Column()
    {
    }

    public string OwnerSystemId => throw new NotImplementedException();

    public ReadOnlyColumn<T> ReadOnlyView => throw new NotImplementedException();

    public int Count { get; private set; }

    public Span<T> Rows => _values.AsSpan(0, Count);

    public ref T this[int row]
    {
        get
        {
            ThrowIfOutside(row);
            return ref _values[row];
        }
    }

    /// <summary>
    /// Stable removal: survivors keep their relative order. The mask may be this column's own rows,
    /// because a row is never written before it has been read.
    /// </summary>
    internal void RemoveRows(ReadOnlySpan<bool> removed)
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

    internal void Append(T value)
    {
        if (Count == _values.Length)
        {
            Array.Resize(ref _values, Math.Max(InitialCapacity, checked(Count * 2)));
        }

        _values[Count] = value;
        Count++;
    }
}

public sealed class ReadOnlyColumn<T>
    where T : struct
{
    internal ReadOnlyColumn()
    {
    }

    public string OwnerSystemId => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    public ReadOnlySpan<T> Rows => throw new NotImplementedException();

    public ref readonly T this[int row] => throw new NotImplementedException();
}
