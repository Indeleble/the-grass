using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.Resources;

public readonly record struct SiteId(long Value) : IEntityId<SiteId>
{
    public static SiteId FromValue(long value) => new(value);

    public int CompareTo(SiteId other) => Value.CompareTo(other.Value);

    public static bool operator <(SiteId left, SiteId right) => left.CompareTo(right) < 0;

    public static bool operator >(SiteId left, SiteId right) => left.CompareTo(right) > 0;

    public static bool operator <=(SiteId left, SiteId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(SiteId left, SiteId right) => left.CompareTo(right) >= 0;
}

/// <summary>What holds an amount (rule 4). The values are saved, so they never change meaning.</summary>
public enum SiteKind : byte
{
    Storage = 1,
    Pile = 2,
    Transit = 3,
    Work = 4,
}

/// <summary>One site as it is copied out for the save and handed back by a load.</summary>
internal sealed record SiteContents(SiteId Id, SiteKind Kind, ImmutableArray<Lot> Lots);

/// <summary>
/// The lots of every site. Sites are kept in ascending id and lots in the order of their variant, so nothing depends
/// on the order things happened in. A site holds at most one lot of a variant; loads and works never join theirs with
/// those of another because each is a site of its own (rule 4).
/// </summary>
public sealed class ResourceSites
{
    private List<Site> _sites = [];

    // 0 means "none" (ADR-0006, D1), and an id is never reused.
    internal long NextId { get; private set; } = 1;

    public IReadOnlyList<SiteId> Ids => [.. _sites.Select(site => site.Id)];

    public bool Exists(SiteId site) => IndexOf(site) >= 0;

    public SiteKind KindOf(SiteId site) => Find(site).Kind;

    public IReadOnlyList<Lot> LotsOf(SiteId site) => Find(site).Lots.AsReadOnly();

    public bool IsAvailable(SiteId site) => throw new NotImplementedException();

    internal void SetAvailable(SiteId site, bool isAvailable) => throw new NotImplementedException();

    internal bool TryReserve(SiteId site, LotVariant variant, long quantity) => throw new NotImplementedException();

    internal bool TryCommit(SiteId site, LotVariant variant, CommitGroupId group, long quantity) =>
        throw new NotImplementedException();

    internal SiteId Create(SiteKind kind)
    {
        var id = new SiteId(NextId);
        NextId = checked(NextId + 1);
        _sites.Add(new Site(id, kind, []));
        return id;
    }

    /// <summary>Throws <see cref="OverflowException"/>, changing nothing, if the lot of the site would not fit.</summary>
    internal void Deposit(SiteId site, Lot lot)
    {
        var lots = Find(site).Lots;
        var at = IndexOf(lots, lot.Variant);
        if (at >= 0)
        {
            lots[at] = lots[at].Join(lot);
        }
        else
        {
            lots.Insert(~at, lot);
        }
    }

    /// <summary>
    /// False, changing nothing, if the site holds less than <paramref name="quantity"/>. A pile left empty ceases to
    /// exist; any other site stays for its owner to decide.
    /// </summary>
    internal bool TryWithdraw(SiteId site, LotVariant variant, long quantity, out Lot? withdrawn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        var holder = Find(site);
        var at = IndexOf(holder.Lots, variant);
        if (at < 0 || holder.Lots[at].Quantity < quantity)
        {
            withdrawn = null;
            return false;
        }

        withdrawn = Take(holder.Lots, at, quantity);
        if (holder.Kind == SiteKind.Pile && holder.Lots.Count == 0)
        {
            _sites.Remove(holder);
        }

        return true;
    }

    internal ImmutableArray<SiteContents> Copy() =>
        [.. _sites.Select(site => new SiteContents(site.Id, site.Kind, [.. site.Lots]))];

    /// <summary>Replaces everything with what a load has already checked.</summary>
    internal void Replace(long nextId, IEnumerable<SiteContents> sites)
    {
        _sites = [.. sites.Select(site => new Site(site.Id, site.Kind, [.. site.Lots]))];
        NextId = nextId;
    }

    private static Lot Take(List<Lot> lots, int at, long quantity)
    {
        var lot = lots[at];
        if (lot.Quantity == quantity)
        {
            lots.RemoveAt(at);
            return lot;
        }

        var (taken, left) = lot.Split(quantity);
        lots[at] = left;
        return taken;
    }

    private static int IndexOf(List<Lot> lots, LotVariant variant) =>
        Search(lots, variant, static lot => lot.Variant);

    private int IndexOf(SiteId site) => Search(_sites, site, static entry => entry.Id);

    // The index of the key in a list sorted by it, or the complement of where it would go.
    private static int Search<TItem, TKey>(List<TItem> items, TKey key, Func<TItem, TKey> keyOf)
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

    private Site Find(SiteId site)
    {
        var at = IndexOf(site);
        return at >= 0 ? _sites[at] : throw new KeyNotFoundException($"There is no site {site.Value}.");
    }

    private sealed record Site(SiteId Id, SiteKind Kind, List<Lot> Lots);
}
