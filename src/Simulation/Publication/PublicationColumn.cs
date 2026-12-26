using System;

namespace TheGrass.Simulation.Publication;

internal interface IPublicationColumn
{
    void Clear();
}

/// <summary>
/// Rows of one section of a publication, in a reused array that only grows (ADR-0010 «Interfaces»): a span cannot be
/// a field of a class, so it is built from the array and the count on each read.
/// </summary>
internal sealed class PublicationColumn<T> : IPublicationColumn
    where T : unmanaged
{
    private T[] _rows = [];
    private int _count;
    private string? _owner;

    public ReadOnlySpan<T> Rows => new(_rows, 0, _count);

    public int Count => _count;

    /// <summary>The rows, to put them in publication order before the publication is sealed.</summary>
    public Span<T> Writable => new(_rows, 0, _count);

    /// <summary>
    /// Keeps the rows of two publishers from being read as those of one. Throws
    /// <see cref="InvalidOperationException"/> if another one has written since it was cleared.
    /// </summary>
    public void Claim(string publisherId)
    {
        _owner ??= publisherId;
        if (!string.Equals(_owner, publisherId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"State publishers '{_owner}' and '{publisherId}' both write rows of type {typeof(T).Name}, "
                + "which the view could not tell apart.");
        }
    }

    public void Add(in T row)
    {
        if (_count == _rows.Length)
        {
            Array.Resize(ref _rows, Math.Max(1, _rows.Length * 2));
        }

        _rows[_count] = row;
        _count++;
    }

    public void Clear()
    {
        _count = 0;
        _owner = null;
    }
}
