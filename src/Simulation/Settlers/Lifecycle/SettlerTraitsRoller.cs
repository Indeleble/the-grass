using System;
using System.Collections.Generic;
using System.Numerics;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The three traits fixed when a sheet is created.</summary>
public readonly record struct SettlerTraits(Sex Sex, Orientation Orientation, NameRef Name);

/// <summary>
/// Rolls sex, orientation and name of a new settler, in that order and each by its own key, so the result
/// of an id never depends on the order in which settlers are created (ciclo-de-vida, rules 12 and 12b).
/// </summary>
public sealed class SettlerTraitsRoller
{
    private readonly KeyedRandom _random;
    private readonly LifecycleRollPurposes _purposes;
    private readonly Ratio _femaleProbability;
    private readonly SettlerNames _names;

    // The three weights scaled to whole numbers over one denominator, so the draw is exact.
    private readonly ulong _heterosexualWeight;
    private readonly ulong _homosexualWeight;
    private readonly ulong _totalWeight;

    public SettlerTraitsRoller(
        KeyedRandom random, LifecycleRollPurposes purposes, LifecycleDefinition definition, SettlerNames names)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(purposes);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(names);
        _random = random;
        _purposes = purposes;
        _names = names;
        _femaleProbability = definition.FemaleProbability;

        var weights = definition.Orientation;
        var denominator = LeastCommonMultiple(
            weights.Heterosexual.Denominator, weights.Homosexual.Denominator, weights.Bisexual.Denominator);
        _heterosexualWeight = ScaledWeight(weights.Heterosexual, denominator);
        _homosexualWeight = ScaledWeight(weights.Homosexual, denominator);
        _totalWeight = checked(_heterosexualWeight + _homosexualWeight + ScaledWeight(weights.Bisexual, denominator));
    }

    public SettlerTraits Roll(SettlerId id)
    {
        var sex = RollSex(id);
        var orientation = RollOrientation(id);
        return new SettlerTraits(sex, orientation, RollName(id, sex, orientation));
    }

    private static ulong ScaledWeight(Ratio weight, long denominator) =>
        checked((ulong)(weight.Numerator * (denominator / weight.Denominator)));

    private static long LeastCommonMultiple(long first, long second, long third) =>
        LeastCommonMultiple(LeastCommonMultiple(first, second), third);

    private static long LeastCommonMultiple(long left, long right) =>
        checked(left / (long)BigInteger.GreatestCommonDivisor(left, right) * right);

    private static RollKey KeyOf(RollPurpose purpose, SettlerId id) => new(purpose, (ulong)id.Value);

    private Sex RollSex(SettlerId id) =>
        _random.Chance(
            KeyOf(_purposes.ForSex, id), (ulong)_femaleProbability.Numerator, (ulong)_femaleProbability.Denominator)
            ? Sex.Female
            : Sex.Male;

    // The order of the weights is the one of the data: heterosexual, homosexual, bisexual.
    private Orientation RollOrientation(SettlerId id)
    {
        var roll = _random.Below(KeyOf(_purposes.ForOrientation, id), _totalWeight);
        if (roll < _heterosexualWeight)
        {
            return Orientation.Heterosexual;
        }

        return roll < _heterosexualWeight + _homosexualWeight ? Orientation.Homosexual : Orientation.Bisexual;
    }

    private NameRef RollName(SettlerId id, Sex sex, Orientation orientation)
    {
        var list = ListFor(sex, orientation);
        var size = (ulong)NamesOf(list).Count;
        return new NameRef(list, (int)_random.Below(KeyOf(_purposes.ForName, id), size));
    }

    // A heterosexual settler takes a name of their sex; any other orientation takes a neutral one.
    private static NameList ListFor(Sex sex, Orientation orientation) =>
        orientation != Orientation.Heterosexual ? NameList.Neutral
        : sex == Sex.Female ? NameList.Female
        : NameList.Male;

    private IReadOnlyList<string> NamesOf(NameList list) => list switch
    {
        NameList.Female => _names.Female,
        NameList.Male => _names.Male,
        _ => _names.Neutral,
    };
}
