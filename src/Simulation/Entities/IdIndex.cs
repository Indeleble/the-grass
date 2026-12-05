using System;

namespace TheGrass.Simulation.Entities;

public sealed class IdIndex<TId>
    where TId : unmanaged, IEntityId<TId>
{
    internal IdIndex()
    {
    }

    public int Count => throw new NotImplementedException();

    public bool TryGetRow(TId id, out int row) => throw new NotImplementedException();
}
