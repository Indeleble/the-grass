using System;

namespace TheGrass.Simulation.Entities;

public sealed class OwnerIndex<TId, TOwnerId>
    where TId : unmanaged, IEntityId<TId>
    where TOwnerId : unmanaged, IEntityId<TOwnerId>
{
    internal OwnerIndex()
    {
    }

    public ReadOnlyOwnerIndex<TId, TOwnerId> ReadOnlyView => throw new NotImplementedException();

    public void SetOwner(int row, TOwnerId owner) => throw new NotImplementedException();

    public ReadOnlySpan<TId> OwnedBy(TOwnerId owner) => throw new NotImplementedException();
}

public sealed class ReadOnlyOwnerIndex<TId, TOwnerId>
    where TId : unmanaged, IEntityId<TId>
    where TOwnerId : unmanaged, IEntityId<TOwnerId>
{
    internal ReadOnlyOwnerIndex()
    {
    }

    public string OwnerSystemId => throw new NotImplementedException();

    public ReadOnlySpan<TId> OwnedBy(TOwnerId owner) => throw new NotImplementedException();
}
