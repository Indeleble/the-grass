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

    private readonly Action? _beforeGrowth;
    private T[] _values = [];

    /// <param name="width">Values per row.</param>
    /// <param name="beforeGrowth">For tests: runs before the capacity grows, so that growth can fail.</param>
    public ColumnStorage(int width = 1, Action? beforeGrowth = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        Width = width;
        _beforeGrowth = beforeGrowth;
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
        // Not InsertAt(Count): every column of a new row comes here, and going through the move of an
        // empty tail made an append about 1.5 to 2 times as expensive (measured in story entidades 015).
        ReserveRow();
        Count++;
        RowAt(Count - 1).Fill(value);
    }

    /// <summary>
    /// Makes room for one more row without adding it. Whoever writes several storages at once
    /// reserves in all of them first, so that a failed allocation leaves none of them changed.
    /// </summary>
    public void ReserveRow()
    {
        // Not ReserveRows(1): its checked arithmetic made an append of a flag about 15 % dearer than the
        // direct write (measured in story rejilla 014).
        if (Count * Width == _values.Length)
        {
            Grow(checked(Count + 1));
        }
    }

    /// <summary>Makes room for <paramref name="rows"/> more rows without adding them.</summary>
    public void ReserveRows(int rows)
    {
        var needed = checked(Count + rows);
        if (checked(needed * Width) > _values.Length)
        {
            Grow(needed);
        }
    }

    private void Grow(int neededRows)
    {
        _beforeGrowth?.Invoke();
        var capacityRows = Math.Max(neededRows, Math.Max(InitialCapacityRows, checked(Count * 2)));
        Array.Resize(ref _values, checked(capacityRows * Width));
    }

    /// <summary>
    /// Inserts one row at <paramref name="row"/>, which may be <see cref="Count"/>; that row and the
    /// following ones move one place up.
    /// </summary>
    public void InsertAt(int row, T value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(row, Count);
        ReserveRow();
        Count++;
        Values[(row * Width)..^Width].CopyTo(Values[((row + 1) * Width)..]);
        RowAt(row).Fill(value);
    }

    /// <summary>Removes consecutive rows; the following ones move down keeping their order.</summary>
    public void RemoveRange(int firstRow, int rowCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(firstRow);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(firstRow, Count);
        ArgumentOutOfRangeException.ThrowIfNegative(rowCount);
        // Compared against what is left, so that a huge count cannot overflow the sum.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rowCount, Count - firstRow);
        Values[((firstRow + rowCount) * Width)..].CopyTo(Values[(firstRow * Width)..]);
        ReleaseRowsFrom(Count - rowCount);
        Count -= rowCount;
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
