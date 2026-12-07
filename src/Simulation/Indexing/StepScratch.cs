using System;

namespace TheGrass.Simulation.Indexing;

/// <summary>
/// Working memory of one process, reused from step to step (ADR-0015, D9). It is not state: the
/// process calls <see cref="Reset"/> when its step starts and never reads what an earlier one left.
/// </summary>
public sealed class StepScratch<T>
    where T : unmanaged
{
    private T[] _buffer = [];
    private int _used;

    /// <summary>A zeroed span of its own, valid until the next <see cref="Reset"/>.</summary>
    public Span<T> Rent(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        if (length > _buffer.Length - _used)
        {
            // The spans already rented keep the old array; the new one holds the whole step next time.
            _buffer = new T[Math.Max(checked(_used + length), _buffer.Length * 2)];
        }

        var rented = _buffer.AsSpan(_used, length);
        rented.Clear();
        _used += length;
        return rented;
    }

    public void Reset() => _used = 0;
}
