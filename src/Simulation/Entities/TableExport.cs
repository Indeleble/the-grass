using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// What goes in front of the columns of a table in its canonical export: the number of rows and their
/// keys. Each system calls it and then writes only its own columns, in a fixed order and in row order
/// (ADR-0006, D2 and D8). Capacity, marks and derived indexes are never written, and a table with rows
/// still marked throws <see cref="InvalidOperationException"/> before anything is written.
/// </summary>
public static class TableExport
{
    /// <summary>For the owner of the identity: the id counter, the number of rows and the ids.</summary>
    public static void WriteOwnedRows<TId>(ICanonicalWriter writer, EntityTable<TId> table)
        where TId : unmanaged, IEntityId<TId>
    {
        table.EnsureNoMarkedRows();
        writer.Write(table.NextId);
        WriteIds(writer, table.Ids);
    }

    /// <summary>For a system with columns in a table of another: the number of rows and the ids.</summary>
    public static void WriteRows<TId>(ICanonicalWriter writer, EntityTable<TId> table)
        where TId : unmanaged, IEntityId<TId>
    {
        table.EnsureNoMarkedRows();
        WriteIds(writer, table.Ids);
    }

    /// <summary>The number of rows and the natural keys.</summary>
    public static void WriteRows(ICanonicalWriter writer, KeyedTable table)
    {
        table.EnsureNoMarkedRows();
        writer.WriteCount(table.Count);
        writer.WriteBlock(table.Keys);
    }

    /// <summary>The number of rows, the parent ids and the orders.</summary>
    public static void WriteRows<TParentId, TRow>(ICanonicalWriter writer, ChildTable<TParentId, TRow> table)
        where TParentId : unmanaged, IEntityId<TParentId>
        where TRow : struct
    {
        WriteIds(writer, table.Parents);
        writer.WriteBlock(table.Orders);
    }

    // Through Value, so the bytes do not depend on how each id struct is laid out.
    private static void WriteIds<TId>(ICanonicalWriter writer, ReadOnlySpan<TId> ids)
        where TId : unmanaged, IEntityId<TId>
    {
        writer.WriteCount(ids.Length);
        foreach (var id in ids)
        {
            writer.Write(id.Value);
        }
    }
}
