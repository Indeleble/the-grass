using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class DerivedIndexTests
{
    private const string Work = "work";
    private const int RandomOperations = 2_000;
    private const int RebuildEvery = 200;
    private const int Owners = 6;

    // Rows to mark on a five-row table before compacting: first, last, adjacent, out of order and all.
    public static readonly TheoryData<int[]> Removals = new()
    {
        { [0] },
        { [4] },
        { [1, 2] },
        { [3, 0] },
        { [0, 1, 2, 3, 4] },
    };

    // Where row 1 of three posts of building 7 moves, and what buildings 7 and 8 own afterwards.
    public static readonly TheoryData<long, long[], long[]> Reassignments = new()
    {
        { 8L, [1L, 3L], [2L] },
        { 7L, [1L, 2L, 3L], [] },
        { 0L, [1L, 3L], [] },
    };

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261205)]
    public void IdIndex_AfterRandomChanges_MatchesTheBinarySearchAndARebuiltOne(int seed)
    {
        var random = new Random(seed);
        var table = new EntityTable<PostId>();
        var incremental = table.AddIdIndex(Work);

        for (var step = 0; step < RandomOperations; step++)
        {
            ChangeAtRandom(table, random);

            AssertMatchesTheTable(table, incremental);
            if (step % RebuildEvery == 0)
            {
                AssertMatchesTheTable(table, table.AddIdIndex(Work));
            }
        }

        table.Compact();
        AssertMatchesTheTable(table, incremental);
        AssertMatchesTheTable(table, table.AddIdIndex(Work));
    }

    [Theory]
    [MemberData(nameof(Removals))]
    public void IdIndex_AfterACompaction_PointsToTheNewRows(int[] marked)
    {
        var table = new EntityTable<PostId>();
        var index = table.AddIdIndex(Work);
        AddRows(table, 5);
        foreach (var row in marked)
        {
            table.MarkRemoved(row);
        }

        table.Compact();

        AssertMatchesTheTable(table, index);
        Assert.Equal(5 - marked.Length, index.Count);
    }

    [Fact]
    public void IdIndex_AttachedToATableWithMarkedRows_IsBuiltFromThem()
    {
        var table = new EntityTable<PostId>();
        AddRows(table, 5);
        table.MarkRemoved(1);

        var index = table.AddIdIndex(Work);

        AssertMatchesTheTable(table, index);
        table.Compact();
        AssertMatchesTheTable(table, index);
        Assert.Equal(4, index.Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261205)]
    public void OwnerIndex_AfterRandomChanges_MatchesTheColumnAndARebuiltOne(int seed)
    {
        var random = new Random(seed);
        var table = new EntityTable<PostId>();
        var incremental = table.AddOwnerIndex<BuildingId>(Work);

        for (var step = 0; step < RandomOperations; step++)
        {
            if (random.Next(2) == 0 && table.Count > 0)
            {
                incremental.SetOwner(random.Next(table.Count), new BuildingId(random.Next(Owners)));
            }
            else
            {
                ChangeAtRandom(table, random);
            }

            AssertMatchesTheColumn(table, incremental);
            if (step % RebuildEvery == 0)
            {
                AssertSameAnswers(incremental, Rebuilt(table, incremental));
            }
        }

        table.Compact();
        AssertMatchesTheColumn(table, incremental);
        AssertSameAnswers(incremental, Rebuilt(table, incremental));
    }

    [Fact]
    public void OwnedBy_AfterAssigningOutOfOrder_ReturnsAscendingIds()
    {
        var (_, index) = Posts(5);

        foreach (var row in new[] { 3, 0, 4, 1 })
        {
            index.SetOwner(row, new BuildingId(7));
        }

        Assert.Equal([1L, 2L, 4L, 5L], Owned(index, 7));
        Assert.Equal(new BuildingId(7), index.Owners[3]);
        Assert.Equal(default, index.Owners[2]);
    }

    [Theory]
    [MemberData(nameof(Reassignments))]
    public void SetOwner_OnAnOwnedRow_MovesItToTheNewOwnerOnly(long newOwner, long[] first, long[] second)
    {
        var (_, index) = Posts(3);
        for (var row = 0; row < 3; row++)
        {
            index.SetOwner(row, new BuildingId(7));
        }

        index.SetOwner(1, new BuildingId(newOwner));

        Assert.Equal(first, Owned(index, 7));
        Assert.Equal(second, Owned(index, 8));
        Assert.Equal(new BuildingId(newOwner), index.Owners[1]);
    }

    [Fact]
    public void OwnerIndex_WithAnInitialOwner_IncludesTheRowsBornWithIt()
    {
        var table = new EntityTable<PostId>();
        AddRows(table, 2);
        var index = table.AddOwnerIndex(Work, new BuildingId(4));

        table.Add();

        Assert.Equal([1L, 2L, 3L], Owned(index, 4));
        AssertMatchesTheColumn(table, index);
    }

    // A second way to write the column would leave the index with old answers and no error.
    [Theory]
    [InlineData(typeof(OwnerIndex<PostId, BuildingId>))]
    [InlineData(typeof(ReadOnlyOwnerIndex<PostId, BuildingId>))]
    public void OwnerIndex_HandsOutNoWritableOwnerColumn(Type index)
    {
        var results = index.GetMethods().Select(method => method.ReturnType).ToArray();

        Assert.Contains(typeof(ReadOnlyColumn<BuildingId>), results);
        Assert.DoesNotContain(typeof(Column<BuildingId>), results);
        Assert.DoesNotContain(typeof(Span<BuildingId>), results);
        Assert.DoesNotContain(results, result => result.IsByRef);
    }

    [Fact]
    public void OwnedBy_KeepsAMarkedChildUntilTheCompaction()
    {
        var (table, index) = Posts(3);
        for (var row = 0; row < 3; row++)
        {
            index.SetOwner(row, new BuildingId(7));
        }

        table.MarkRemoved(1);
        Assert.Equal([1L, 2L, 3L], Owned(index, 7));

        table.Compact();
        Assert.Equal([1L, 3L], Owned(index, 7));
    }

    [Fact]
    public void ReadOnlyView_AnswersLikeTheIndex()
    {
        var (_, index) = Posts(2);
        var view = index.ReadOnlyView;

        index.SetOwner(1, new BuildingId(7));

        Assert.Equal([new PostId(2)], view.OwnedBy(new BuildingId(7)).ToArray());
        Assert.Equal([default, new BuildingId(7)], view.Owners.Rows.ToArray());
        Assert.Equal(Work, view.OwnerSystemId);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(2L)]
    [InlineData(4L)]
    [InlineData(long.MaxValue)]
    public void TryGetRow_OfADefaultRemovedOrUnknownId_ReturnsFalse(long id)
    {
        var table = new EntityTable<PostId>();
        var index = table.AddIdIndex(Work);
        AddRows(table, 3);
        table.MarkRemoved(1);

        Assert.False(index.TryGetRow(new PostId(id), out var marked));
        table.Compact();
        Assert.False(index.TryGetRow(new PostId(id), out var compacted));

        Assert.Equal(0, marked);
        Assert.Equal(0, compacted);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(7L)]
    [InlineData(9L)]
    [InlineData(long.MaxValue)]
    public void OwnedBy_ADefaultEmptiedOrUnknownOwner_IsEmpty(long owner)
    {
        var (table, index) = Posts(2);
        index.SetOwner(0, new BuildingId(7));
        table.MarkRemoved(0);
        table.Compact();

        Assert.True(index.OwnedBy(new BuildingId(owner)).IsEmpty);
    }

    [Fact]
    public void Queries_OnAnEmptyTable_FindNothing()
    {
        var (table, owners) = Posts(0);
        var ids = table.AddIdIndex(Work);

        Assert.False(ids.TryGetRow(default, out _));
        Assert.True(owners.OwnedBy(default).IsEmpty);
        Assert.Equal(0, ids.Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void SetOwner_OnARowOutsideTheTable_ThrowsAndChangesNothing(int row)
    {
        var (table, index) = Posts(2);

        Assert.Throws<ArgumentOutOfRangeException>(() => index.SetOwner(row, new BuildingId(7)));

        Assert.True(index.OwnedBy(new BuildingId(7)).IsEmpty);
        AssertMatchesTheColumn(table, index);
    }

    [Fact]
    public void Add_WhenALaterColumnFails_LeavesTheIndexesUnchanged()
    {
        var table = new EntityTable<PostId>();
        var owners = table.AddOwnerIndex(Work, new BuildingId(4));
        var ids = table.AddIdIndex(Work);
        table.Add();
        var failing = new FailingColumn();
        table.Attach(failing);
        failing.IsFailing = true;

        Assert.Throws<InvalidOperationException>(() => table.Add());

        Assert.Equal(1, ids.Count);
        Assert.False(ids.TryGetRow(new PostId(2), out _));
        Assert.Equal([1L], Owned(owners, 4));
        Assert.Equal(1, owners.Owners.Count);
        failing.IsFailing = false;
        table.Add();
        AssertMatchesTheTable(table, ids);
        AssertMatchesTheColumn(table, owners);
    }

    [Fact]
    public void AddingAnIndex_AfterTheRegistryIsClosed_Throws()
    {
        var table = new EntityTable<PostId>();
        table.CloseColumnRegistry();

        Assert.Throws<InvalidOperationException>(() => table.AddIdIndex(Work));
        Assert.Throws<InvalidOperationException>(() => table.AddOwnerIndex<BuildingId>(Work));
    }

    private static (EntityTable<PostId> Table, OwnerIndex<PostId, BuildingId> Index) Posts(int rows)
    {
        var table = new EntityTable<PostId>();
        var index = table.AddOwnerIndex<BuildingId>(Work);
        AddRows(table, rows);
        return (table, index);
    }

    private static void AddRows(EntityTable<PostId> table, int rows)
    {
        for (var i = 0; i < rows; i++)
        {
            table.Add();
        }
    }

    private static void ChangeAtRandom(EntityTable<PostId> table, Random random)
    {
        switch (random.Next(10))
        {
            case < 5:
                table.Add();
                break;
            case < 9 when table.Count > 0:
                table.MarkRemoved(random.Next(table.Count));
                break;
            default:
                table.Compact();
                break;
        }
    }

    // Every id the table could have issued, plus "none" and the next one.
    private static void AssertMatchesTheTable(EntityTable<PostId> table, IdIndex<PostId> index)
    {
        Assert.Equal(table.Count, index.Count);
        for (var value = 0L; value <= table.NextId; value++)
        {
            var expected = table.TryGetRow(new PostId(value), out var expectedRow);
            var actual = index.TryGetRow(new PostId(value), out var actualRow);

            Assert.Equal((value, expected, expectedRow), (value, actual, actualRow));
        }
    }

    // A new index that only gets the state, the owner of each row, as a loaded one would.
    private static OwnerIndex<PostId, BuildingId> Rebuilt(
        EntityTable<PostId> table, OwnerIndex<PostId, BuildingId> source)
    {
        var rebuilt = table.AddOwnerIndex<BuildingId>(Work);
        for (var row = 0; row < table.Count; row++)
        {
            rebuilt.SetOwner(row, source.Owners[row]);
        }

        return rebuilt;
    }

    private static void AssertSameAnswers(
        OwnerIndex<PostId, BuildingId> expected, OwnerIndex<PostId, BuildingId> actual)
    {
        Assert.Equal(expected.Owners.Rows.ToArray(), actual.Owners.Rows.ToArray());
        for (var owner = 0L; owner < Owners; owner++)
        {
            Assert.Equal(Owned(expected, owner), Owned(actual, owner));
        }
    }

    // The column is the reference: a marked row stays in the view until the compaction.
    private static void AssertMatchesTheColumn(EntityTable<PostId> table, OwnerIndex<PostId, BuildingId> index)
    {
        Assert.Equal(table.Count, index.Owners.Count);
        for (var owner = 1L; owner < Owners; owner++)
        {
            var expected = new List<long>();
            for (var row = 0; row < table.Count; row++)
            {
                if (index.Owners[row].Value == owner)
                {
                    expected.Add(table.IdAt(row).Value);
                }
            }

            Assert.Equal(expected, Owned(index, owner));
        }

        Assert.True(index.OwnedBy(default).IsEmpty);
    }

    private static long[] Owned(OwnerIndex<PostId, BuildingId> index, long owner) =>
        index.OwnedBy(new BuildingId(owner)).ToArray().Select(id => id.Value).ToArray();

    private readonly record struct PostId : IEntityId<PostId>
    {
        public PostId(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static PostId FromValue(long value) => new(value);

        public int CompareTo(PostId other) => Value.CompareTo(other.Value);
    }

    private readonly record struct BuildingId : IEntityId<BuildingId>
    {
        public BuildingId(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static BuildingId FromValue(long value) => new(value);

        public int CompareTo(BuildingId other) => Value.CompareTo(other.Value);
    }

    private sealed class FailingColumn : IAttachedColumn
    {
        public bool IsFailing { get; set; }

        public void AppendRow()
        {
            if (IsFailing)
            {
                throw new InvalidOperationException("The column cannot take the row.");
            }
        }

        public void RemoveRows(ReadOnlySpan<bool> removed)
        {
        }
    }
}
