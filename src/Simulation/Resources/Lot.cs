using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// What makes two lots the same one when they meet in a site: the resource, the value of every discrete attribute and
/// which continuous attributes are carried. Earth without soil carries no organic matter, so it never joins earth
/// with soil (rule 4).
/// </summary>
/// <param name="ResourceId">The load integer of the resource, which follows the ordinal order of its text id.</param>
/// <param name="Discrete">The index of the value of each discrete attribute, in the order of the definition.</param>
/// <param name="Continuous">The indexes, in the definition, of the continuous attributes carried; ascending.</param>
public readonly record struct LotVariant(
    int ResourceId, ImmutableArray<int> Discrete, ImmutableArray<int> Continuous)
    : IComparable<LotVariant>
{
    public bool Equals(LotVariant other) => CompareTo(other) == 0;

    // Only as wide as the resource: System.HashCode is seeded per process and forbidden in the simulation.
    public override int GetHashCode() => ResourceId;

    // The vectors of the default value are not set: a span of them is empty, so it compares like any other.
    public int CompareTo(LotVariant other)
    {
        var order = ResourceId.CompareTo(other.ResourceId);
        order = order != 0 ? order : Discrete.AsSpan().SequenceCompareTo(other.Discrete.AsSpan());
        return order != 0 ? order : Continuous.AsSpan().SequenceCompareTo(other.Continuous.AsSpan());
    }

    public static bool operator <(LotVariant left, LotVariant right) => left.CompareTo(right) < 0;

    public static bool operator >(LotVariant left, LotVariant right) => left.CompareTo(right) > 0;

    public static bool operator <=(LotVariant left, LotVariant right) => left.CompareTo(right) <= 0;

    public static bool operator >=(LotVariant left, LotVariant right) => left.CompareTo(right) >= 0;
}

/// <summary>
/// An amount of one variant of a resource (rule 4). It never changes: joining and splitting make new lots. A
/// continuous attribute is kept as the exact sum of amount times value, so its mean is only divided out when read.
/// </summary>
public sealed class Lot
{
    /// <summary>
    /// Values of continuous attributes are whole thousandths. A technical constant of the representation, not balance:
    /// it keeps the sums exact and leaves room for 9e15 minimum units in one lot.
    /// </summary>
    public const long ValueScale = 1_000;

    private readonly ResourceDefinition _definition;

    private Lot(ResourceDefinition definition, LotVariant variant, long quantity, ImmutableArray<Int128> sums)
    {
        _definition = definition;
        Variant = variant;
        Quantity = quantity;
        Sums = sums;
    }

    public LotVariant Variant { get; }

    /// <summary>In the minimum units of the unit of the resource; always above zero.</summary>
    public long Quantity { get; }

    /// <summary>Σ q·a of each continuous attribute, in the order of <see cref="LotVariant.Continuous"/>.</summary>
    internal ImmutableArray<Int128> Sums { get; }

    /// <summary>A lot of one resource; every discrete attribute needs a value, the continuous ones are optional.</summary>
    public static Lot Create(
        IContentTable<ResourceDefinition> resources,
        string resourceId,
        long quantity,
        IReadOnlyList<(string Attribute, string Value)>? discrete = null,
        IReadOnlyList<(string Attribute, long Thousandths)>? continuous = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        var sums = (continuous ?? [])
            .Select(value => (value.Attribute, Sum: (Int128)value.Thousandths * quantity))
            .ToArray();
        return FromSums(resources, resources.IdOf(resourceId), quantity, discrete ?? [], sums);
    }

    public bool Carries(string attributeId) => PositionOf(attributeId) >= 0;

    public Int128 SumOf(string attributeId)
    {
        var position = PositionOf(attributeId);
        return position >= 0
            ? Sums[position]
            : throw new KeyNotFoundException($"The lot does not carry the attribute '{attributeId}'.");
    }

