using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using static TheGrass.Simulation.Resources.ResourceCommandFields;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// Writes a <see cref="LotVariant"/> by the text ids of its resource, of each discrete attribute and its value, and
/// of each continuous attribute carried, never by the load integers (ADR-0012, TD-378): the same variant reads back
/// whatever order the content was loaded in. Attributes go in the order of the definition, which is ordinal.
/// </summary>
public sealed class LotVariantCodec(IContentTable<ResourceDefinition> resources)
{
    /// <summary>What of a variant names nothing in the content, or null.</summary>
    public string? FlawOf(LotVariant variant)
    {
        if (!resources.Contains(variant.ResourceId))
        {
            return $"the resource {variant.ResourceId}";
        }

        var definition = resources.Get(variant.ResourceId);
        return !variant.Discrete.IsDefault && !variant.Continuous.IsDefault
            && AreDiscreteNamed(definition, variant.Discrete)
            && AreContinuousInOrder(definition, variant.Continuous.AsSpan())
                ? null
                : $"a variant of '{resources.TextIdOf(variant.ResourceId)}'";
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> on a variant that names nothing in the content.</summary>
    public void Write(LotVariant variant, ICanonicalWriter writer)
    {
        if (FlawOf(variant) is { } flaw)
        {
            throw Unnamed(flaw);
        }

        var definition = resources.Get(variant.ResourceId);
        writer.Write(resources.TextIdOf(variant.ResourceId));
        var discrete = DiscreteOf(definition);
        writer.WriteCount(discrete.Length);
        for (var at = 0; at < discrete.Length; at++)
        {
            writer.Write(discrete[at].Id);
            writer.Write(discrete[at].Values[variant.Discrete[at]]);
        }

        writer.WriteCount(variant.Continuous.Length);
        foreach (var attribute in variant.Continuous)
        {
            writer.Write(definition.Attributes[attribute].Id);
        }
    }

    public LotVariant Read(ICanonicalReader reader)
    {
        var resource = ReadResource(reader);
        var definition = resources.Get(resource);
        return new LotVariant(resource, ReadDiscrete(reader, DiscreteOf(definition)), ReadContinuous(reader, definition));
    }

    private static bool AreDiscreteNamed(ResourceDefinition definition, ImmutableArray<int> values)
    {
        var discrete = DiscreteOf(definition);
        return values.Length == discrete.Length
            && discrete.Select((attribute, at) => (uint)values[at] < (uint)attribute.Values.Length).All(named => named);
    }

    private static bool AreContinuousInOrder(ResourceDefinition definition, ReadOnlySpan<int> continuous)
    {
        var previous = -1;
        foreach (var attribute in continuous)
        {
            if (attribute <= previous || attribute >= definition.Attributes.Length
                || definition.Attributes[attribute] is not ContinuousAttributeDefinition)
            {
                return false;
            }

            previous = attribute;
        }

        return true;
    }

    private int ReadResource(ICanonicalReader reader)
    {
        var textId = reader.ReadString();
        try
        {
            return resources.IdOf(textId);
        }
        catch (KeyNotFoundException error)
        {
            throw Corrupt($"this game has no resource '{textId}'", error);
        }
    }

    private static ImmutableArray<int> ReadDiscrete(ICanonicalReader reader, DiscreteAttributeDefinition[] discrete)
    {
        Require(reader.ReadCount() == discrete.Length, "a variant does not give every discrete attribute");
        var values = ImmutableArray.CreateBuilder<int>(discrete.Length);
        foreach (var attribute in discrete)
        {
            var id = reader.ReadString();
            Require(id == attribute.Id, $"'{attribute.Id}' was expected, not '{id}'");
            var value = reader.ReadString();
            var index = attribute.Values.IndexOf(value, StringComparer.Ordinal);
            Require(index >= 0, $"'{value}' is not a value of '{attribute.Id}'");
            values.Add(index);
        }

        return values.MoveToImmutable();
    }

    private static ImmutableArray<int> ReadContinuous(ICanonicalReader reader, ResourceDefinition definition)
    {
        var carried = ImmutableArray.CreateBuilder<int>(reader.ReadCount());
        for (var at = 0; at < carried.Capacity; at++)
        {
            var id = reader.ReadString();
            var index = IndexOfContinuous(definition, id);
            Require(index >= 0, $"'{id}' is not a continuous attribute of the resource");
            Require(at == 0 || index > carried[at - 1], "the continuous attributes are out of order");
            carried.Add(index);
        }

        return carried.MoveToImmutable();
    }

    private static int IndexOfContinuous(ResourceDefinition definition, string id)
    {
        for (var index = 0; index < definition.Attributes.Length; index++)
        {
            if (definition.Attributes[index] is ContinuousAttributeDefinition attribute && attribute.Id == id)
            {
                return index;
            }
        }

        return -1;
    }

    private static DiscreteAttributeDefinition[] DiscreteOf(ResourceDefinition definition) =>
        [.. definition.Attributes.OfType<DiscreteAttributeDefinition>()];
}
