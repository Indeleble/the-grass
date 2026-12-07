using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class CompactionTests
{
    private const int ManyRows = 1_000;
    private const int RandomOperations = 2_000;

    // Rows to mark on a five-row table, and the ids that must survive: first, last, adjacent,
    // out of order and all of them.
    public static readonly TheoryData<int[], long[]> Removals = new()
    {
        { [0], [2L, 3L, 4L, 5L] },
        { [4], [1L, 2L, 3L, 4L] },
        { [1, 2], [1L, 4L, 5L] },
        { [3, 0], [2L, 3L, 5L] },
        { [0, 1, 2, 3, 4], [] },
    };

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261204)]
    public void RandomAddsAndRemovals_KeepIdsAscendingAndMatchTheLiveList(int seed)
    {
        var random = new Random(seed);
        var table = new EntityTable<Id>();
        var live = new List<long>();
        var issued = new HashSet<long>();

        for (var step = 0; step < RandomOperations; step++)
        {
            switch (random.Next(10))
            {
                case < 5:
                    var id = table.Add();
                    Assert.True(issued.Add(id.Value), $"Id {id.Value} was issued twice.");
                    live.Add(id.Value);
                    break;
                case < 9 when live.Count > 0:
                    var victim = live[random.Next(live.Count)];
                    Assert.True(table.TryGetRow(new Id(victim), out var row));
                    table.MarkRemoved(row);
                    live.Remove(victim);
                    break;
                default:
                    table.Compact();
                    Assert.Equal(live, table.Ids.ToArray().Select(i => i.Value));
                    break;
            }

            AssertStrictlyAscending(table.Ids);
            Assert.Equal(live, Traverse(table));
        }

        table.Compact();
        Assert.Equal(live, table.Ids.ToArray().Select(i => i.Value));
        Assert.Equal(issued.Count + 1L, table.NextId);
    }

    [Theory]
    [MemberData(nameof(Removals))]
    public void MarkedRows_AreSkippedByTheTraversalAndNotFound(int[] marked, long[] survivors)
    {
        var table = TableWith(5);

        foreach (var row in marked)
        {
            table.MarkRemoved(row);
        }

        Assert.Equal(survivors, Traverse(table));
        Assert.Equal(5, table.Count);
        Assert.Equal(marked.Length, table.MarkedCount);
        for (var row = 0; row < 5; row++)
        {
            var isMarked = marked.Contains(row);
            Assert.Equal(isMarked, table.IsRemoved(row));
            Assert.Equal(!isMarked, table.TryGetRow(new Id(row + 1L), out var found));
            Assert.Equal(isMarked ? 0 : row, found);
        }
    }

    [Theory]
    [MemberData(nameof(Removals))]
    public void Compact_LeavesOnlyTheSurvivorsInOrderAndNoMarks(int[] marked, long[] survivors)
    {
        var table = TableWith(5);
        foreach (var row in marked)
        {
            table.MarkRemoved(row);
        }

        table.Compact();

        Assert.Equal(survivors, table.Ids.ToArray().Select(i => i.Value));
        Assert.Equal(survivors, Traverse(table));
        Assert.Equal(survivors.Length, table.Count);
        Assert.Equal(0, table.MarkedCount);
        for (var row = 0; row < survivors.Length; row++)
        {
            Assert.False(table.IsRemoved(row));
            Assert.True(table.TryGetRow(new Id(survivors[row]), out var found));
            Assert.Equal(row, found);
        }
    }

    [Fact]
    public void Add_AfterCompaction_AppendsALiveRowWithAFreshId()
    {
        var table = TableWith(3);
        table.MarkRemoved(2);
        table.Compact();

        var id = table.Add();

        Assert.Equal(4, id.Value);
        Assert.False(table.IsRemoved(2));
        Assert.Equal([1L, 2L, 4L], Traverse(table));
    }

    [Fact]
    public void EnsureNoMarkedRows_BetweenMarkAndCompaction_Throws()
    {
        var table = TableWith(3);
        table.EnsureNoMarkedRows();
        table.MarkRemoved(1);

        Assert.Throws<InvalidOperationException>(table.EnsureNoMarkedRows);

        table.Compact();
        table.EnsureNoMarkedRows();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void MarkRemoved_RowOutsideTheTable_Throws(int row)
    {
        var table = TableWith(3);

        Assert.Throws<ArgumentOutOfRangeException>(() => table.MarkRemoved(row));
        Assert.Equal(0, table.MarkedCount);
    }

    [Fact]
    public void MarkRemoved_SameRowTwice_CountsOneRemoval()
    {
        var table = TableWith(3);

        table.MarkRemoved(1);
        table.MarkRemoved(1);

        Assert.Equal(1, table.MarkedCount);
        table.Compact();
        Assert.Equal([1L, 3L], Traverse(table));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Compact_WithoutMarks_ChangesNothing(int rows)
    {
        var table = TableWith(rows);
        var before = table.Ids.ToArray();

        table.Compact();

        Assert.Equal(before, table.Ids.ToArray());
        Assert.Equal(rows, table.Count);
        Assert.Equal(rows + 1L, table.NextId);
        Assert.Equal(0, table.MarkedCount);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(3L)]
    public void Add_DuringATraversal_Throws(long atId)
    {
        var table = TableWith(3);

        Assert.Throws<InvalidOperationException>(() => TraverseAndAt(table, atId, () => table.Add()));
    }

    [Theory]
    [InlineData(1L, true)]
    [InlineData(3L, true)]
    [InlineData(1L, false)]
    public void Compact_DuringATraversal_Throws(long atId, bool withMarks)
    {
        var table = TableWith(3);
        if (withMarks)
        {
            table.MarkRemoved(1);
        }

        Assert.Throws<InvalidOperationException>(() => TraverseAndAt(table, atId, table.Compact));
    }

    [Fact]
    public void MarkRemoved_DuringATraversal_IsAllowedAndSkipsRowsStillAhead()
    {
        var table = TableWith(4);
        var visited = new List<long>();

        foreach (var row in table.LiveRows)
        {
            visited.Add(table.IdAt(row).Value);
            if (row == 0)
            {
                table.MarkRemoved(0);
                table.MarkRemoved(2);
            }
        }

        Assert.Equal([1L, 2L, 4L], visited);
    }

    [Fact]
    public void Traversal_StartedAfterAStructuralChange_Works()
    {
        var table = TableWith(2);
        table.MarkRemoved(0);
        table.Compact();
        table.Add();

        Assert.Equal([2L, 3L], Traverse(table));
    }

    [Fact]
    public void Compact_InSteadyState_DoesNotAllocate()
    {
        var table = TableWith(ManyRows);
        MarkEveryOtherRow(table);
        table.Compact();
        Refill(table);
        var allocated = 0L;

        for (var round = 0; round < 10; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            MarkEveryOtherRow(table);
            table.Compact();
            foreach (var row in table.LiveRows)
            {
                table.IsRemoved(row);
            }

            Refill(table);
            allocated += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Assert.Equal(0, allocated);
        Assert.Equal(ManyRows, table.Count);
    }

    private static void MarkEveryOtherRow(EntityTable<Id> table)
    {
        for (var row = 0; row < table.Count; row += 2)
        {
            table.MarkRemoved(row);
        }
    }

    private static void Refill(EntityTable<Id> table)
    {
        while (table.Count < ManyRows)
        {
            table.Add();
        }
    }

    private static List<long> Traverse(EntityTable<Id> table)
    {
        var ids = new List<long>();
        foreach (var row in table.LiveRows)
        {
            ids.Add(table.IdAt(row).Value);
        }

        return ids;
    }

    private static void TraverseAndAt(EntityTable<Id> table, long id, Action change)
    {
        foreach (var row in table.LiveRows)
        {
            if (table.IdAt(row).Value == id)
            {
                change();
            }
        }
    }

    private static void AssertStrictlyAscending(ReadOnlySpan<Id> ids)
    {
        for (var row = 1; row < ids.Length; row++)
        {
            Assert.True(ids[row - 1].Value < ids[row].Value, $"Ids are not ascending at row {row}.");
        }
    }

    private static EntityTable<Id> TableWith(int rows)
    {
        var table = new EntityTable<Id>();
        for (var i = 0; i < rows; i++)
        {
            table.Add();
        }

        return table;
    }

    private readonly record struct Id : IEntityId<Id>
    {
        public Id(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
