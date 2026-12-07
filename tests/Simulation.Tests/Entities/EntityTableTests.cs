using System;
using System.Linq;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class EntityTableTests
{
    private const int ManyRows = 1_000;

    [Fact]
    public void ThreeAdds_OnNewTable_IssueIdsOneTwoThreeInTraversalOrder()
    {
        var table = new EntityTable<FirstId>();

        FirstId[] issued = [table.Add(), table.Add(), table.Add()];

        Assert.Equal([1L, 2L, 3L], issued.Select(id => id.Value));
        Assert.Equal(4, table.NextId);
        Assert.Equal(3, table.Count);
        Assert.Equal(issued, table.Ids.ToArray());
    }

    [Fact]
    public void ManyAdds_PastAnyInitialCapacity_KeepIdsAscendingByRow()
    {
        var table = TableWith(ManyRows);

        Assert.Equal(ManyRows, table.Count);
        for (var row = 0; row < ManyRows; row++)
        {
            Assert.Equal(row + 1L, table.IdAt(row).Value);
        }
    }

    [Fact]
    public void TryGetRow_EveryLiveId_ReturnsItsRow()
    {
        var table = TableWith(ManyRows);

        for (var expectedRow = 0; expectedRow < ManyRows; expectedRow++)
        {
            Assert.True(table.TryGetRow(new FirstId(expectedRow + 1L), out var row));
            Assert.Equal(expectedRow, row);
        }
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(4L)]
    [InlineData(long.MaxValue)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void TryGetRow_IdThatIsNotInTheTable_ReturnsFalse(long value)
    {
        var table = TableWith(3);

        // A negative id cannot be constructed, so it is forged to prove the lookup still rejects it.
        var found = table.TryGetRow(Unsafe.BitCast<long, FirstId>(value), out var row);

        Assert.False(found);
        Assert.Equal(0, row);
    }

    [Fact]
    public void TryGetRow_OnEmptyTable_ReturnsFalse()
    {
        var table = new EntityTable<FirstId>();

        Assert.False(table.TryGetRow(new FirstId(1), out _));
    }

    [Fact]
    public void TwoTables_WithDifferentIdTypes_OnlyAcceptTheirOwnIds()
    {
        var first = new EntityTable<FirstId>();
        var second = new EntityTable<SecondId>();

        Assert.True(first.TryGetRow(first.Add(), out _));
        Assert.True(second.TryGetRow(second.Add(), out _));

        var accepted = typeof(EntityTable<FirstId>).GetMethod(nameof(first.TryGetRow))!.GetParameters()[0];
        Assert.Equal(typeof(FirstId), accepted.ParameterType);
        Assert.False(typeof(FirstId).IsAssignableFrom(typeof(SecondId)));
    }

    [Fact]
    public void DefaultId_IsZeroMeaningNone()
    {
        Assert.Equal(0, default(FirstId).Value);
        Assert.Equal(default, new FirstId(0));
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void NewId_Negative_Throws(long value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FirstId(value));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void IdAt_RowOutsideTheTable_Throws(int row)
    {
        var table = TableWith(3);

        Assert.Throws<ArgumentOutOfRangeException>(() => table.IdAt(row));
    }

    [Fact]
    public void IdAt_RowZeroOnEmptyTable_Throws()
    {
        var table = new EntityTable<FirstId>();

        Assert.Throws<ArgumentOutOfRangeException>(() => table.IdAt(0));
    }

    [Fact]
    public void Add_LastIdBeforeTheCounterLimit_IsIssued()
    {
        var table = new EntityTable<FirstId>(long.MaxValue - 1);

        Assert.Equal(long.MaxValue - 1, table.Add().Value);
        Assert.Equal(long.MaxValue, table.NextId);
    }

    [Fact]
    public void Add_WithCounterAtLimit_ThrowsAndLeavesTheTableUnchanged()
    {
        var table = new EntityTable<FirstId>(long.MaxValue);

        Assert.Throws<OverflowException>(() => table.Add());
        Assert.Equal(0, table.Count);
        Assert.Equal(long.MaxValue, table.NextId);
    }

    // The position of the failing column among three: first, middle and last.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Add_WhenAColumnFails_LeavesTheTableAsItWas(int failingPosition)
    {
        var (table, columns, failing) = TableWithAFailingColumn(failingPosition);
        table.MarkRemoved(1);
        failing.IsFailing = true;

        Assert.Throws<ColumnFailureException>(() => table.Add());

        Assert.Equal(3, table.Count);
        Assert.Equal(4, table.NextId);
        Assert.Equal(1, table.MarkedCount);
        Assert.Equal([false, true, false], Enumerable.Range(0, table.Count).Select(table.IsRemoved));
        Assert.Equal([1L, 2L, 3L], table.Ids.ToArray().Select(id => id.Value));
        Assert.All(columns, column => Assert.Equal([1L, 2L, 3L], column.Rows.ToArray()));
        Assert.Equal(3, failing.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Add_AfterAFailedAdd_IssuesTheSameIdOnceAndKeepsColumnsAligned(int failingPosition)
    {
        var (table, columns, failing) = TableWithAFailingColumn(failingPosition);
        failing.IsFailing = true;
        Assert.Throws<ColumnFailureException>(() => table.Add());
        failing.IsFailing = false;

        var added = table.Add();
        var following = table.Add();

        Assert.Equal([4L, 5L], [added.Value, following.Value]);
        Assert.Equal([1L, 2L, 3L, 4L, 5L], table.Ids.ToArray().Select(id => id.Value));
        Assert.All(columns, column => Assert.Equal([1L, 2L, 3L, 0L, 0L], column.Rows.ToArray()));
        Assert.Equal(5, failing.Count);
        Assert.False(table.IsRemoved(3));
    }

    [Fact]
    public void Add_WhenAWideColumnCannotGrow_LeavesTheTableAsItWas()
    {
        var table = new EntityTable<FirstId>();
        var narrow = table.AddColumn<int>("needs");
        // Four rows of this width do not fit in an array, so its first growth overflows.
        var wide = table.AddWideColumn<int>("attributes", int.MaxValue);

        Assert.Throws<OverflowException>(() => table.Add());

        Assert.Equal(0, table.Count);
        Assert.Equal(1, table.NextId);
        Assert.Equal(0, narrow.Count);
        Assert.Equal(0, wide.Count);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void NewTable_WithCounterBelowOne_Throws(long nextId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EntityTable<FirstId>(nextId));
    }

    [Fact]
    public void TryGetRow_DoesNotAllocate()
    {
        var table = TableWith(ManyRows);
        table.TryGetRow(new FirstId(1), out _);
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var value = 0L; value <= ManyRows + 1; value++)
        {
            table.TryGetRow(new FirstId(value), out _);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static EntityTable<FirstId> TableWith(int rows)
    {
        var table = new EntityTable<FirstId>();
        for (var i = 0; i < rows; i++)
        {
            table.Add();
        }

        return table;
    }

    // Three rows, two real columns holding the id of their row, and one that fails on demand.
    private static (EntityTable<FirstId> Table, Column<long>[] Columns, FailingColumn Failing)
        TableWithAFailingColumn(int failingPosition)
    {
        var table = TableWith(3);
        var failing = new FailingColumn();
        var columns = new Column<long>[2];
        var attached = 0;
        for (var position = 0; position <= columns.Length; position++)
        {
            if (position == failingPosition)
            {
                table.Attach(failing);
            }
            else
            {
                columns[attached++] = table.AddColumn<long>("needs");
            }
        }

        foreach (var column in columns)
        {
            for (var row = 0; row < table.Count; row++)
            {
                column[row] = table.IdAt(row).Value;
            }
        }

        return (table, columns, failing);
    }

    private sealed class FailingColumn : IAttachedColumn
    {
        public bool IsFailing { get; set; }

        public int Count { get; private set; }

        public void AppendRow()
        {
            if (IsFailing)
            {
                throw new ColumnFailureException();
            }

            Count++;
        }

        public void RemoveRows(ReadOnlySpan<bool> removed)
        {
            var dropped = 0;
            for (var row = 0; row < Count; row++)
            {
                dropped += removed[row] ? 1 : 0;
            }

            Count -= dropped;
        }
    }

    private sealed class ColumnFailureException : Exception;

    private readonly record struct FirstId : IEntityId<FirstId>
    {
        public FirstId(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static FirstId FromValue(long value) => new(value);

        public int CompareTo(FirstId other) => Value.CompareTo(other.Value);
    }

    private readonly record struct SecondId : IEntityId<SecondId>
    {
        public SecondId(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static SecondId FromValue(long value) => new(value);

        public int CompareTo(SecondId other) => Value.CompareTo(other.Value);
    }
}
