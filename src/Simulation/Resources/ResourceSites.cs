using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.World.Terrain;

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
    SiteId Id, SiteKind Kind, bool IsAvailable, ImmutableArray<Lot> Lots, ImmutableArray<Hold> Holds, CellIndex Cell);

/// <summary>
/// The lots of every site and what is set aside of them. Sites are kept in ascending id and lots in the order of
/// their variant, so nothing depends on the order things happened in. A site holds at most one lot of a variant;
/// loads and works never join theirs with those of another because each is a site of its own (rule 4). Only
/// storages have reservations and commitments, and only they count as stock (rule 7).
/// </summary>
public sealed class ResourceSites
{
    private readonly LoosePiles _piles = new();
    private List<Site> _sites = [];

    public ResourceSites(IResourceAudit audit)
    {
        ArgumentNullException.ThrowIfNull(audit);
        Audit = audit;
    }

    // 0 means "none" (ADR-0006, D1), and an id is never reused.
    internal long NextId { get; private set; } = 1;

    internal StockIndex Stock { get; } = new();

    /// <summary>What entries and exits report to.</summary>
    public IResourceAudit Audit { get; }

    public IReadOnlyList<SiteId> Ids => [.. _sites.Select(site => site.Id)];

    public bool Exists(SiteId site) => IndexOf(site) >= 0;

    public SiteKind KindOf(SiteId site) => Find(site).Kind;

    public IReadOnlyList<Lot> LotsOf(SiteId site) => Find(site).Lots.AsReadOnly();

    /// <summary>Whether its owner lets what it holds be reserved.</summary>
    public bool IsAvailable(SiteId site) => Find(site).IsAvailable;

    public long ReservedAt(SiteId site, LotVariant variant) => Find(site).HoldOf(variant).Reserved;

    public long CommittedAt(SiteId site, LotVariant variant, CommitGroupId group) =>
        Find(site).HoldOf(variant).CommittedBy(group);

    /// <summary>The loose pile of the cell, if it has one.</summary>
    public SiteId? PileAt(CellIndex cell) => _piles.At(cell);

    public CellIndex CellOf(SiteId pile)
    {
        var holder = Find(pile);
        return holder.Kind == SiteKind.Pile
            ? holder.Cell
            : throw new InvalidOperationException($"Site {pile.Value} is not a pile.");
    }

    /// <summary>
    /// Leaves the lot in the pile of the cell, making one if there is none: any amount makes a pile. Whether the cell
    /// is free is for whoever drops it to say (rule 9).
    /// </summary>
    internal SiteId DropOnPile(CellIndex cell, Lot lot)
    {
        var pile = _piles.At(cell) ?? CreatePile(cell);
        Deposit(pile, lot);
        return pile;
    }

    /// <summary>An empty pile, which only lasts until what makes it lands. Throws if the cell already has one.</summary>
    internal SiteId CreatePile(CellIndex cell)
    {
        // The table refuses a taken cell before an id is spent.
        _piles.Add(cell, new SiteId(NextId));
        return Add(SiteKind.Pile, cell);
    }

    internal bool IsStorage(SiteId site) => Exists(site) && KindOf(site) == SiteKind.Storage;

    /// <summary>Whether amounts there may be reserved or committed: a storage, or a load that carries them.</summary>
    internal bool KeepsSetAside(SiteId site) =>
        Exists(site) && KindOf(site) is SiteKind.Storage or SiteKind.Transit;

    internal Hold HoldAt(SiteId site, LotVariant variant) => Find(site).HoldOf(variant);

    /// <summary>Everything the site has of the variant, set aside or not.</summary>
    internal long AmountAt(SiteId site, LotVariant variant)
    {
        var holder = Find(site);
        var at = IndexOf(holder.Lots, variant);
        return at < 0 ? 0 : holder.Lots[at].Quantity;
    }

    /// <summary>The part of what is set aside of a lot that taking a reserved amount of a group carries.</summary>
    internal Hold ReservationPart(SiteId site, LotVariant variant, long quantity, CommitGroupId group)
    {
        var fromCommitted = Math.Min(quantity, HoldAt(site, variant).TakenFrom(group));
        return Hold.None(variant).WithReserved(quantity).WithFromCommitted(group, fromCommitted);
    }

    /// <summary>Takes a part of what is set aside of a lot out of the site, leaving the lot as it is.</summary>
    internal void Unset(SiteId site, Hold part) => SetAside(Find(site), part.Variant, hold => hold.Minus(part));

    /// <summary>Only on a lot that has that much free.</summary>
    internal void Reset(SiteId site, Hold part) => SetAside(Find(site), part.Variant, hold => hold.Plus(part));

    /// <summary>What the site has of the variant that is neither reserved nor committed.</summary>
    internal long FreeAt(SiteId site, LotVariant variant) => FreeOf(Find(site), variant);

    /// <summary>A site that is not a pile: a pile is of a cell, and only <see cref="DropOnPile"/> makes one.</summary>
    internal SiteId Create(SiteKind kind) =>
        kind == SiteKind.Pile
            ? throw new ArgumentException("A pile is made by dropping a lot on a cell.", nameof(kind))
            : Add(kind, default);

