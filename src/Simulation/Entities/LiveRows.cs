using System;

namespace TheGrass.Simulation.Entities;

public readonly ref struct LiveRows<TId>
    where TId : unmanaged, IEntityId<TId>
{
    public LiveRowEnumerator<TId> GetEnumerator() => throw new NotImplementedException();
}

public ref struct LiveRowEnumerator<TId>
    where TId : unmanaged, IEntityId<TId>
{
    public int Current => throw new NotImplementedException();

    public bool MoveNext() => throw new NotImplementedException();
}
