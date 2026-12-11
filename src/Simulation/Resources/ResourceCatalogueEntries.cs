using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

/// <summary>A tag of use of the catalogue. Its text id, the key of its entry, is all it has.</summary>
public sealed record ResourceTag : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
    }
}

/// <summary>An attribute the resources of the catalogue may declare, each one with its own values or range.</summary>
public sealed record ResourceAttributeKind : IContentRecord
{
    public required bool IsDiscrete { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(IsDiscrete ? 1 : 0);
    }
}
