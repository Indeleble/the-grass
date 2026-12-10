using System;

namespace TheGrass.Simulation.Publication;

/// <summary>The only way to write into a publication. Values are copied, never referenced.</summary>
public sealed class PublicationWriter
{
    private readonly PublicationPool _pool;

    internal PublicationWriter(PublicationPool pool) => _pool = pool;

    /// <summary>
    /// Appends a copy of <paramref name="row"/> to the state rows of its type. Throws
    /// <see cref="InvalidOperationException"/> if the publication is sealed.
    /// </summary>
    public void Add<T>(in T row)
        where T : unmanaged => _pool.Writing.Add(in row);

    /// <summary>
    /// Appends something that happened in this step. Unlike a row, which is state and is replaced by the next step,
    /// it is kept when steps are merged. Throws <see cref="InvalidOperationException"/> if the publication is sealed.
    /// </summary>
    public void AddEvent<T>(in T row)
        where T : unmanaged => _pool.Writing.AddEvent(in row);
}
