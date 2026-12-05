using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

public sealed record ResourceDefinition : IContentRecord
{
    private ResourceDefinition()
    {
    }

    public ResourceUnit Unit { get; }

    public Mass MassPerUnit { get; }

    public ImmutableArray<string> Tags { get; init; }

    public ImmutableArray<ResourceAttributeDefinition> Attributes { get; init; }

    public static ResourceDefinition Create(string textId, string unitText, Mass massPerUnit) =>
        throw new NotImplementedException();

    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}