    /// <summary>The mean of the attribute, weighted by amount (F1).</summary>
    public Ratio ValueOf(string attributeId)
    {
        var sum = SumOf(attributeId);
        var weight = (Int128)Quantity * ValueScale;
        var divisor = GreatestCommonDivisor(Int128.Abs(sum), weight);
        return new Ratio(checked((long)(sum / divisor)), checked((long)(weight / divisor)));
    }

    /// <summary>Rebuilds a lot from the sums it was saved with, with the same checks as a new one.</summary>
    internal static Lot FromSums(
        IContentTable<ResourceDefinition> resources,
        int resourceId,
        long quantity,
        IReadOnlyList<(string Attribute, string Value)> discrete,
        IReadOnlyList<(string Attribute, Int128 Sum)> continuous)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        var definition = resources.Get(resourceId);
        var values = DiscreteIndexes(definition, discrete);
        var carried = ContinuousSums(definition, quantity, continuous);
        var variant = new LotVariant(resourceId, values, [.. carried.Select(entry => entry.Attribute)]);
        return new Lot(definition, variant, quantity, [.. carried.Select(entry => entry.Sum)]);
    }

    /// <summary>
    /// The lot of a variant in load integers, as a command carries it, with the same checks as a new one; null if
    /// there can be no such lot.
    /// </summary>
    internal static Lot? TryFromVariant(
        IContentTable<ResourceDefinition> resources, LotVariant variant, long quantity, ImmutableArray<Int128> sums)
    {
        if (variant.ResourceId < 0 || variant.ResourceId >= resources.Count)
        {
            return null;
        }

        var definition = resources.Get(variant.ResourceId);
        var attributes = definition.Attributes.OfType<DiscreteAttributeDefinition>().ToArray();
        if (!IndexesExist(definition, attributes, variant) || sums.Length != variant.Continuous.Length)
        {
            return null;
        }

        var discrete = attributes
            .Select((attribute, index) => (attribute.Id, attribute.Values[variant.Discrete[index]]))
            .ToArray();
        var continuous = variant.Continuous
            .Select((attribute, position) => (definition.Attributes[attribute].Id, sums[position]))
            .ToArray();
        try
        {
            // Continuous indexes out of order would build a variant other than the one named.
            var lot = FromSums(resources, variant.ResourceId, quantity, discrete, continuous);
            return lot.Variant == variant ? lot : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static bool IndexesExist(
        ResourceDefinition definition, DiscreteAttributeDefinition[] discrete, LotVariant variant) =>
        variant.Discrete.Length == discrete.Length
        && discrete.Select((attribute, index) => (uint)variant.Discrete[index] < (uint)attribute.Values.Length)
            .All(exists => exists)
        && variant.Continuous.All(index => (uint)index < (uint)definition.Attributes.Length);

    /// <summary>The discrete values and continuous sums as text, for the save.</summary>
    internal IEnumerable<(string Attribute, string Value)> DiscreteValues() =>
        _definition.Attributes
            .OfType<DiscreteAttributeDefinition>()
            .Select((attribute, index) => (attribute.Id, attribute.Values[Variant.Discrete[index]]));

    internal IEnumerable<(string Attribute, Int128 Sum)> ContinuousSums() =>
        Variant.Continuous.Select((attribute, position) => (_definition.Attributes[attribute].Id, Sums[position]));

    /// <summary>Both lots must be of the same variant. Throws <see cref="OverflowException"/> if they do not fit.</summary>
    internal Lot Join(Lot other)
    {
        var quantity = checked(Quantity + other.Quantity);
        var sums = Sums.Zip(other.Sums, (mine, theirs) => checked(mine + theirs)).ToImmutableArray();
        return new Lot(_definition, Variant, quantity, sums);
    }

    /// <summary>
    /// Splits into two lots whose sums add up to these: the remainder of each division stays in what is left.
    /// </summary>
    internal (Lot Taken, Lot Left) Split(long quantity)
    {
        var taken = Sums.Select(sum => ShareOf(sum, quantity)).ToImmutableArray();
        var left = Sums.Zip(taken, (sum, part) => sum - part).ToImmutableArray();
        return (
            new Lot(_definition, Variant, quantity, taken),
            new Lot(_definition, Variant, Quantity - quantity, left));
    }

    // In two parts so that no product leaves the Int128: the remainder and the amount are both below 2^63.
    private Int128 ShareOf(Int128 sum, long quantity)
    {
        var (whole, rest) = Int128.DivRem(sum, Quantity);
        return (whole * quantity) + (rest * quantity / Quantity);
    }

    private int PositionOf(string attributeId)
    {
        for (var position = 0; position < Variant.Continuous.Length; position++)
        {
            if (_definition.Attributes[Variant.Continuous[position]].Id == attributeId)
            {
                return position;
            }
        }

        return -1;
    }

    private static ImmutableArray<int> DiscreteIndexes(
        ResourceDefinition definition, IReadOnlyList<(string Attribute, string Value)> discrete)
    {
        var attributes = definition.Attributes.OfType<DiscreteAttributeDefinition>().ToArray();
        if (discrete.Count != attributes.Length)
        {
            throw new ArgumentException("A lot needs one value for every discrete attribute.", nameof(discrete));
        }

        return [.. attributes.Select(attribute => IndexOfValue(attribute, discrete))];
    }

    private static int IndexOfValue(
        DiscreteAttributeDefinition attribute, IReadOnlyList<(string Attribute, string Value)> discrete)
    {
        var value = discrete.FirstOrDefault(entry => entry.Attribute == attribute.Id).Value;
        var index = value is null ? -1 : attribute.Values.IndexOf(value, StringComparer.Ordinal);
        return index >= 0
            ? index
            : throw new ArgumentException($"'{value}' is not a value of '{attribute.Id}'.", nameof(discrete));
    }

    private static (int Attribute, Int128 Sum)[] ContinuousSums(
        ResourceDefinition definition, long quantity, IReadOnlyList<(string Attribute, Int128 Sum)> continuous)
    {
        var carried = continuous.Select(entry => ContinuousSum(definition, quantity, entry)).ToArray();
        Array.Sort(carried, (left, right) => left.Attribute.CompareTo(right.Attribute));
        if (carried.Select(entry => entry.Attribute).Distinct().Count() != carried.Length)
        {
            throw new ArgumentException("A continuous attribute is repeated.", nameof(continuous));
        }

        return carried;
    }

    private static (int Attribute, Int128 Sum) ContinuousSum(
        ResourceDefinition definition, long quantity, (string Attribute, Int128 Sum) entry)
    {
        for (var index = 0; index < definition.Attributes.Length; index++)
        {
            if (definition.Attributes[index] is ContinuousAttributeDefinition attribute
                && attribute.Id == entry.Attribute)
            {
                RejectOutOfRange(attribute, quantity, entry.Sum);
                return (index, entry.Sum);
            }
        }

        throw new ArgumentException(
            $"'{entry.Attribute}' is not a continuous attribute of the resource.", nameof(entry));
    }

    private static void RejectOutOfRange(ContinuousAttributeDefinition attribute, long quantity, Int128 sum)
    {
        var lowest = (Int128)(long)Math.Ceiling(attribute.Minimum * ValueScale) * quantity;
        var highest = (Int128)(long)Math.Floor(attribute.Maximum * ValueScale) * quantity;
        if (sum < lowest || sum > highest)
        {
            throw new ArgumentException(
                $"The value of '{attribute.Id}' is outside {attribute.Minimum} to {attribute.Maximum}.", nameof(sum));
        }
    }

    private static Int128 GreatestCommonDivisor(Int128 first, Int128 second)
    {
        while (second != 0)
        {
            (first, second) = (second, first % second);
        }

        return first;
    }
}
