using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class ChildTableTests
{
    private const int ManyParents = 40;
    private const int OrdersPerParent = 25;

    // Arrival orders of the same five keys: sorted, reversed and interleaved.
    public static readonly TheoryData<int[]> Arrivals = new()
    {
        { [0, 1, 2, 3, 4] },
        { [4, 3, 2, 1, 0] },
        { [2, 4, 0, 3, 1] },
    };

    private static readonly (long Parent, int Order, string Text)[] SortedKeys =
    [
        (1, 0, "1:0"),
        (1, 5, "1:5"),
        (2, 3, "2:3"),
        (7, 0, "7:0"),
        (7, 1, "7:1"),
    ];

    [Theory]
    [MemberData(nameof(Arrivals))]
    public void Insert_InAnyArrivalOrder_KeepsTheTableSortedByParentAndOrder(int[] arrival)
    {
        var table = new ChildTable<Id, Tag>();

        foreach (var index in arrival)
        {
            var (parent, order, text) = SortedKeys[index];
            table.Insert(new Id(parent), order, new Tag(text));
        }

        Assert.Equal(SortedKeys, Contents(table));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261204)]
    public void Insert_ThousandRowsShuffled_MatchesTheSortedReference(int seed)
    {
        var expected = (
            from parent in Enumerable.Range(1, ManyParents)
            from order in Enumerable.Range(0, OrdersPerParent)
            select ((long)parent, order, $"{parent}:{order}")).ToArray();
        var arrival = expected.ToArray();
        new Random(seed).Shuffle(arrival);
        var table = new ChildTable<Id, Tag>();

        foreach (var (parent, order, text) in arrival)
        {
            table.Insert(new Id(parent), order, new Tag(text));
        }

        Assert.Equal(expected, Contents(table));
    }

    [Theory]
    [InlineData(1L, "1:0 1:5")]
    [InlineData(2L, "2:3")]
    [InlineData(7L, "7:0 7:1")]
    public void RowsOf_Parent_SpansItsRowsInOrder(long parent, string expected)
    {
        var table = SampleTable();

        var rows = table.RowsOf(new Id(parent));

        Assert.Equal(expected, string.Join(' ', Texts(rows)));
    }

    [Fact]
    public void RowsOf_WritingThroughTheSpan_ChangesOnlyThatRow()
    {
        var table = SampleTable();

        table.RowsOf(new Id(7))[1] = new Tag("changed");

        Assert.Equal(["1:0", "1:5", "2:3", "7:0", "changed"], Texts(table.Rows));
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(2L)]
    [InlineData(7L)]
    public void RemoveParent_DropsItsRowsAndKeepsTheOrderOfTheRest(long parent)
    {
        var table = SampleTable();

        table.RemoveParent(new Id(parent));

        Assert.Equal(SortedKeys.Where(key => key.Parent != parent), Contents(table));
        Assert.True(table.RowsOf(new Id(parent)).IsEmpty);
    }

    [Fact]
    public void RemoveParent_OnlyParent_LeavesTheTableEmptyAndReusable()
    {
        var table = new ChildTable<Id, Tag>();
        table.Insert(new Id(3), 1, new Tag("b"));
        table.Insert(new Id(3), 0, new Tag("a"));

        table.RemoveParent(new Id(3));

        Assert.Equal(0, table.Count);
        table.Insert(new Id(3), 1, new Tag("again"));
        Assert.Equal([(3L, 1, "again")], Contents(table));
    }

    [Theory]
    [InlineData(3L)]
    [InlineData(100L)]
    public void RemoveParent_WithoutRows_ChangesNothing(long parent)
    {
        var table = SampleTable();

        table.RemoveParent(new Id(parent));

        Assert.Equal(SortedKeys, Contents(table));
    }

    [Theory]
    [InlineData(1L, 0)]
    [InlineData(2L, 3)]
    [InlineData(7L, 1)]
    public void Insert_RepeatedKey_ThrowsAndChangesNothing(long parent, int order)
    {
        var table = SampleTable();

        Assert.Throws<InvalidOperationException>(
            () => table.Insert(new Id(parent), order, new Tag("duplicate")));

        Assert.Equal(SortedKeys, Contents(table));
    }

    [Fact]
    public void Insert_DefaultParent_ThrowsAndChangesNothing()
    {
        var table = SampleTable();

        Assert.Throws<ArgumentOutOfRangeException>(() => table.Insert(default, 0, new Tag("none")));

        Assert.Equal(SortedKeys, Contents(table));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Insert_NegativeOrder_ThrowsAndChangesNothing(int order)
    {
        var table = SampleTable();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => table.Insert(new Id(2), order, new Tag("negative")));

        Assert.Equal(SortedKeys, Contents(table));
    }

    [Fact]
    public void RowsOf_DefaultParent_Throws()
    {
        var table = SampleTable();

        Assert.Throws<ArgumentOutOfRangeException>(() => table.RowsOf(default).Length);
    }

    [Fact]
    public void RemoveParent_DefaultParent_ThrowsAndChangesNothing()
    {
        var table = SampleTable();

        Assert.Throws<ArgumentOutOfRangeException>(() => table.RemoveParent(default));

        Assert.Equal(SortedKeys, Contents(table));
    }

    [Theory]
    [InlineData(3L)]
    [InlineData(8L)]
    [InlineData(long.MaxValue)]
    public void RowsOf_ParentWithoutRows_IsEmpty(long parent)
    {
        var table = SampleTable();

        Assert.True(table.RowsOf(new Id(parent)).IsEmpty);
    }

    [Fact]
    public void RowsOf_EmptyTable_IsEmpty()
    {
        var table = new ChildTable<Id, Tag>();

        Assert.True(table.RowsOf(new Id(1)).IsEmpty);
    }

    [Fact]
    public void Insert_ExtremeKeys_AreAcceptedAndSorted()
    {
        var table = new ChildTable<Id, Tag>();

        table.Insert(new Id(long.MaxValue), int.MaxValue, new Tag("last"));
        table.Insert(new Id(long.MaxValue), 0, new Tag("third"));
        table.Insert(new Id(1), int.MaxValue, new Tag("second"));
        table.Insert(new Id(1), 0, new Tag("first"));

        Assert.Equal(["first", "second", "third", "last"], Texts(table.Rows));
        Assert.Equal(["third", "last"], Texts(table.RowsOf(new Id(long.MaxValue))));
    }

    // Every storage grows on the first insertion and again on the fifth; the row data after both keys.
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Insert_WhenTheRowDataCannotGrow_ChangesNothingAndCanBeRetried(int rowsBefore) =>
        AssertAFailedGrowthChangesNothing(rowsBefore, fail => new ChildTable<Id, Tag>(beforeRowGrowth: fail));

    // The orders grow between the parents and the row data, so both neighbours could be left ahead.
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Insert_WhenTheOrdersCannotGrow_ChangesNothingAndCanBeRetried(int rowsBefore) =>
        AssertAFailedGrowthChangesNothing(
            rowsBefore,
            fail => new ChildTable<Id, Tag>(beforeRowGrowth: null, beforeOrderGrowth: fail));

    [Fact]
    public void ReadOnlyView_ReadsTheKeysAndRowsOfTheTable()
    {
        var table = SampleTable();

        var view = table.ReadOnlyView;

        Assert.Equal(SortedKeys, Contents(view));
    }

    [Fact]
    public void ReadOnlyView_FollowsTheTableThroughInsertionsRemovalsAndWrites()
    {
        var table = new ChildTable<Id, Tag>();
        var view = table.ReadOnlyView;

        // Enough rows to grow every storage several times after the view was taken.
        for (var order = 0; order < OrdersPerParent; order++)
        {
            table.Insert(new Id(2), order, new Tag($"2:{order}"));
        }

        table.Insert(new Id(1), 0, new Tag("1:0"));
        table.RemoveParent(new Id(2));
        table.RowsOf(new Id(1))[0] = new Tag("written by the owner");

        Assert.Equal([(1L, 0, "written by the owner")], Contents(view));
        Assert.Same(view, table.ReadOnlyView);
    }

    [Theory]
    [InlineData(1L, "1:0 1:5")]
    [InlineData(2L, "2:3")]
    [InlineData(7L, "7:0 7:1")]
    [InlineData(3L, "")]
    [InlineData(long.MaxValue, "")]
    public void ReadOnlyView_RowsOf_SpansTheRowsOfTheParentInOrder(long parent, string expected)
    {
        var view = SampleTable().ReadOnlyView;

        var rows = view.RowsOf(new Id(parent));

        Assert.Equal(expected, string.Join(' ', Texts(rows)));
    }

    [Fact]
    public void ReadOnlyView_RowsOfAndOrdersOf_DefaultParent_Throw()
    {
        var view = SampleTable().ReadOnlyView;

        Assert.Throws<ArgumentOutOfRangeException>(() => view.RowsOf(default).Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => view.OrdersOf(default).Length);
    }

    // The whole public surface is listed, so any new way in has to be looked at here.
    [Fact]
    public void ReadOnlyView_OffersNoWayToWriteInsertOrRemove()
    {
        var view = SampleTable().ReadOnlyView.GetType();

        var methods = view.GetMethods().Where(method => method.DeclaringType == view).ToArray();

        Assert.Equal(
            ["OrdersOf", "RowsOf", "get_Count", "get_Orders", "get_Parents", "get_Rows"],
            methods.Select(method => method.Name).Order(StringComparer.Ordinal));
        Assert.All(methods, method =>
        {
            Assert.False(method.ReturnType.IsByRef, method.Name);
            Assert.False(
                method.ReturnType.IsGenericType && method.ReturnType.GetGenericTypeDefinition() == typeof(Span<>),
                method.Name);
        });
        Assert.Empty(view.GetFields());
        Assert.Empty(view.GetConstructors());
    }

    [Theory]
    [InlineData(1L, "0 5")]
    [InlineData(2L, "3")]
    [InlineData(7L, "0 1")]
    [InlineData(3L, "")]
    [InlineData(long.MaxValue, "")]
    public void OrdersOf_Parent_SpansTheOrdersOfItsRows(long parent, string expected)
    {
        var table = SampleTable();

        Assert.Equal(expected, string.Join(' ', table.OrdersOf(new Id(parent)).ToArray()));
        Assert.Equal(expected, string.Join(' ', table.ReadOnlyView.OrdersOf(new Id(parent)).ToArray()));
    }

    [Fact]
    public void OrdersOf_DefaultParent_Throws()
    {
        var table = SampleTable();

        Assert.Throws<ArgumentOutOfRangeException>(() => table.OrdersOf(default).Length);
    }

    [Fact]
    public void OrdersOf_EmptyTable_IsEmpty()
    {
        var table = new ChildTable<Id, Tag>();

        Assert.True(table.ReadOnlyView.OrdersOf(new Id(1)).IsEmpty);
    }

    private static List<(long Parent, int Order, string Text)> Contents(ReadOnlyChildTable<Id, Tag> view) =>
        Contents(view.Count, view.Parents, view.Orders, view.Rows);

    private static void AssertAFailedGrowthChangesNothing(
        int rowsBefore,
        Func<Action, ChildTable<Id, Tag>> createTable)
    {
        var isFailing = false;
        var table = createTable(() =>
        {
            if (isFailing)
            {
                throw new GrowthFailureException();
            }
        });
        // The second key is held back, so that after other rows its insertion falls in the middle.
        (long Parent, int Order, string Text)[] before = [.. SortedKeys.Where((_, i) => i != 1).Take(rowsBefore)];
        foreach (var (parent, order, text) in before)
        {
            table.Insert(new Id(parent), order, new Tag(text));
        }

        var (newParent, newOrder, newText) = SortedKeys[1];
        isFailing = true;

        Assert.Throws<GrowthFailureException>(
            () => table.Insert(new Id(newParent), newOrder, new Tag(newText)));

        Assert.Equal(before, Contents(table));

        isFailing = false;
        table.Insert(new Id(newParent), newOrder, new Tag(newText));
        Assert.Equal(before.Append(SortedKeys[1]).OrderBy(key => (key.Parent, key.Order)), Contents(table));
    }

    // Parent 1 has more rows than parent 2, so removing either leaves slots nothing overwrites.
    [Theory]
    [InlineData(1L)]
    [InlineData(2L)]
    public void RemoveParent_StopsHoldingWhatItsRowsReferenced(long removed)
    {
        var table = new ChildTable<Id, Holder>();
        var held = Hold(table, removed);

        table.RemoveParent(new Id(removed));
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(held, reference => Assert.False(reference.IsAlive));
        GC.KeepAlive(table);
    }

    // Not inlined, so that no local of the test keeps the targets alive.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> Hold(ChildTable<Id, Holder> table, long watchedParent)
    {
        var watched = new List<WeakReference>();
        (long Parent, int Order)[] keys = [(1, 0), (1, 1), (1, 2), (2, 0)];
        foreach (var (parent, order) in keys)
        {
            var target = new object();
            table.Insert(new Id(parent), order, new Holder(target));
            if (parent == watchedParent)
            {
                watched.Add(new WeakReference(target));
            }
        }

        return watched;
    }

    private static ChildTable<Id, Tag> SampleTable()
    {
        var table = new ChildTable<Id, Tag>();
        foreach (var (parent, order, text) in SortedKeys)
        {
            table.Insert(new Id(parent), order, new Tag(text));
        }

        return table;
    }

    private static List<(long Parent, int Order, string Text)> Contents(ChildTable<Id, Tag> table) =>
        Contents(table.Count, table.Parents, table.Orders, table.Rows);

    private static List<(long Parent, int Order, string Text)> Contents(
        int count,
        ReadOnlySpan<Id> parents,
        ReadOnlySpan<int> orders,
        ReadOnlySpan<Tag> rows)
    {
        Assert.Equal(count, parents.Length);
        Assert.Equal(count, orders.Length);
        Assert.Equal(count, rows.Length);

        var contents = new List<(long, int, string)>(count);
        for (var row = 0; row < count; row++)
        {
            contents.Add((parents[row].Value, orders[row], rows[row].Text));
        }

        return contents;
    }

    private static string[] Texts(ReadOnlySpan<Tag> rows)
    {
        var texts = new string[rows.Length];
        for (var row = 0; row < rows.Length; row++)
        {
            texts[row] = rows[row].Text;
        }

        return texts;
    }

    // A row that names itself, so a misplaced value shows in the assertion.
    private readonly record struct Tag(string Text);

    private readonly record struct Holder(object Target);

    private sealed class GrowthFailureException : Exception;

    private readonly record struct Id : IEntityId<Id>
    {
        public Id(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
