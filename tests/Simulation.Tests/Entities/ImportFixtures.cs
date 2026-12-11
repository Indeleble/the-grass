using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Tests.Entities;

internal readonly record struct SettlerId(long Value) : IEntityId<SettlerId>
{
    public static SettlerId FromValue(long value) => new(value);

    public int CompareTo(SettlerId other) => Value.CompareTo(other.Value);
}

internal readonly record struct HouseId(long Value) : IEntityId<HouseId>
{
    public static HouseId FromValue(long value) => new(value);

    public int CompareTo(HouseId other) => Value.CompareTo(other.Value);
}

/// <summary>
/// A system that owns a table with an id index, a column of numbers, an owner index and a column of content
/// references: everything an import has to put back.
/// </summary>
internal sealed class Households
{
    public const string Owner = "households";
    public const string Crops = "crops";

    private static readonly ContentTable<int> Content =
        new(new[] { "lentil", "millet", "nopal" }.Select(textId => new ContentEntry<int>(textId, 0, "base")));

    public Households()
    {
        Table = new EntityTable<SettlerId> { BlockRows = 4 };
        Index = Table.AddIdIndex(Owner);
        Age = Table.AddColumn<int>(Owner);
        Homes = Table.AddOwnerIndex<HouseId>(Owner);
        Crop = Table.AddContentRefColumn(Owner);
    }

    public EntityTable<SettlerId> Table { get; }

    public IdIndex<SettlerId> Index { get; }

    public Column<int> Age { get; }

    public OwnerIndex<SettlerId, HouseId> Homes { get; }

    public Column<int> Crop { get; }

    public void Add(int age, long home, int crop)
    {
        var row = Table.Count;
        Table.Add();
        Age[row] = age;
        Homes.SetOwner(row, new HouseId(home));
        Crop[row] = crop;
    }

    public void Remove(Func<long, bool> isRemoved)
    {
        for (var row = 0; row < Table.Count; row++)
        {
            if (isRemoved(Table.IdAt(row).Value))
            {
                Table.MarkRemoved(row);
            }
        }

        Table.Compact();
    }

    /// <summary>One step of births and deaths that depend only on the step and on the state.</summary>
    public void Step(int step)
    {
        for (var i = 0; i < step % 5; i++)
        {
            Add(step + i, (step + i) % 4, ((step + i) % 4) - 1);
        }

        Remove(id => (id + step) % 7 == 0);
    }

    public byte[] Export()
    {
        var writer = new CanonicalWriter();
        TableExport.WriteOwnedRows(writer, Table);
        writer.WriteBlock<int>(Age.Rows);
        foreach (var home in Homes.Owners.Rows)
        {
            writer.Write(home.Value);
        }

        ContentRefColumn.Write(writer, Crop.Rows, Content);
        return writer.WrittenBytes.ToArray();
    }

    /// <summary>Reads everything before it changes anything.</summary>
    public void Import(ICanonicalReader reader, ILoadContext context)
    {
        var rows = TableImport.ReadOwnedRows<SettlerId>(reader);
        var ages = Enumerable.Range(0, rows.Ids.Length).Select(_ => reader.ReadInt32()).ToArray();
        var homes = Enumerable.Range(0, rows.Ids.Length).Select(_ => reader.ReadInt64()).ToArray();
        var crops = ContentRefColumn.Read(reader, rows.Ids.Length, Crops, context);

        TableImport.Restore(Table, rows);
        ages.CopyTo(Age.Rows);
        crops.CopyTo(Crop.Rows);
        for (var row = 0; row < homes.Length; row++)
        {
            Homes.SetOwner(row, new HouseId(homes[row]));
        }
    }

    public static ILoadContext Context(params string[] crops) => new ListContext(crops);

    public static ILoadContext FullContext() => Context("lentil", "millet", "nopal");

    internal sealed class ListContext(string[] crops) : ILoadContext
    {
        public ContentIdResolver Resolver { get; } = Registered(crops);

        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            Resolver.Resolve(Owner, table, savedTextIds);

        private static ContentIdResolver Registered(string[] crops)
        {
            var resolver = new ContentIdResolver(new ContentAliasTable([]));
            resolver.Register(
                Crops, new ContentTable<int>(crops.Select(textId => new ContentEntry<int>(textId, 0, "base"))));
            return resolver;
        }
    }
}
