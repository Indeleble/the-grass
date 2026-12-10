using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// What the view reads of one step (ADR-0010 D1). It is sealed after phase 7: from then on nobody writes it.
/// </summary>
public sealed class StepPublication
{
    // One column per row type, so that a new section needs no change here and its values are always copies.
    private readonly Dictionary<Type, IPublicationColumn> _columns = [];

    // Closed until a step opens it, so that nothing is written outside phase 7.
    private bool _sealed = true;

    internal StepPublication()
    {
    }

    /// <summary>Step the content comes from; zero before the first one.</summary>
    public long Step { get; private set; }

    /// <summary>Oldest step in it; lower than <see cref="Step"/> only when steps were merged.</summary>
    public long FirstStep { get; private set; }

    /// <summary>Rows of one section, in the order they were written; empty if nobody wrote any.</summary>
    public ReadOnlySpan<T> Rows<T>()
        where T : unmanaged =>
        _columns.TryGetValue(typeof(T), out var column) ? ((PublicationColumn<T>)column).Rows : [];

    /// <summary>Events of one type, of every step in it, in step order.</summary>
    public ReadOnlySpan<T> Events<T>()
        where T : unmanaged => throw new NotImplementedException();

    internal void Open(long step)
    {
        foreach (var column in _columns.Values)
        {
            column.Clear();
        }

        Step = step;
        FirstStep = step;
        _sealed = false;
    }

    internal void Add<T>(in T row)
        where T : unmanaged
    {
        // Checked in every build: it costs one branch and a write into a sealed publication is always a defect.
        if (_sealed)
        {
            throw new InvalidOperationException($"The publication of step {Step} is sealed and cannot be written.");
        }

        if (!_columns.TryGetValue(typeof(T), out var column))
        {
            column = new PublicationColumn<T>();
            _columns.Add(typeof(T), column);
        }

        ((PublicationColumn<T>)column).Add(in row);
    }

    internal void Seal() => _sealed = true;
}
