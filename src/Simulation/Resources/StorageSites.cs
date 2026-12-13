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

    /// <summary>Moves a free amount from a site to another; nothing enters nor leaves the game.</summary>
    void Move(SiteId source, SiteId destination, LotVariant variant, long quantity);
}

public sealed class StorageSites(ResourceState state) : IStorageSites
{
    public SiteId Create() => throw new NotImplementedException();

    public void Retire(SiteId site) => throw new NotImplementedException();

    public bool Exists(SiteId site) => throw new NotImplementedException();

    public long FreeAt(SiteId site, LotVariant variant) => throw new NotImplementedException();

    public void Move(SiteId source, SiteId destination, LotVariant variant, long quantity) =>
        throw new NotImplementedException(state.SystemId);
}
