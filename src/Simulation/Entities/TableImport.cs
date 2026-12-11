using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Entities;

/// <summary>The counter and the ids of a table, as its export has them.</summary>
public readonly record struct OwnedRows<TId>(long NextId, TId[] Ids)
    where TId : unmanaged, IEntityId<TId>;

public static class TableImport
{
    public static OwnedRows<TId> ReadOwnedRows<TId>(ICanonicalReader reader)
        where TId : unmanaged, IEntityId<TId> => throw new NotImplementedException();

    public static TId[] ReadRows<TId>(ICanonicalReader reader)
        where TId : unmanaged, IEntityId<TId> => throw new NotImplementedException();

    public static int[] ReadKeys(ICanonicalReader reader) => throw new NotImplementedException();

    public static (TParentId Parent, int Order)[] ReadChildKeys<TParentId>(ICanonicalReader reader)
        where TParentId : unmanaged, IEntityId<TParentId> => throw new NotImplementedException();

    public static void Restore<TId>(EntityTable<TId> table, OwnedRows<TId> rows)
        where TId : unmanaged, IEntityId<TId> => throw new NotImplementedException();

    public static void Restore(KeyedTable table, int[] keys) => throw new NotImplementedException();
}
