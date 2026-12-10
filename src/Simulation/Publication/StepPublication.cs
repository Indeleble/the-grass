using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// What the view reads of one step, or of several merged ones (ADR-0010 D1 and D2). It is sealed after phase 7: from
/// then on nobody writes it until the view gives it back, and after that nobody reads it until it is taken again.
/// </summary>
public sealed class StepPublication
{
    // One column per row type, so that a new section needs no change here and its values are always copies. State and
    // events are kept apart because merging replaces the first and keeps the second.
    private readonly Dictionary<Type, IPublicationColumn> _state = [];
    private readonly Dictionary<Type, IPublicationColumn> _events = [];

    // Closed until a step opens it, so that nothing is written outside phase 7.
    private bool _sealed = true;

    private bool _released;
    private long _step;
    private long _firstStep;

    internal StepPublication()
    {
    }

    /// <summary>Newest step in it.</summary>
    public long Step => Readable(_step);

    /// <summary>Oldest step in it; lower than <see cref="Step"/> only when steps were merged.</summary>
    public long FirstStep => Readable(_firstStep);

    /// <summary>
    /// State rows of one type at <see cref="Step"/>, in the order they were written; empty if nobody wrote any.
    /// </summary>
    public ReadOnlySpan<T> Rows<T>()
        where T : unmanaged => Column<T>(_state);

    /// <summary>Events of one type, of every step in it, in step order.</summary>
    public ReadOnlySpan<T> Events<T>()
        where T : unmanaged => Column<T>(_events);

    /// <summary>Immutable objects of one type referenced at <see cref="Step"/>, in the order they were shared.</summary>
    public ReadOnlySpan<TSnapshot> Shared<TSnapshot>()
        where TSnapshot : SharedSnapshot => throw new NotImplementedException();

    /// <summary>Dirty chunks of every step in it, by layer and chunk index.</summary>
    public ChunkDeltaSet Chunks => throw new NotImplementedException();

    internal void Open(long step)
    {
        Clear(_events);
        Merge(step);
        _firstStep = step;
    }

    /// <summary>Opens it again for a later step without losing what has not reached the view.</summary>
    internal void Merge(long step)
    {
        Clear(_state);
        _step = step;
        _sealed = false;
    }

    internal void Add<T>(in T row)
        where T : unmanaged => Append(_state, in row);

    internal void AddEvent<T>(in T row)
        where T : unmanaged => Append(_events, in row);

    internal void Seal() => _sealed = true;

    internal void AllowReading() => _released = false;

    internal void ForbidReading() => _released = true;

    private static void Clear(Dictionary<Type, IPublicationColumn> columns)
    {
        foreach (var column in columns.Values)
        {
            column.Clear();
        }
    }

    private ReadOnlySpan<T> Column<T>(Dictionary<Type, IPublicationColumn> columns)
        where T : unmanaged =>
        Readable(columns).TryGetValue(typeof(T), out var column) ? ((PublicationColumn<T>)column).Rows : [];

    // Every read goes through here, so that a reference kept after Release is caught (ADR-0010 guidelines).
    private TValue Readable<TValue>(TValue value) =>
        _released
            ? throw new InvalidOperationException("The publication was released and cannot be read.")
            : value;

    private void Append<T>(Dictionary<Type, IPublicationColumn> columns, in T row)
        where T : unmanaged
    {
        // Checked in every build: it costs one branch and a write into a sealed publication is always a defect.
        if (_sealed)
        {
            throw new InvalidOperationException($"The publication of step {_step} is sealed and cannot be written.");
        }

        if (!columns.TryGetValue(typeof(T), out var column))
        {
            column = new PublicationColumn<T>();
            columns.Add(typeof(T), column);
        }

        ((PublicationColumn<T>)column).Add(in row);
    }
}
