using System;

namespace TheGrass.Simulation.Publication;

/// <summary>The only way to write into a publication. Values are copied, never referenced.</summary>
public sealed class PublicationWriter
{
    /// <summary>
    /// Appends a copy of <paramref name="row"/> to the section of its type. Throws
    /// <see cref="InvalidOperationException"/> if the publication is sealed.
    /// </summary>
    public void Add<T>(in T row)
        where T : unmanaged => throw new NotImplementedException();
}
