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
internal sealed record SiteContents(
    SiteId Id, SiteKind Kind, bool IsAvailable, ImmutableArray<Lot> Lots, ImmutableArray<Hold> Holds);

/// <summary>
/// The lots of every site and what is set aside of them. Sites are kept in ascending id and lots in the order of
/// their variant, so nothing depends on the order things happened in. A site holds at most one lot of a variant;
/// loads and works never join theirs with those of another because each is a site of its own (rule 4). Only
/// storages have reservations and commitments, and only they count as stock (rule 7).
/// </summary>
public sealed class ResourceSites
{
    private List<Site> _sites = [];

    // 0 means "none" (ADR-0006, D1), and an id is never reused.
    internal long NextId { get; private set; } = 1;

    internal StockIndex Stock { get; } = new();

    public IReadOnlyList<SiteId> Ids => [.. _sites.Select(site => site.Id)];

    public bool Exists(SiteId site) => IndexOf(site) >= 0;

    public SiteKind KindOf(SiteId site) => Find(site).Kind;

    public IReadOnlyList<Lot> LotsOf(SiteId site) => Find(site).Lots.AsReadOnly();

    /// <summary>Whether its owner lets what it holds be reserved.</summary>
    public bool IsAvailable(SiteId site) => Find(site).IsAvailable;

    public long ReservedAt(SiteId site, LotVariant variant) => throw new NotImplementedException();

    public long CommittedAt(SiteId site, LotVariant variant, CommitGroupId group) =>
        throw new NotImplementedException();

    internal SiteId Create(SiteKind kind)
    {
        var id = new SiteId(NextId);
        NextId = checked(NextId + 1);
        _sites.Add(new Site(id, kind));
        return id;
    }

    /// <summary>Throws <see cref="OverflowException"/>, changing nothing, if the lot of the site would not fit.</summary>
    internal void Deposit(SiteId site, Lot lot)
    {
        var holder = Find(site);
        var at = IndexOf(holder.Lots, lot.Variant);
        if (at >= 0)
        {
            // Joined before anything is touched, as it is what may overflow.
            var joined = holder.Lots[at].Join(lot);
            Count(holder, lot.Variant, -1);
            holder.Lots[at] = joined;
        }
        else
        {
            holder.Lots.Insert(~at, lot);
        }

        Count(holder, lot.Variant, 1);
    }

    /// <summary>
    /// Takes from what is neither reserved nor committed; false, changing nothing, if there is less than
    /// <paramref name="quantity"/> of that. A pile left empty ceases to exist; any other site stays for its owner to
    /// decide.
    /// </summary>
    internal bool TryWithdraw(SiteId site, LotVariant variant, long quantity, out Lot? withdrawn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        var holder = Find(site);
        if (FreeOf(holder, variant) < quantity)
        {
            withdrawn = null;
            return false;
        }

        Count(holder, variant, -1);
        withdrawn = Take(holder.Lots, IndexOf(holder.Lots, variant), quantity);
        Count(holder, variant, 1);
        if (holder.Kind == SiteKind.Pile && holder.Lots.Count == 0)
        {
            _sites.Remove(holder);
        }

        return true;
    }

    internal void SetAvailable(SiteId site, bool isAvailable)
    {
        var holder = Find(site);
        if (holder.Kind != SiteKind.Storage)
        {
            throw new InvalidOperationException($"Site {site.Value} is not a storage.");
        }

        holder.Lots.ForEach(lot => Count(holder, lot.Variant, -1));
        holder.IsAvailable = isAvailable;
        holder.Lots.ForEach(lot => Count(holder, lot.Variant, 1));
    }

    /// <summary>False unless the site is an available storage with that much neither reserved nor committed.</summary>
    internal bool TryReserve(SiteId site, LotVariant variant, long quantity)
    {
        var holder = Find(site);
        if (!holder.IsAvailable)
        {
            return false;
        }

        return TrySetAside(holder, variant, quantity, hold => hold.WithReserved(quantity));
    }

    /// <summary>False unless the site is a storage with that much neither reserved nor committed.</summary>
    internal bool TryCommit(SiteId site, LotVariant variant, CommitGroupId group, long quantity) =>
        TrySetAside(Find(site), variant, quantity, hold => hold.WithCommitted(group, quantity));

    internal ImmutableArray<SiteContents> Copy() =>
        [
            .. _sites.Select(site => new SiteContents(
                site.Id, site.Kind, site.IsAvailable, [.. site.Lots], [.. site.Holds])),
        ];

    /// <summary>Replaces everything with what a load has already checked. The totals wait for the rebuild.</summary>
    internal void Replace(long nextId, IEnumerable<SiteContents> sites)
    {
        _sites = [.. sites.Select(Site.From)];
        NextId = nextId;
        Stock.Clear();
    }

    internal void RebuildStock()
    {
        Stock.Clear();
        foreach (var site in _sites)
        {
            site.Lots.ForEach(lot => Count(site, lot.Variant, 1));
        }
    }

    private bool TrySetAside(Site holder, LotVariant variant, long quantity, Func<Hold, Hold> change)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (holder.Kind != SiteKind.Storage || FreeOf(holder, variant) < quantity)
        {
            return false;
        }

        Count(holder, variant, -1);
        holder.Put(change(holder.HoldOf(variant)));
        Count(holder, variant, 1);
        return true;
    }

    private static long FreeOf(Site site, LotVariant variant)
    {
        var at = IndexOf(site.Lots, variant);
        return at < 0 ? 0 : site.Lots[at].Quantity - site.HoldOf(variant).Total;
    }

    // Adds to the totals, or takes from them, what the storage has of the variant now.
    private void Count(Site site, LotVariant variant, int sign)
    {
        var at = IndexOf(site.Lots, variant);
        if (site.Kind == SiteKind.Storage && at >= 0)
        {
            Stock.Count(site.Lots[at], site.HoldOf(variant), site.IsAvailable, sign);
        }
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
        SortedSearch.IndexOf(lots, variant, static lot => lot.Variant);

    private int IndexOf(SiteId site) => SortedSearch.IndexOf(_sites, site, static entry => entry.Id);

    private Site Find(SiteId site)
    {
        var at = IndexOf(site);
        return at >= 0 ? _sites[at] : throw new KeyNotFoundException($"There is no site {site.Value}.");
    }

    private sealed class Site(SiteId id, SiteKind kind)
    {
        public SiteId Id { get; } = id;

        public SiteKind Kind { get; } = kind;

        public bool IsAvailable { get; set; } = true;

        public List<Lot> Lots { get; private init; } = [];

        /// <summary>In ascending variant, none of them empty.</summary>
        public List<Hold> Holds { get; private init; } = [];

        public static Site From(SiteContents contents) => new(contents.Id, contents.Kind)
        {
            IsAvailable = contents.IsAvailable,
            Lots = [.. contents.Lots],
            Holds = [.. contents.Holds],
        };

        public Hold HoldOf(LotVariant variant)
        {
            var at = IndexOfHold(variant);
            return at >= 0 ? Holds[at] : Hold.None(variant);
        }

        public void Put(Hold hold)
        {
            var at = IndexOfHold(hold.Variant);
            if (hold.IsEmpty)
            {
                if (at >= 0)
                {
                    Holds.RemoveAt(at);
                }
            }
            else if (at >= 0)
            {
                Holds[at] = hold;
            }
            else
            {
                Holds.Insert(~at, hold);
            }
        }

        private int IndexOfHold(LotVariant variant) =>
            SortedSearch.IndexOf(Holds, variant, static hold => hold.Variant);
    }
}
