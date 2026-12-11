using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>The typed presentation data of a load, which the simulation never receives (ADR-0007, Decision 11).</summary>
public sealed class PresentationData
{
    public IReadOnlyDictionary<string, object> Tables => throw new System.NotImplementedException();
}
