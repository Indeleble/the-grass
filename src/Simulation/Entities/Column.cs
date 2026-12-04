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
            ArgumentOutOfRangeException.ThrowIfNegative(row);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Count);
            return _values[row];
        }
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
