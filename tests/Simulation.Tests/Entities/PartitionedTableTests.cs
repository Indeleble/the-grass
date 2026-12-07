using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class PartitionedTableTests
{
    private const int BlockRows = 4;
    private const int ManyRows = 1_000;
    private const int ManyBlockRows = 16;
    private const int Rounds = 3;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(BlockRows - 1, 1)]
    [InlineData(BlockRows, 1)]
    [InlineData(BlockRows + 1, 2)]
    [InlineData(2 * BlockRows, 2)]
    [InlineData((2 * BlockRows) + 1, 3)]
    public void PartitionCount_IsTheRowsOverTheBlockRoundedUp(int rows, int expected)
    {
        var table = TableWith(rows, BlockRows);

        Assert.Equal(expected, table.PartitionCount);
    }

    [Fact]
    public void PartitionRows_AreConsecutiveBlocksAndTheLastOneIsShorter()
    {
        var table = TableWith(10, BlockRows);

        Assert.Equal([(0, 4), (4, 8), (8, 10)], Ranges(table));
    }

    [Fact]
    public void PartitionRows_WithTheLargestBlock_DoNotOverflow()
    {
        var table = TableWith(3, int.MaxValue);

        Assert.Equal([(0, 3)], Ranges(table));
    }

    [Fact]
    public void PartitionRows_DependOnlyOnTheRowsNotOnHowTheTableGotThem()
    {
        var shrunk = TableWith(13, BlockRows);
        shrunk.MarkRemoved(0);
        shrunk.MarkRemoved(5);
        shrunk.MarkRemoved(12);
        shrunk.Compact();

        Assert.Equal(Ranges(TableWith(10, BlockRows)), Ranges(shrunk));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(24)]
    public void Section_WithAnyNumberOfThreads_GivesTheSameRowsIdsAndColumns(int threads)
    {
        var expected = RunRounds(InPartitionOrder);

        var actual = RunRounds((count, body) => OnThreads(threads, count, body));

        Assert.Equal(expected.Ids, actual.Ids);
        Assert.Equal(expected.Values, actual.Values);
        Assert.Equal(expected.NextId, actual.NextId);
    }

    [Fact]
    public void Section_WithPartitionsRunBackwards_GivesTheSameResult()
    {
        var expected = RunRounds(InPartitionOrder);

        var actual = RunRounds(Backwards);

        Assert.Equal(expected.Ids, actual.Ids);
        Assert.Equal(expected.Values, actual.Values);
    }

    [Fact]
    public void Apply_RemovesCompactsAndThenAddsInPartitionOrder()
    {
        var table = TableWith(6, BlockRows);
        var values = table.AddColumn<int>("test");
        for (var row = 0; row < table.Count; row++)
        {
            values[row] = row;
        }

        using (var changes = table.BeginPartitionedChanges<int>())
        {
            changes[1].Add(300);
            changes[1].MarkRemoved(4);
            changes[0].Add(100);
            changes[0].Add(200);
            changes[0].MarkRemoved(1);

            changes.Apply((row, value) => values[row] = value);
        }

        Assert.Equal([1L, 3L, 4L, 6L, 7L, 8L, 9L], IdsOf(table));
        Assert.Equal([0, 2, 3, 5, 100, 200, 300], values.Rows.ToArray());
        Assert.Equal(0, table.MarkedCount);
    }

    [Fact]
    public void Apply_RemovingARowFromTwoPartitions_RemovesItOnce()
    {
        var table = TableWith(6, BlockRows);

        using (var changes = table.BeginPartitionedChanges<int>())
        {
            changes[0].MarkRemoved(2);
            changes[1].MarkRemoved(2);
            changes.Apply((_, _) => { });
        }

        Assert.Equal([1L, 2L, 4L, 5L, 6L], IdsOf(table));
    }

    [Fact]
    public void Section_OfAnEmptyTable_HasNoPartitionsAndChangesNothing()
    {
        var table = TableWith(0, BlockRows);

        using (var changes = table.BeginPartitionedChanges<int>())
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => changes[0]);
            changes.Apply((_, _) => { });
        }

        Assert.Equal(0, table.Count);
        Assert.Equal(1, table.NextId);
    }

    [Fact]
    public void Add_DuringASection_ThrowsAndLeavesTheTableUnchanged()
    {
        var table = TableWith(6, BlockRows);
        using var changes = table.BeginPartitionedChanges<int>();

        Assert.Throws<InvalidOperationException>(() => table.Add());

        Assert.Equal(6, table.Count);
        Assert.Equal(7, table.NextId);
    }

    [Fact]
    public void MarkRemoved_DuringASection_ThrowsAndMarksNothing()
    {
        var table = TableWith(6, BlockRows);
        using var changes = table.BeginPartitionedChanges<int>();

        Assert.Throws<InvalidOperationException>(() => table.MarkRemoved(0));

        Assert.Equal(0, table.MarkedCount);
    }

    [Fact]
    public void Compact_DuringASection_ThrowsAndKeepsTheMarkedRows()
    {
        var table = TableWith(6, BlockRows);
        table.MarkRemoved(0);
        using var changes = table.BeginPartitionedChanges<int>();

        Assert.Throws<InvalidOperationException>(table.Compact);

        Assert.Equal(6, table.Count);
        Assert.Equal(1, table.MarkedCount);
    }

    [Fact]
    public void BeginPartitionedChanges_DuringASection_Throws()
    {
        var table = TableWith(6, BlockRows);
        using var changes = table.BeginPartitionedChanges<int>();

        Assert.Throws<InvalidOperationException>(() => table.BeginPartitionedChanges<int>());
    }

    [Fact]
    public void Dispose_WithoutApply_DiscardsTheChangesAndEndsTheSection()
    {
        var table = TableWith(6, BlockRows);

        using (var changes = table.BeginPartitionedChanges<int>())
        {
            changes[0].MarkRemoved(0);
            changes[0].Add(1);
        }

        Assert.Equal([1L, 2L, 3L, 4L, 5L, 6L], IdsOf(table));
        Assert.Equal(7, table.Add().Value);
    }

    [Fact]
    public void Changes_AfterApply_CannotBeUsedAgain()
    {
        var table = TableWith(6, BlockRows);
        using var changes = table.BeginPartitionedChanges<int>();
        var partition = changes[0];
        changes.Apply((_, _) => { });

        Assert.Throws<InvalidOperationException>(() => changes.Apply((_, _) => { }));
        Assert.Throws<InvalidOperationException>(() => changes[0]);
        Assert.Throws<InvalidOperationException>(() => partition.MarkRemoved(0));
        Assert.Throws<InvalidOperationException>(() => partition.Add(1));
    }

    [Fact]
    public void Dispose_OfAFinishedSection_DoesNotEndALaterOne()
    {
        var table = TableWith(6, BlockRows);
        var first = table.BeginPartitionedChanges<int>();
        first.Apply((_, _) => { });
        using var second = table.BeginPartitionedChanges<int>();

        first.Dispose();

        Assert.Throws<InvalidOperationException>(() => table.Add());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void BlockRows_NotPositive_Throws(int blockRows)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EntityTable<Id> { BlockRows = blockRows });
    }

    [Fact]
    public void Partitions_OfATableWithoutBlockRows_Throw()
    {
        var table = new EntityTable<Id>();

        Assert.Throws<InvalidOperationException>(() => table.PartitionCount);
        Assert.Throws<InvalidOperationException>(() => table.PartitionRows(0));
        Assert.Throws<InvalidOperationException>(() => table.BeginPartitionedChanges<int>());
        Assert.Equal(1, table.Add().Value);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(int.MaxValue)]
    public void Partition_OutOfRange_Throws(int partition)
    {
        var table = TableWith(6, BlockRows);

        Assert.Throws<ArgumentOutOfRangeException>(() => table.PartitionRows(partition));

        using var changes = table.BeginPartitionedChanges<int>();
        Assert.Throws<ArgumentOutOfRangeException>(() => changes[partition]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void PartitionMarkRemoved_OfARowTheTableDoesNotHave_Throws(int row)
    {
        var table = TableWith(6, BlockRows);
        using var changes = table.BeginPartitionedChanges<int>();

        Assert.Throws<ArgumentOutOfRangeException>(() => changes[0].MarkRemoved(row));
    }

    private static EntityTable<Id> TableWith(int rows, int blockRows)
    {
        var table = new EntityTable<Id> { BlockRows = blockRows };
        for (var row = 0; row < rows; row++)
        {
            table.Add();
        }

        return table;
    }

    private static (int Start, int End)[] Ranges(EntityTable<Id> table) =>
        [.. Enumerable.Range(0, table.PartitionCount).Select(table.PartitionRows)];

    private static long[] IdsOf(EntityTable<Id> table) => [.. table.Ids.ToArray().Select(id => id.Value)];

    // A few days of a toy population: each row changes its own value, some die and some have offspring.
    private static (long[] Ids, long[] Values, long NextId) RunRounds(Action<int, Action<int>> run)
    {
        var table = TableWith(ManyRows, ManyBlockRows);
        var values = table.AddColumn<long>("test");
        for (var row = 0; row < table.Count; row++)
        {
            values[row] = row * 31L;
        }

        for (var round = 0; round < Rounds; round++)
        {
            using var changes = table.BeginPartitionedChanges<long>();
            run(table.PartitionCount, partition => Live(table, values, changes[partition], partition));
            changes.Apply((row, value) => values[row] = value);
        }

        return (IdsOf(table), values.Rows.ToArray(), table.NextId);
    }

    private static void Live(EntityTable<Id> table, Column<long> values, PartitionChanges<long> changes, int partition)
    {
        var (start, end) = table.PartitionRows(partition);
        for (var row = start; row < end; row++)
        {
            values[row] += table.IdAt(row).Value;
            if (values[row] % 5 == 0)
            {
                changes.MarkRemoved(row);
            }

            if (values[row] % 3 == 0)
            {
                changes.Add(values[row] + 1);
            }
        }
    }

    private static void InPartitionOrder(int count, Action<int> body)
    {
        for (var partition = 0; partition < count; partition++)
        {
            body(partition);
        }
    }

    private static void Backwards(int count, Action<int> body)
    {
        for (var partition = count - 1; partition >= 0; partition--)
        {
            body(partition);
        }
    }

    // Own threads, because a thread pool may use fewer than asked. All start together and take the
    // next free partition, so which thread runs which one changes from run to run.
    private static void OnThreads(int threadCount, int count, Action<int> body)
    {
        var next = -1;
        var failures = new List<Exception>();
        using var start = new Barrier(threadCount);
        var threads = Enumerable.Range(0, threadCount).Select(_ => new Thread(() =>
        {
            start.SignalAndWait();
            try
            {
                for (var partition = Interlocked.Increment(ref next); partition < count; partition = Interlocked.Increment(ref next))
                {
                    body(partition);
                }
            }
            catch (Exception failure)
            {
                lock (failures)
                {
                    failures.Add(failure);
                }
            }
        })).ToList();

        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());
        Assert.Empty(failures);
    }

    private readonly record struct Id : IEntityId<Id>
    {
        public Id(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
