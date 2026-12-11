using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

// entidades 009: importing a table gives back what was exported, or rejects without touching it.
public class TableImportTests(ITestOutputHelper output)
{
    // CA-E009-1.
    [Fact]
    public void ImportedIntoANewTable_GivesTheSameRowsCounterBlocksAndIndexes()
    {
        var original = Populated();

        var loaded = Imported(original.Export());

        Assert.Equal(original.Table.Ids.ToArray(), loaded.Table.Ids.ToArray());
        Assert.Equal(original.Table.NextId, loaded.Table.NextId);
        Assert.Equal(original.Table.PartitionCount, loaded.Table.PartitionCount);
        Assert.Equal(original.Age.Rows.ToArray(), loaded.Age.Rows.ToArray());
        Assert.Equal(original.Crop.Rows.ToArray(), loaded.Crop.Rows.ToArray());
        Assert.Equal(original.Homes.Owners.Rows.ToArray(), loaded.Homes.Owners.Rows.ToArray());
        for (var home = 0; home < 4; home++)
        {
            Assert.Equal(
                original.Homes.OwnedBy(new HouseId(home)).ToArray(),
                loaded.Homes.OwnedBy(new HouseId(home)).ToArray());
        }
    }

    // The index follows each row while it is added, so it must see the saved id and not the counter.
    [Fact]
    public void ImportedRows_AreFoundByTheirSavedId()
    {
        var original = Populated();

        var loaded = Imported(original.Export());

        for (var row = 0; row < original.Table.Count; row++)
        {
            Assert.True(loaded.Index.TryGetRow(original.Table.IdAt(row), out var found));
            Assert.Equal(row, found);
        }

        Assert.False(loaded.Index.TryGetRow(new SettlerId(original.Table.NextId), out _));
    }

    [Fact]
    public void ImportIntoATableWithRows_ReplacesThem()
    {
        var original = Populated();
        var target = new Households();
        target.Add(99, 3, 0);

        target.Import(new CanonicalReader(original.Export()), Households.FullContext());

        Assert.Equal(original.Export(), target.Export());
        Assert.Equal(original.Homes.OwnedBy(new HouseId(3)).ToArray(), target.Homes.OwnedBy(new HouseId(3)).ToArray());
    }

    [Fact]
    public void EmptyTableWithAnAdvancedCounter_KeepsTheCounter()
    {
        var original = Populated();
        original.Remove(_ => true);

        var loaded = Imported(original.Export());

        Assert.Equal(0, loaded.Table.Count);
        Assert.Equal(original.Table.NextId, loaded.Table.NextId);
    }

    // CA-E009-3: what no export writes.
    [Theory]
    [InlineData(5L, 2L, 2L)]
    [InlineData(5L, 3L, 2L)]
    [InlineData(5L, 0L, 2L)]
    [InlineData(5L, -1L, 2L)]
    [InlineData(5L, 1L, 5L)]
    [InlineData(5L, 1L, 6L)]
    [InlineData(0L, 1L, 2L)]
    public void CorruptIds_AreRejected(long nextId, long first, long second)
    {
        var bytes = Written(writer =>
        {
            writer.Write(nextId);
            writer.WriteCount(2);
            writer.Write(first);
            writer.Write(second);
        });

        Assert.Throws<InvalidDataException>(() => TableImport.ReadOwnedRows<SettlerId>(new CanonicalReader(bytes)));
    }

    [Fact]
    public void ANegativeCount_IsRejected()
    {
        var bytes = Written(writer =>
        {
            writer.Write(5L);
            writer.Write(-1);
        });

        Assert.Throws<InvalidDataException>(() => TableImport.ReadOwnedRows<SettlerId>(new CanonicalReader(bytes)));
    }

