using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

/// <summary>An attribute a resource declares: discrete values split variants, continuous ones are mixed.</summary>
public abstract class ResourceAttributeDefinition
{
    private protected ResourceAttributeDefinition(string id) => Id = id;

    public string Id { get; }

    internal abstract void WriteCanonical(ContentHashWriter writer);
}

public sealed class DiscreteAttributeDefinition : ResourceAttributeDefinition
{
    // Written before the fields so that the two kinds of attribute never hash alike.
    private const long Kind = 1;

    public DiscreteAttributeDefinition(string id, IEnumerable<string> values)
        : base(id) => Values = values.ToImmutableArray().Sort(StringComparer.Ordinal);

    /// <summary>The closed list of values, in ordinal order.</summary>
    public ImmutableArray<string> Values { get; }

    internal override void WriteCanonical(ContentHashWriter writer)
    {
        writer.WriteInteger(Kind);
        writer.WriteText(Id);
        writer.WriteInteger(Values.Length);
        foreach (var value in Values)
        {
            writer.WriteText(value);
        }
    }
}

public sealed class ContinuousAttributeDefinition(string id, double minimum, double maximum)
    : ResourceAttributeDefinition(id)
{
    private const long Kind = 2;

    public double Minimum { get; } = minimum;

    public double Maximum { get; } = maximum;

    internal override void WriteCanonical(ContentHashWriter writer)
    {
        writer.WriteInteger(Kind);
        writer.WriteText(Id);
        writer.WriteDouble(Minimum);
        writer.WriteDouble(Maximum);
    }
}
