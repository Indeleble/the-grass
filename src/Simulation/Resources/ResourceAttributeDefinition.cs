using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Resources;

public abstract class ResourceAttributeDefinition
{
    private protected ResourceAttributeDefinition(string id) => Id = id;

    public string Id { get; }
}

public sealed class DiscreteAttributeDefinition : ResourceAttributeDefinition
{
    public DiscreteAttributeDefinition(string id, IEnumerable<string> values)
        : base(id) => throw new NotImplementedException();

    public ImmutableArray<string> Values { get; }
}

public sealed class ContinuousAttributeDefinition : ResourceAttributeDefinition
{
    public ContinuousAttributeDefinition(string id, double minimum, double maximum)
        : base(id) => throw new NotImplementedException();

    public double Minimum { get; }

    public double Maximum { get; }
}
