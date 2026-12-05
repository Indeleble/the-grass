using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class KeyedTableTests
{
    private const int KeySpace = 500;
    private const int RandomOperations = 2_000;
    private const long Untouched = -7;
    private const string Crops = "crops.update";

    private static readonly int[] SampleKeys = [0, 3, 8, 9, 20];

    // Arrival orders of the sample keys: sorted, reversed and interleaved.
    public static readonly TheoryData<int[]> Arrivals = new()
    {
        { [0, 3, 8, 9, 20] },
        { [20, 9, 8, 3, 0] },
        { [8, 20, 0, 9, 3] },
    };

    // Rows to mark on the sample table, and the keys that must survive: first, last, adjacent,
    // out of order and all of them.
    public static readonly TheoryData<int[], int[]> Removals = new()
    {
        { [0], [3, 8, 9, 20] },
        { [4], [0, 3, 8, 9] },
        { [1, 2], [0, 9, 20] },
        { [3, 0], [3, 8, 20] },
        { [0, 1, 2, 3, 4], [] },
    };

    [Theory]
    [MemberData(nameof(Arrivals))]
    public void Insert_InAnyArrivalOrder_KeepsRowsInKeyOrderAndColumnsAligned(int[] arrival)
    {
        var table = new KeyedTable();
        var column = table.AddColumn<long>(Crops);

        foreach (var key in arrival)
        {
            var row = table.Insert(key);
            Assert.Equal(key, table.KeyAt(row));
            column[row] = Tag(key);
        }

        AssertContains(table, column, SampleKeys);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261205)]
    public void RandomInsertsAndRemovals_KeepKeysStrictlyAscendingAndMatchTheReference(int seed)
    {
        var random = new Random(seed);
        var table = new KeyedTable();
        var column = table.AddColumn<long>(Crops);
        var live = new SortedSet<int>();
        var marked = new HashSet<int>();

        for (var step = 0; step < RandomOperations; step++)
        {
            var key = random.Next(KeySpace);
            switch (random.Next(10))
            {
                case < 6 when !live.Contains(key) && !marked.Contains(key):
                    column[table.Insert(key)] = Tag(key);
                    live.Add(key);
                    break;
                case < 9 when live.Count > 0:
                    var victim = live.ElementAt(random.Next(live.Count));
                    Assert.True(table.TryGetRow(victim, out var row));
                    table.MarkRemoved(row);
                    live.Remove(victim);
                    marked.Add(victim);
                    break;
                case 9:
                    table.Compact();
                    marked.Clear();
                    break;
            }

            AssertStrictlyAscending(table.Keys);
            Assert.Equal(live, Traverse(table));
            Assert.Equal(marked.Count, table.MarkedCount);
        }

        table.Compact();
        AssertContains(table, column, [.. live]);
    }

    [Fact]
    public void Insert_InTheMiddle_GivesTheNewRowTheInitialValueOfEveryColumn()
    {
        var table = TableWith(SampleKeys);
        var first = table.AddColumn<long>(Crops, Untouched);
        var second = table.AddColumn<long>(Crops, Untouched);
        TagRows(table, first);

        var row = table.Insert(5);

        Assert.Equal(2, row);
        Assert.Equal([0L, 30L, Untouched, 80L, 90L, 200L], first.Rows.ToArray());
        Assert.Equal(Enumerable.Repeat(Untouched, 6), second.Rows.ToArray());
    }

    [Fact]
    public void TryGetRow_EveryKey_ReturnsItsRow()
    {
        var table = TableWith(SampleKeys);

        for (var expectedRow = 0; expectedRow < SampleKeys.Length; expectedRow++)
        {
            Assert.True(table.TryGetRow(SampleKeys[expectedRow], out var row));
            Assert.Equal(expectedRow, row);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(21)]
    [InlineData(int.MaxValue)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void TryGetRow_KeyThatIsNotInTheTable_ReturnsFalse(int key)
    {
        var table = TableWith(SampleKeys);

        Assert.False(table.TryGetRow(key, out var row));
        Assert.Equal(0, row);
    }

    [Fact]
    public void TryGetRow_OnEmptyTable_ReturnsFalse() =>
        Assert.False(new KeyedTable().TryGetRow(0, out _));

    [Theory]
    [MemberData(nameof(Removals))]
    public void MarkedRows_AreSkippedAndNotFoundUntilCompactionDropsThem(int[] marked, int[] survivors)
    {
        var table = TableWith(SampleKeys);
        var column = table.AddColumn<long>(Crops);
        TagRows(table, column);

        foreach (var row in marked)
        {
            table.MarkRemoved(row);
        }

        Assert.Equal(survivors, Traverse(table));
        Assert.Equal(SampleKeys, table.Keys.ToArray());
        Assert.All(marked, row => Assert.False(table.TryGetRow(SampleKeys[row], out _)));
        Assert.Throws<InvalidOperationException>(table.EnsureNoMarkedRows);

        table.Compact();

        table.EnsureNoMarkedRows();
        AssertContains(table, column, survivors);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(25)]
    public void Insert_WithPendingMarks_KeepsEveryMarkOnItsRow(int key)
    {
        var table = TableWith(SampleKeys);
        table.MarkRemoved(1);
        table.MarkRemoved(3);

        var row = table.Insert(key);

        Assert.False(table.IsRemoved(row));
        Assert.Equal(2, table.MarkedCount);
        int[] survivors = [.. new[] { 0, 8, 20, key }.Order()];
        Assert.Equal(survivors, Traverse(table));
        table.Compact();
        Assert.Equal(survivors, table.Keys.ToArray());
    }

    [Fact]
    public void Insert_KeyOfACompactedRow_StartsOverWithTheInitialValue()
    {
        var table = TableWith(SampleKeys);
        var column = table.AddColumn<long>(Crops, Untouched);
        TagRows(table, column);
        table.MarkRemoved(2);
        table.Compact();

        var row = table.Insert(8);

        Assert.Equal(2, row);
        Assert.Equal(Untouched, column[row]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(20)]
    public void Insert_RepeatedKey_ThrowsAndChangesNothing(int key)
    {
        var table = TableWith(SampleKeys);
        var column = table.AddColumn<long>(Crops);
        TagRows(table, column);

        Assert.Throws<InvalidOperationException>(() => table.Insert(key));

        AssertContains(table, column, SampleKeys);
    }

    // The marked row still holds the key until compaction, so a second row would break the order.
    [Fact]
    public void Insert_KeyOfAMarkedRow_ThrowsAndChangesNothing()
    {
        var table = TableWith(SampleKeys);
        table.MarkRemoved(2);

        Assert.Throws<InvalidOperationException>(() => table.Insert(8));

        Assert.Equal(SampleKeys, table.Keys.ToArray());
        Assert.True(table.IsRemoved(2));
        Assert.Equal(1, table.MarkedCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Insert_NegativeKey_ThrowsAndChangesNothing(int key)
    {
        var table = TableWith(SampleKeys);
        var column = table.AddColumn<long>(Crops);
        TagRows(table, column);

        Assert.Throws<ArgumentOutOfRangeException>(() => table.Insert(key));

        AssertContains(table, column, SampleKeys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    public void Insert_ExtremeKey_IsValid(int key)
    {
        var table = TableWith([5]);

        var row = table.Insert(key);

        Assert.True(table.TryGetRow(key, out var found));
        Assert.Equal(row, found);
        AssertStrictlyAscending(table.Keys);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public void Insert_DuringATraversal_Throws(int atKey) =>
        AssertTraversalFails(atKey, table => table.Insert(100));

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    public void Compact_DuringATraversal_Throws(int atKey) =>
        AssertTraversalFails(atKey, table => table.Compact());

    // The failing column goes before, between and after the two real ones; the key falls at the
    // start, in the middle and at the end.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 5)]
    [InlineData(2, 5)]
    [InlineData(1, 25)]
    [InlineData(2, 25)]
    public void Insert_WhenAColumnFails_LeavesTheTableAsItWasAndCanBeRetried(int failingPosition, int key)
    {
        var table = TableWith(SampleKeys);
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
                columns[attached++] = table.AddColumn<long>(Crops);
            }
        }

        foreach (var column in columns)
        {
            TagRows(table, column);
        }

        table.MarkRemoved(1);
        failing.IsFailing = true;

        Assert.Throws<ColumnFailureException>(() => table.Insert(key));

        Assert.Equal(1, table.MarkedCount);
        Assert.True(table.IsRemoved(1));
        Assert.Equal(SampleKeys.Length, failing.Count);
        Assert.All(columns, column => AssertContains(table, column, SampleKeys));

        failing.IsFailing = false;
        var row = table.Insert(key);
        Assert.All(columns, column => column[row] = Tag(key));
        Assert.Equal(SampleKeys.Length + 1, failing.Count);
        Assert.All(columns, column => AssertContains(table, column, [.. SampleKeys.Append(key).Order()]));
    }

    private static KeyedTable TableWith(int[] keys)
    {
        var table = new KeyedTable();
        foreach (var key in keys)
        {
            table.Insert(key);
        }

        return table;
    }

    // A value that names its key, so a misaligned row shows in the assertion.
    private static long Tag(int key) => key * 10L;

    private static void TagRows(KeyedTable table, Column<long> column)
    {
        for (var row = 0; row < table.Count; row++)
        {
            column[row] = Tag(table.KeyAt(row));
        }
    }

    private static void AssertContains(KeyedTable table, Column<long> column, int[] keys)
    {
        Assert.Equal(keys, table.Keys.ToArray());
        Assert.Equal(keys.Length, table.Count);
        Assert.Equal(keys.Select(Tag), column.Rows.ToArray());
    }

    private static void AssertStrictlyAscending(ReadOnlySpan<int> keys)
    {
        for (var row = 1; row < keys.Length; row++)
        {
            Assert.True(keys[row - 1] < keys[row], $"Keys are not ascending at row {row}.");
        }
    }

    private static List<int> Traverse(KeyedTable table)
    {
        var keys = new List<int>();
        foreach (var row in table.LiveRows)
        {
            keys.Add(table.KeyAt(row));
        }

        return keys;
    }

    private static void AssertTraversalFails(int atKey, Action<KeyedTable> change)
    {
        var table = TableWith(SampleKeys);
        table.Insert(1);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var row in table.LiveRows)
            {
                if (table.KeyAt(row) == atKey)
                {
                    change(table);
                }
            }
        });
    }

    private sealed class FailingColumn : IInsertableColumn
    {
        public bool IsFailing { get; set; }

        public int Count { get; private set; }

        public void AppendRow() => Grow();

        public void InsertRow(int row) => Grow();

        public void RemoveRows(ReadOnlySpan<bool> removed)
        {
            var dropped = 0;
            for (var row = 0; row < Count; row++)
            {
                dropped += removed[row] ? 1 : 0;
            }

            Count -= dropped;
        }

        private void Grow()
        {
            if (IsFailing)
            {
                throw new ColumnFailureException();
            }

            Count++;
        }
    }

    private sealed class ColumnFailureException : Exception;
}
