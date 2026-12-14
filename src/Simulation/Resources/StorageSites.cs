using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// What the owner of storages may do to their sites: the amounts stay with resources. Only command handlers are given
/// it.
/// </summary>
public interface IStorageSites : IOwnerWriteAccess
{
    /// <summary>A new storage, empty.</summary>
    SiteId Create();

    /// <summary>Takes out of the game a storage that holds nothing.</summary>
    void Retire(SiteId site);

    bool Exists(SiteId site);

    /// <summary>What the site has of the variant that is neither reserved nor committed.</summary>
    long FreeAt(SiteId site, LotVariant variant);

    /// <summary>What may be reserved there now: what is free, and nothing if the storage is not available.</summary>
    long ReservableAt(SiteId site, LotVariant variant);

    /// <summary>Every lot of the resource that some available storage lets be reserved, by ascending site and then
    /// variant. It walks the sites, so it is not for what runs every step.</summary>
    IReadOnlyList<(SiteId Site, LotVariant Variant)> ReservableLotsOf(int resourceId);

    /// <summary>Sets aside for a consumer an amount no greater than <see cref="ReservableAt"/>.</summary>
    void Reserve(SiteId site, LotVariant variant, long quantity);

    /// <summary>Sets aside for a consumer of a group, taking what the group committed there before anything free.
    /// </summary>
    void Reserve(SiteId site, LotVariant variant, long quantity, CommitGroupId group);

    /// <summary>Gives back an amount set aside for a consumer of no group.</summary>
    void Unreserve(SiteId site, LotVariant variant, long quantity);

    /// <summary>Gives back an amount set aside for a consumer of a group, to its commitment what came from it.
    /// </summary>
    void Unreserve(SiteId site, LotVariant variant, long quantity, CommitGroupId group);

    /// <summary>Keeps a free amount for a group: nobody else may reserve it.</summary>
    void Commit(SiteId site, LotVariant variant, CommitGroupId group, long quantity);

    /// <summary>Frees an amount the group has committed there.</summary>
    void ReleaseCommitment(SiteId site, LotVariant variant, CommitGroupId group, long quantity);

    /// <summary>Moves a free amount from a site to another; nothing enters nor leaves the game.</summary>
    void Move(SiteId source, SiteId destination, LotVariant variant, long quantity);

    /// <summary>A lot that enters the game at a storage, and its account.</summary>
    void Enter(SiteId site, Lot lot);
}

public sealed class StorageSites(ResourceState state) : IStorageSites
{
    public SiteId Create() => state.Sites.Create(SiteKind.Storage);

    public void Retire(SiteId site) => state.Sites.Retire(site);

    public bool Exists(SiteId site) => state.Sites.Exists(site);

    public long FreeAt(SiteId site, LotVariant variant) => state.Sites.FreeAt(site, variant);

    public long ReservableAt(SiteId site, LotVariant variant) =>
        state.Sites.IsAvailable(site) ? state.Sites.FreeAt(site, variant) : 0;

    public IReadOnlyList<(SiteId Site, LotVariant Variant)> ReservableLotsOf(int resourceId) =>
    [
        .. from site in state.Sites.Ids
           where state.Sites.KindOf(site) == SiteKind.Storage
           from lot in state.Sites.LotsOf(site)
           where lot.Variant.ResourceId == resourceId && ReservableAt(site, lot.Variant) > 0
           select (site, lot.Variant),
    ];

    public void Reserve(SiteId site, LotVariant variant, long quantity)
    {
        if (!state.Sites.TryReserve(site, variant, quantity))
        {
            throw new InvalidOperationException($"Site {site.Value} cannot have that much reserved.");
        }
    }

    public void Reserve(SiteId site, LotVariant variant, long quantity, CommitGroupId group)
    {
        if (state.Sites.Reserve(site, variant, quantity, ReservationMode.AllOrNothing, group) != quantity)
        {
            throw new InvalidOperationException($"Site {site.Value} cannot have that much reserved.");
        }
    }

    public void Unreserve(SiteId site, LotVariant variant, long quantity) =>
        Unreserve(site, variant, quantity, default);

    public void Unreserve(SiteId site, LotVariant variant, long quantity, CommitGroupId group)
    {
        if (!state.Sites.CanUnreserve(site, variant, quantity, group))
        {
            throw new InvalidOperationException($"Site {site.Value} has not that much reserved.");
        }

        state.Sites.Unreserve(site, variant, quantity, group);
    }

    public void Commit(SiteId site, LotVariant variant, CommitGroupId group, long quantity)
    {
        if (!state.Sites.TryCommit(site, variant, group, quantity))
        {
            throw new InvalidOperationException($"Site {site.Value} has not that much free.");
        }
    }

    public void ReleaseCommitment(SiteId site, LotVariant variant, CommitGroupId group, long quantity) =>
        state.Sites.ReleaseCommitment(site, variant, group, quantity);

    public void Move(SiteId source, SiteId destination, LotVariant variant, long quantity)
    {
        if (!state.Sites.TryWithdraw(source, variant, quantity, out var lot))
        {
            throw new InvalidOperationException($"Site {source.Value} has not that much free.");
        }

        state.Sites.Deposit(destination, lot!);
    }

    public void Enter(SiteId site, Lot lot)
    {
        ArgumentNullException.ThrowIfNull(lot);
        state.Sites.Deposit(site, lot);
        state.Sites.Audit.Entered(lot.Variant, lot.Quantity);
    }
}
