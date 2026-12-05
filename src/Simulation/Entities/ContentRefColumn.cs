using System;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Entities;

/// <summary>Canonical export of a column of content references (ADR-0006, D8).</summary>
public static class ContentRefColumn
{
    public static void Write<TContent>(
        ICanonicalWriter writer, ReadOnlySpan<int> references, IContentTable<TContent> content) =>
        throw new NotImplementedException();
}
