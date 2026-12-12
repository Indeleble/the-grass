using System;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Resources;

/// <summary>Writes a <see cref="LotVariant"/> by the text ids of its resource and attributes (ADR-0012, TD-378).</summary>
public sealed class LotVariantCodec
{
    public LotVariantCodec(IContentTable<ResourceDefinition> resources) => throw new NotImplementedException();

    public void Write(LotVariant variant, ICanonicalWriter writer) => throw new NotImplementedException();

    public LotVariant Read(ICanonicalReader reader) => throw new NotImplementedException();
}
