using System;
using System.Runtime.CompilerServices;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// The contiguous values behind a column: <see cref="Count"/> rows of <see cref="Width"/> values
/// each. It grows by doubling and its capacity is not state (ADR-0006, D5).
/// </summary>
internal sealed class ColumnStorage<T>
    where T : struct
{
    // Technical value: it only decides when the first copies happen, never any result.
    private const int InitialCapacityRows = 4;

    private T[] _values = [];

    public ColumnStorage(int width = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        Width = width;
    }

    public int Width { get; }

    public int Count { get; private set; }

    public Span<T> Values => _values.AsSpan(0, Count * Width);

    /// <summary>The first value of a row, which is the whole row when the width is one.</summary>
    public ref T this[int row] => ref RowAt(row)[0];

    public Span<T> RowAt(int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Count);
        return _values.AsSpan(row * Width, Width);
    }

    /// <summary>Appends one row with every value set to <paramref name="value"/>.</summary>
    public void Append(T value)
    {
        if (Count * Width == _values.Length)
        {
            var capacityRows = Math.Max(InitialCapacityRows, checked(Count * 2));
            Array.Resize(ref _values, checked(capacityRows * Width));
        }

        Count++;
        RowAt(Count - 1).Fill(value);
    }

    /// <summary>
    /// Stable removal: survivors keep their relative order. The mask may be this storage's own
    /// values, because a row is never written before it has been read.
    /// </summary>
    public void RemoveRows(ReadOnlySpan<bool> removed)
    {
        var kept = 0;
        for (var row = 0; row < Count; row++)
        {
            if (!removed[row])
            {
                Move(row, kept);
                kept++;
            }
        }

        ReleaseRowsFrom(kept);
        Count = kept;
    }

    private void Move(int from, int to)
    {
        for (var offset = 0; offset < Width; offset++)
        {
            _values[(to * Width) + offset] = _values[(from * Width) + offset];
        }
    }

    // Old copies past the end would keep alive whatever their references point to.
    private void ReleaseRowsFrom(int firstFreeRow)
    {
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
        {
            Values[(firstFreeRow * Width)..].Clear();
        }
    }
}