    [Fact]
    public void DataCutAnywhere_IsRejectedWithoutTouchingTheTarget()
    {
        var bytes = Populated().Export();
        var target = new Households();
        target.Add(99, 3, 0);
        var before = target.Export();

        for (var length = 0; length < bytes.Length; length++)
        {
            Assert.Throws<InvalidDataException>(
                () => target.Import(new CanonicalReader(bytes.AsMemory(0, length)), Households.FullContext()));
            Assert.Equal(before, target.Export());
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(-2)]
    public void AContentOrdinalOutsideTheList_IsRejected(int ordinal)
    {
        var bytes = Written(writer =>
        {
            ContentIdList.Write(writer, ["lentil", "millet", "nopal"]);
            writer.Write(ordinal);
        });

        Assert.Throws<InvalidDataException>(() => ContentRefColumn.Read(
            new CanonicalReader(bytes), 1, Households.Crops, Households.FullContext()));
    }

    [Fact]
    public void AMissingContentId_IsReportedWithItsText()
    {
        var context = (Households.ListContext)Households.Context("lentil", "millet");

        new Households().Import(new CanonicalReader(Populated().Export()), context);

        Assert.Equal(
            [new MissingContentId(Households.Owner, Households.Crops, "nopal")], context.Resolver.Missing);
    }

    // The rows of a system with columns in a table of another: no counter in front.
    [Fact]
    public void RowsOfAGuestSystem_AreReadBackAsIds()
    {
        var original = Populated();
        var writer = new CanonicalWriter();
        TableExport.WriteRows(writer, original.Table);

        var ids = TableImport.ReadRows<SettlerId>(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(original.Table.Ids.ToArray(), ids);
    }

    [Fact]
    public void KeyedTable_RoundTripsItsKeys()
    {
        var original = new KeyedTable();
        foreach (var key in new[] { 7, 0, 3 })
        {
            original.Insert(key);
        }

        var target = new KeyedTable();
        target.Insert(5);

        TableImport.Restore(target, TableImport.ReadKeys(new CanonicalReader(Written(
            writer => TableExport.WriteRows(writer, original)))));

        Assert.Equal([0, 3, 7], target.Keys.ToArray());
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    [InlineData(-1, 2)]
    public void CorruptKeys_AreRejected(int first, int second)
    {
        var bytes = Written(writer =>
        {
            writer.WriteCount(2);
            writer.Write(first);
            writer.Write(second);
        });

        Assert.Throws<InvalidDataException>(() => TableImport.ReadKeys(new CanonicalReader(bytes)));
    }

    [Fact]
    public void ChildTable_RoundTripsItsKeys()
    {
        var original = new ChildTable<SettlerId, int>();
        original.Insert(new SettlerId(2), 1, 10);
        original.Insert(new SettlerId(1), 4, 20);
        original.Insert(new SettlerId(2), 0, 30);

        var keys = TableImport.ReadChildKeys<SettlerId>(new CanonicalReader(Written(
            writer => TableExport.WriteRows(writer, original))));

        Assert.Equal(original.Parents.ToArray().Zip(original.Orders.ToArray()), keys);
    }

    [Theory]
    [InlineData(2L, 1L, 0, 0)]
    [InlineData(1L, 1L, 1, 1)]
    [InlineData(1L, 1L, 2, 1)]
    [InlineData(0L, 1L, 0, 0)]
    [InlineData(1L, 2L, -1, 0)]
    public void CorruptChildKeys_AreRejected(long firstParent, long secondParent, int firstOrder, int secondOrder)
    {
        var bytes = Written(writer =>
        {
            writer.WriteCount(2);
            writer.Write(firstParent);
            writer.Write(secondParent);
            writer.Write(firstOrder);
            writer.Write(secondOrder);
        });

        Assert.Throws<InvalidDataException>(
            () => TableImport.ReadChildKeys<SettlerId>(new CanonicalReader(bytes)));
    }

    // Annotated, not asserted: the budget is for the load of the whole state (ADR-0012).
    [Fact]
    public void AMillionRows_ImportTimeIsAnnotated()
    {
        const int Rows = 1_000_000;
        var original = new Households();
        for (var i = 0; i < Rows; i++)
        {
            original.Add(i, i % 1_000, i % 3);
        }

        var bytes = original.Export();
        var target = new Households();

        var watch = Stopwatch.StartNew();
        target.Import(new CanonicalReader(bytes), Households.FullContext());
        watch.Stop();

        output.WriteLine($"Import of {Rows} rows: {watch.ElapsedMilliseconds} ms ({bytes.Length} bytes).");
        Assert.Equal(Rows, target.Table.Count);
    }

    private static Households Populated()
    {
        var households = new Households();
        for (var step = 1; step <= 20; step++)
        {
            households.Step(step);
        }

        return households;
    }

    private static Households Imported(byte[] bytes)
    {
        var households = new Households();
        households.Import(new CanonicalReader(bytes), Households.FullContext());
        return households;
    }

    private static byte[] Written(Action<ICanonicalWriter> write)
    {
        var writer = new CanonicalWriter();
        write(writer);
        return writer.WrittenBytes.ToArray();
    }
}