    private SiteId Add(SiteKind kind, CellIndex cell)
    {
        var id = new SiteId(NextId);
        NextId = checked(NextId + 1);
        _sites.Add(new Site(id, kind, cell));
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
    /// <paramref name="quantity"/> of that. A pile or a load left empty ceases to exist; any other site stays for its
    /// owner to decide.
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
        if (holder.Kind is SiteKind.Pile or SiteKind.Transit && holder.Lots.Count == 0)
        {
            Remove(holder);
        }

        return true;
    }

    /// <summary>Takes out of the game a site that holds nothing any more, as its owner asks.</summary>
    internal void Retire(SiteId site)
    {
        var holder = Find(site);
        if (holder.Lots.Count != 0)
        {
            throw new InvalidOperationException($"Site {site.Value} still holds something.");
        }

        Remove(holder);
    }

    private void Remove(Site holder)
    {
        // Only a pile is in the table of cells: the cell of any other site says nothing and would name cell 0.
        if (holder.Kind == SiteKind.Pile)
        {
            _piles.Remove(holder.Cell);
        }

        _sites.Remove(holder);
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
    internal bool TryReserve(SiteId site, LotVariant variant, long quantity) =>
        Reserve(site, variant, quantity, ReservationMode.AllOrNothing, default) == quantity;

    /// <summary>
    /// Reserves for a consumer of <paramref name="group"/>, 0 for none, and returns how much it got: never more than
    /// the group may reserve here, and nothing outside an available storage.
    /// </summary>
    internal long Reserve(
        SiteId site, LotVariant variant, long quantity, ReservationMode mode, CommitGroupId group)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        var holder = Find(site);
        if (holder.Kind != SiteKind.Storage || !holder.IsAvailable)
        {
            return 0;
        }

        var committed = holder.HoldOf(variant).CommittedBy(group);
        var grant = ReservationGrant.Of(quantity, committed, FreeOf(holder, variant), mode);
        if (grant.Total > 0)
        {
            SetAside(holder, variant, hold => hold
                .WithReserved(grant.Total)
                .WithCommitted(group, -grant.FromCommitted)
                .WithFromCommitted(group, grant.FromCommitted));
        }

        return grant.Total;
    }

    /// <summary>What a consumer of the group may cancel: what came from its commitment and what came from free.</summary>
    internal bool CanUnreserve(SiteId site, LotVariant variant, long quantity, CommitGroupId group)
    {
        var hold = Find(site).HoldOf(variant);
        return quantity <= hold.TakenFrom(group) + hold.ReservedFromFree;
    }

    /// <summary>Only after <see cref="CanUnreserve"/>.</summary>
    internal void Unreserve(SiteId site, LotVariant variant, long quantity, CommitGroupId group)
    {
        var holder = Find(site);
        var toCommitment = Math.Min(quantity, holder.HoldOf(variant).TakenFrom(group));
        SetAside(holder, variant, hold => hold
            .WithReserved(-quantity)
            .WithCommitted(group, toCommitment)
            .WithFromCommitted(group, -toCommitment));
    }

    /// <summary>False unless the site is a storage with that much neither reserved nor committed.</summary>
    internal bool TryCommit(SiteId site, LotVariant variant, CommitGroupId group, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        var holder = Find(site);
        if (holder.Kind != SiteKind.Storage || FreeOf(holder, variant) < quantity)
        {
            return false;
        }

        SetAside(holder, variant, hold => hold.WithCommitted(group, quantity));
        return true;
    }

    /// <summary>Only when the group has that much committed here.</summary>
    internal void ReleaseCommitment(SiteId site, LotVariant variant, CommitGroupId group, long quantity) =>
        SetAside(Find(site), variant, hold => hold.WithCommitted(group, -quantity));

    internal ImmutableArray<SiteContents> Copy() =>
        [
            .. _sites.Select(site => new SiteContents(
                site.Id, site.Kind, site.IsAvailable, [.. site.Lots], [.. site.Holds], site.Cell)),
        ];

    /// <summary>Replaces everything with what a load has already checked. The totals wait for the rebuild.</summary>
    internal void Replace(long nextId, IEnumerable<SiteContents> sites)
    {
        _sites = [.. sites.Select(Site.From)];
        NextId = nextId;
        Stock.Clear();
        _piles.Clear();
        foreach (var site in _sites.Where(site => site.Kind == SiteKind.Pile))
        {
            _piles.Add(site.Cell, site.Id);
        }

        // The account is not saved: at the boundary of a step it equals what the sites hold (F4).
        Audit.Restart(_sites.SelectMany(site => site.Lots));
    }

    internal void RebuildStock()
    {
        Stock.Clear();
        foreach (var site in _sites)
        {
            site.Lots.ForEach(lot => Count(site, lot.Variant, 1));
        }
    }

    private void SetAside(Site holder, LotVariant variant, Func<Hold, Hold> change)
    {
        Count(holder, variant, -1);
        holder.Put(change(holder.HoldOf(variant)));
        Count(holder, variant, 1);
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

    private sealed class Site(SiteId id, SiteKind kind, CellIndex cell)
    {
        public SiteId Id { get; } = id;

        public SiteKind Kind { get; } = kind;

        /// <summary>Where a pile lies; it says nothing of any other site.</summary>
        public CellIndex Cell { get; } = cell;

        public bool IsAvailable { get; set; } = true;

        public List<Lot> Lots { get; private init; } = [];

        /// <summary>In ascending variant, none of them empty.</summary>
        public List<Hold> Holds { get; private init; } = [];

        public static Site From(SiteContents contents) => new(contents.Id, contents.Kind, contents.Cell)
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
