using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace TheGrass.Simulation.Resources;

/// <summary>A group that keeps an amount for itself (rule 7): an order, a batch or a group of paths.</summary>
public readonly record struct CommitGroupId(long Value);

/// <summary>What a group has committed in one storage of one variant.</summary>
internal readonly record struct GroupAmount(CommitGroupId Group, long Quantity);

/// <summary>
/// What is set aside of the lot of one variant in one storage: reserved, and committed by group. It never changes.
/// Reserved plus committed is never above the lot. A reservation has no identity of its own; what is kept of it is
/// how much of the reserved amount came out of each commitment, so that cancelling gives it back (rule 8).
/// </summary>
/// <param name="Committed">In ascending group, each above zero.</param>
/// <param name="FromCommitted">The part of <paramref name="Reserved"/> taken from each group, ordered likewise.</param>
internal sealed record Hold(
    LotVariant Variant,
    long Reserved,
    ImmutableArray<GroupAmount> Committed,
    ImmutableArray<GroupAmount> FromCommitted)
{
    public static Hold None(LotVariant variant) => new(variant, 0, [], []);

    public long CommittedTotal => Committed.Sum(amount => amount.Quantity);

    public long Total => Reserved + CommittedTotal;

    public long ReservedFromFree => Reserved - FromCommitted.Sum(amount => amount.Quantity);

    public bool IsEmpty => Reserved == 0 && Committed.IsEmpty;

    public long CommittedBy(CommitGroupId group) => Of(Committed, group);

    public long TakenFrom(CommitGroupId group) => Of(FromCommitted, group);

    public Hold WithReserved(long change) => this with { Reserved = checked(Reserved + change) };

    public Hold WithCommitted(CommitGroupId group, long change) =>
        this with { Committed = Changed(Committed, group, change) };

    public Hold WithFromCommitted(CommitGroupId group, long change) =>
        this with { FromCommitted = Changed(FromCommitted, group, change) };

    private static long Of(ImmutableArray<GroupAmount> amounts, CommitGroupId group) =>
        amounts.FirstOrDefault(amount => amount.Group == group).Quantity;

    private static ImmutableArray<GroupAmount> Changed(
        ImmutableArray<GroupAmount> amounts, CommitGroupId group, long change)
    {
        if (change == 0)
        {
            return amounts;
        }

        var quantity = checked(Of(amounts, group) + change);
        var others = amounts.Where(amount => amount.Group != group);
        if (quantity != 0)
        {
            others = others.Append(new GroupAmount(group, quantity));
        }

        return [.. others.OrderBy(amount => amount.Group.Value)];
    }
}

/// <summary>The totals of one variant over every storage.</summary>
internal sealed class VariantStock(LotVariant variant)
{
    private readonly SortedList<long, Int128> _committedWhereAvailable = [];

    public LotVariant Variant { get; } = variant;

    public Int128 Stored { get; private set; }

    public Int128 Reserved { get; private set; }

    public Int128 Committed { get; private set; }

    /// <summary>What anyone may reserve: neither reserved nor committed, in an available storage.</summary>
    public Int128 Reservable { get; private set; }

    public Int128 CommittedTo(CommitGroupId group) => _committedWhereAvailable.GetValueOrDefault(group.Value);

    /// <summary>Adds the share of one storage, or takes it away with a <paramref name="sign"/> of -1.</summary>
    public void Count(long stored, Hold hold, bool isAvailable, int sign)
    {
        Stored += sign * (Int128)stored;
        Reserved += sign * (Int128)hold.Reserved;
        Committed += sign * (Int128)hold.CommittedTotal;
        if (!isAvailable)
        {
            return;
        }

        Reservable += sign * (Int128)(stored - hold.Total);
        foreach (var amount in hold.Committed)
        {
            var total = CommittedTo(amount.Group) + (sign * (Int128)amount.Quantity);
            if (total == 0)
            {
                _committedWhereAvailable.Remove(amount.Group.Value);
            }
            else
            {
                _committedWhereAvailable[amount.Group.Value] = total;
            }
        }
    }
}

/// <summary>
/// Totals by variant, kept up to date as storages change so that no query walks the sites (ADR-0015). It is derived:
/// it is neither hashed nor saved, and a load rebuilds it.
/// </summary>
internal sealed class StockIndex
{
    private readonly List<VariantStock> _variants = [];

    /// <summary>In ascending variant.</summary>
    public IReadOnlyList<VariantStock> Variants => _variants;

    public void Clear() => _variants.Clear();

    public void Count(Lot lot, Hold hold, bool isAvailable, int sign)
    {
        var at = SortedSearch.IndexOf(_variants, lot.Variant, static entry => entry.Variant);
        if (at < 0)
        {
            at = ~at;
            _variants.Insert(at, new VariantStock(lot.Variant));
        }

        _variants[at].Count(lot.Quantity, hold, isAvailable, sign);

        // Reserved and committed are never above what is stored, so with nothing stored everything is zero.
        if (_variants[at].Stored == 0)
        {
            _variants.RemoveAt(at);
        }
    }
}

internal static class SortedSearch
{
    /// <summary>The index of the key in a list sorted by it, or the complement of where it would go.</summary>
    public static int IndexOf<TItem, TKey>(List<TItem> items, TKey key, Func<TItem, TKey> keyOf)
        where TKey : IComparable<TKey>
    {
        var low = 0;
        var high = items.Count - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            var order = keyOf(items[middle]).CompareTo(key);
            if (order == 0)
            {
                return middle;
            }

            (low, high) = order < 0 ? (middle + 1, high) : (low, middle - 1);
        }

        return ~low;
    }
}
