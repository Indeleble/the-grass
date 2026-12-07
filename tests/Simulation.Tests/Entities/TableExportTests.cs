using System;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class TableExportTests
{
    private const string Owner = "owner";
    private const string Guest = "guest";

    [Fact]
    public void Export_TableWithColumnsOfTwoSystems_WritesCounterCountIdsAndColumnsInOrder()
    {
        var table = new EntityTable<Id>();
        var age = table.AddColumn<int>(Owner);
        var hunger = table.AddColumn<long>(Guest);
        for (var i = 0; i < 3; i++)
        {
            var row = table.Count;
            table.Add();
            age[row] = 10 + i;
            hunger[row] = 100 + i;
        }

        table.MarkRemoved(1);
        table.Compact();
        var writer = new CanonicalWriter();

        TableExport.WriteOwnedRows(writer, table);
        writer.WriteBlock<int>(age.Rows);
        TableExport.WriteRows(writer, table);
        writer.WriteBlock<long>(hunger.Rows);

        var expected = new CanonicalWriter();
        expected.Write(4L);
        expected.WriteCount(2);
        expected.Write(1L);
        expected.Write(3L);
        expected.Write(10);
        expected.Write(12);
        expected.WriteCount(2);
        expected.Write(1L);
        expected.Write(3L);
        expected.Write(100L);
        expected.Write(102L);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void Export_TwoHistoriesWithTheSameResult_WritesTheSameBytes()
    {
        // Both end with ids 1, 3, 5 and 6 and the counter at 7, after different adds and removals.
        var inOneGo = new History();
        inOneGo.Add(6);
        inOneGo.Remove(2, 4);

        var stepByStep = new History();
        stepByStep.Add(2);
        stepByStep.Remove(2);
        stepByStep.Add(2);
        stepByStep.Remove(4);
        stepByStep.Add(2);

        Assert.Equal(inOneGo.Export(), stepByStep.Export());
    }

    [Fact]
    public void Export_TablesThatDifferOnlyInTheCounter_WritesDifferentBytes()
    {
        var untouched = new History();
        untouched.Add(1);
        var afterARemoval = new History();
        afterARemoval.Add(2);
        afterARemoval.Remove(2);

        Assert.NotEqual(untouched.Export(), afterARemoval.Export());
    }

    // Arrival orders of the same three keys: sorted, reversed and interleaved.
    public static readonly TheoryData<int[]> Arrivals = new()
    {
        { [0, 7, 40] },
        { [40, 7, 0] },
        { [7, 40, 0] },
    };

    [Theory]
    [MemberData(nameof(Arrivals))]
    public void WriteRows_KeyedTableInAnyArrivalOrder_WritesCountKeysAndColumnsInKeyOrder(int[] arrival)
    {
        var table = new KeyedTable();
        var crop = table.AddColumn<int>(Owner);
        foreach (var key in arrival)
        {
            var row = table.Insert(key);
            crop[row] = key + 1;
        }

        var writer = new CanonicalWriter();

        TableExport.WriteRows(writer, table);
        writer.WriteBlock<int>(crop.Rows);

        var expected = new CanonicalWriter();
        expected.WriteCount(3);
        expected.Write(0);
        expected.Write(7);
        expected.Write(40);
        expected.Write(1);
        expected.Write(8);
        expected.Write(41);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void WriteRows_ChildTable_WritesCountParentsAndOrdersInKeyOrder()
    {
        var table = new ChildTable<Id, long>();
        table.Insert(new Id(9), 0, 900);
        table.Insert(new Id(2), 5, 205);
        table.Insert(new Id(2), 1, 201);
        var writer = new CanonicalWriter();

        TableExport.WriteRows(writer, table);
        writer.WriteBlock<long>(table.Rows);

        var expected = new CanonicalWriter();
        expected.WriteCount(3);
        expected.Write(2L);
        expected.Write(2L);
        expected.Write(9L);
        expected.Write(1);
        expected.Write(5);
        expected.Write(0);
        expected.Write(201L);
        expected.Write(205L);
        expected.Write(900L);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void WriteOwnedRows_WithMarkedRows_ThrowsAndWritesNothing()
    {
        var table = new EntityTable<Id>();
        table.Add();
        table.MarkRemoved(0);
        var writer = new CanonicalWriter();

        Assert.Throws<InvalidOperationException>(() => TableExport.WriteOwnedRows(writer, table));

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void WriteRows_EntityTableWithMarkedRows_ThrowsAndWritesNothing()
    {
        var table = new EntityTable<Id>();
        table.Add();
        table.MarkRemoved(0);
        var writer = new CanonicalWriter();

        Assert.Throws<InvalidOperationException>(() => TableExport.WriteRows(writer, table));

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void WriteRows_KeyedTableWithMarkedRows_ThrowsAndWritesNothing()
    {
        var table = new KeyedTable();
        table.Insert(3);
        table.MarkRemoved(0);
        var writer = new CanonicalWriter();

        Assert.Throws<InvalidOperationException>(() => TableExport.WriteRows(writer, table));

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void WriteOwnedRows_EmptyTable_WritesCounterAndZeroRows()
    {
        var writer = new CanonicalWriter();

        TableExport.WriteOwnedRows(writer, new EntityTable<Id>());

        var expected = new CanonicalWriter();
        expected.Write(1L);
        expected.WriteCount(0);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void WriteRows_EmptyTables_WriteOnlyZeroRows()
    {
        var writer = new CanonicalWriter();

        TableExport.WriteRows(writer, new EntityTable<Id>());
        TableExport.WriteRows(writer, new KeyedTable());
        TableExport.WriteRows(writer, new ChildTable<Id, long>());

        var expected = new CanonicalWriter();
        expected.WriteCount(0);
        expected.WriteCount(0);
        expected.WriteCount(0);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    // A table with one column whose value follows from the id, so equal ids mean equal state.
    private sealed class History
    {
        private readonly EntityTable<Id> _table = new();
        private readonly Column<long> _value;

        public History() => _value = _table.AddColumn<long>(Owner);

        public void Add(int rows)
        {
            for (var i = 0; i < rows; i++)
            {
                var row = _table.Count;
                var id = _table.Add();
                _value[row] = id.Value * 1000;
            }
        }

        public void Remove(params long[] ids)
        {
            foreach (var id in ids)
            {
                Assert.True(_table.TryGetRow(new Id(id), out var row));
                _table.MarkRemoved(row);
            }

            _table.Compact();
        }

        public byte[] Export()
        {
            var writer = new CanonicalWriter();
            TableExport.WriteOwnedRows(writer, _table);
            writer.WriteBlock<long>(_value.Rows);
            return writer.WrittenBytes.ToArray();
        }
    }

    private readonly record struct Id : IEntityId<Id>
    {
        public Id(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
