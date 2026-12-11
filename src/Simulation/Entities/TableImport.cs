using System.IO;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Entities;

/// <summary>The counter and the ids of a table, as its export has them.</summary>
public readonly record struct OwnedRows<TId>(long NextId, TId[] Ids)
    where TId : unmanaged, IEntityId<TId>;

/// <summary>
/// The way back from <see cref="TableExport"/> (ADR-0006, D8). The <c>Read</c> methods validate and throw
/// <see cref="InvalidDataException"/> on what no export writes, without touching any table: a system reads its
/// columns too and only then restores, so that a load that fails changes nothing.
/// </summary>
public static class TableImport
{
    /// <summary>What <see cref="TableExport.WriteOwnedRows"/> wrote.</summary>
    public static OwnedRows<TId> ReadOwnedRows<TId>(ICanonicalReader reader)
        where TId : unmanaged, IEntityId<TId>
    {
        var nextId = reader.ReadInt64();
        var ids = ReadRows<TId>(reader);

        // Ids start at 1 and ascend, so the counter is past all of them if it is past the last one.
        var last = ids.Length > 0 ? ids[^1].Value : 0;
        return nextId > last
            ? new OwnedRows<TId>(nextId, ids)
            : throw new InvalidDataException($"The id counter {nextId} is not past the last id {last}.");
    }

    /// <summary>The ids written by a system with columns in a table of another.</summary>
    public static TId[] ReadRows<TId>(ICanonicalReader reader)
        where TId : unmanaged, IEntityId<TId>
    {
        var ids = new TId[reader.ReadCount()];

        // 0 means "none", so the first id is above it.
        var previous = 0L;
        for (var row = 0; row < ids.Length; row++)
        {
            var value = reader.ReadInt64();
            if (value <= previous)
            {
                throw new InvalidDataException($"The id {value} does not come after {previous}.");
            }

            ids[row] = TId.FromValue(value);
            previous = value;
        }

        return ids;
    }

    /// <summary>The keys of a table with natural keys.</summary>
    public static int[] ReadKeys(ICanonicalReader reader)
    {
        var keys = new int[reader.ReadCount()];
        var previous = -1;
        for (var row = 0; row < keys.Length; row++)
        {
            keys[row] = reader.ReadInt32();
            if (keys[row] <= previous)
            {
                throw new InvalidDataException($"The key {keys[row]} does not come after {previous}.");
            }

            previous = keys[row];
        }

        return keys;
    }

    /// <summary>The (parent id, order) keys of a child table, in its row order.</summary>
    public static (TParentId Parent, int Order)[] ReadChildKeys<TParentId>(ICanonicalReader reader)
        where TParentId : unmanaged, IEntityId<TParentId>
    {
        var parents = new long[reader.ReadCount()];
        for (var row = 0; row < parents.Length; row++)
        {
            parents[row] = reader.ReadInt64();
        }

        var keys = new (TParentId Parent, int Order)[parents.Length];
        var previous = (Parent: 0L, Order: -1);
        for (var row = 0; row < keys.Length; row++)
        {
            var key = (Parent: parents[row], Order: reader.ReadInt32());
            if (key.Parent <= 0 || key.Order < 0 || key.CompareTo(previous) <= 0)
            {
                throw new InvalidDataException($"The child key {key} does not come after {previous}.");
            }

            keys[row] = (TParentId.FromValue(key.Parent), key.Order);
            previous = key;
        }

        return keys;
    }

    /// <summary>
    /// Replaces the rows of a table with the saved ones. Columns get their initial value and indexes follow; the
    /// owner of each column writes it afterwards.
    /// </summary>
    public static void Restore<TId>(EntityTable<TId> table, OwnedRows<TId> rows)
        where TId : unmanaged, IEntityId<TId>
    {
        Clear(table);
        table.RestoreRows(rows.Ids, rows.NextId);
    }

    /// <summary>Like <see cref="Restore{TId}"/>, for a table with natural keys.</summary>
    public static void Restore(KeyedTable table, int[] keys)
    {
        Clear(table);
        foreach (var key in keys)
        {
            table.Insert(key);
        }
    }

    private static void Clear(RowTable table)
    {
        for (var row = 0; row < table.Count; row++)
        {
            table.MarkRemoved(row);
        }

        table.Compact();
    }
}
