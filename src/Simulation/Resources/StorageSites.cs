using System;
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

    /// <summary>Sets aside for a consumer an amount no greater than <see cref="ReservableAt"/>.</summary>
    void Reserve(SiteId site, LotVariant variant, long quantity);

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

    public void Reserve(SiteId site, LotVariant variant, long quantity)
    {
        if (!state.Sites.TryReserve(site, variant, quantity))
        {
            throw new InvalidOperationException($"Site {site.Value} cannot have that much reserved.");
        }
    }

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
