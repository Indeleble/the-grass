using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Entities;

/// <summary>What goes in front of the columns of a table in its canonical export (ADR-0006, D8).</summary>
public static class TableExport
{
    public static void WriteOwnedRows<TId>(ICanonicalWriter writer, EntityTable<TId> table)
        where TId : unmanaged, IEntityId<TId> => throw new NotImplementedException();

    public static void WriteRows<TId>(ICanonicalWriter writer, EntityTable<TId> table)
        where TId : unmanaged, IEntityId<TId> => throw new NotImplementedException();

    public static void WriteRows(ICanonicalWriter writer, KeyedTable table) => throw new NotImplementedException();

    public static void WriteRows<TParentId, TRow>(ICanonicalWriter writer, ChildTable<TParentId, TRow> table)
        where TParentId : unmanaged, IEntityId<TParentId>
        where TRow : struct => throw new NotImplementedException();
}
