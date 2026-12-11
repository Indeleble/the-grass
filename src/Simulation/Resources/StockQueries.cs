using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// A resource with some of its discrete values fixed; it matches every variant that agrees on them (rule 8).
/// </summary>
public sealed record StockFilter
{
    private const int Any = -1;

    private StockFilter(int resourceId, ImmutableArray<int> discrete)
    {
        ResourceId = resourceId;
        Discrete = discrete;
    }

    public int ResourceId { get; }

    /// <summary>The wanted value of each discrete attribute, in the order of the definition, or -1.</summary>
    private ImmutableArray<int> Discrete { get; }

    public static StockFilter Create(
        IContentTable<ResourceDefinition> resources,
        string resourceId,
        IReadOnlyList<(string Attribute, string Value)>? discrete = null)
    {
        var id = resources.IdOf(resourceId);
        var wanted = discrete ?? [];
        var attributes = resources.Get(id).Attributes.OfType<DiscreteAttributeDefinition>().ToArray();
        var values = attributes.Select(attribute => WantedIndex(attribute, wanted)).ToImmutableArray();
        if (values.Count(value => value != Any) != wanted.Count)
        {
            throw new ArgumentException(
                $"The filter names an attribute that '{resourceId}' does not have as discrete.", nameof(discrete));
        }

        return new StockFilter(id, values);
    }

    internal bool Matches(LotVariant variant) =>
        variant.ResourceId == ResourceId
        && Discrete.Select((value, index) => value == Any || variant.Discrete[index] == value).All(match => match);

    private static int WantedIndex(
        DiscreteAttributeDefinition attribute, IReadOnlyList<(string Attribute, string Value)> wanted)
    {
        var value = wanted.FirstOrDefault(entry => entry.Attribute == attribute.Id).Value;
        if (value is null)
        {
            return Any;
        }

        var index = attribute.Values.IndexOf(value, StringComparer.Ordinal);
        return index >= 0
            ? index
            : throw new ArgumentException($"'{value}' is not a value of '{attribute.Id}'.", nameof(wanted));
    }
}

/// <summary>What the colony has in its storages (F3). Whatever travels, is in a work or lies loose never counts.</summary>
public sealed class StockQueries
{
    private readonly StockIndex _index;

    internal StockQueries(StockIndex index) => _index = index;

    /// <summary>E: everything stored.</summary>
    public long Total(StockFilter filter) => Sum(filter, variant => variant.Stored);

    public long Reserved(StockFilter filter) => Sum(filter, variant => variant.Reserved);

    public long Committed(StockFilter filter) => Sum(filter, variant => variant.Committed);

    /// <summary>E_libre: neither reserved nor committed, available or not.</summary>
    public long Free(StockFilter filter) =>
        Sum(filter, variant => variant.Stored - variant.Reserved - variant.Committed);

    public long Reservable(StockFilter filter) => Sum(filter, variant => variant.Reservable);

    /// <summary>What a consumer of the group may reserve: what anyone may, and what the group has committed.</summary>
    public long Reservable(StockFilter filter, CommitGroupId group) =>
        Sum(filter, variant => variant.Reservable + variant.CommittedTo(group));

    private long Sum(StockFilter filter, Func<VariantStock, Int128> amount)
    {
        Int128 sum = 0;
        foreach (var variant in _index.Variants)
        {
            if (filter.Matches(variant.Variant))
            {
                sum += amount(variant);
            }
        }

        return checked((long)sum);
    }
}
