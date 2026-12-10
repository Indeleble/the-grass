using System;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// What the view reads of one step (ADR-0010 D1). It is sealed after phase 7: from then on nobody writes it.
/// </summary>
public sealed class StepPublication
{
    /// <summary>Step the content comes from; zero before the first one.</summary>
    public long Step => throw new NotImplementedException();

    /// <summary>Oldest step in it; lower than <see cref="Step"/> only when steps were merged.</summary>
    public long FirstStep => throw new NotImplementedException();

    /// <summary>Rows of one section, in the order they were written; empty if nobody wrote any.</summary>
    public ReadOnlySpan<T> Rows<T>()
        where T : unmanaged => throw new NotImplementedException();
}
