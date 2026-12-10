using System;

namespace TheGrass.Simulation.Publication;

/// <summary>The only way to write into a publication. Values are copied, never referenced.</summary>
public sealed class PublicationWriter
{
    private readonly StepPublication _target;

    internal PublicationWriter(StepPublication target) => _target = target;

    /// <summary>
    /// Appends a copy of <paramref name="row"/> to the section of its type. Throws
    /// <see cref="InvalidOperationException"/> if the publication is sealed.
    /// </summary>
    public void Add<T>(in T row)
        where T : unmanaged => _target.Add(in row);

    /// <summary>
    /// Appends something that happened in this step. Unlike a row, which is state and is replaced by the next step,
    /// it is kept when steps are merged.
    /// </summary>
    public void AddEvent<T>(in T row)
        where T : unmanaged => throw new NotImplementedException();
}
