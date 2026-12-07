using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class AttachedColumnTests
{
    private const int RandomOperations = 2_000;
    private const int Width = 3;
    private const int ManyRows = 1_000;
    private const string Needs = "needs.update";
    private const string Attributes = "attributes.update";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261204)]
    public void RandomAddsRemovalsAndCompactions_KeepEveryColumnAlignedWithTheIds(int seed)
    {
        var random = new Random(seed);
        var table = new EntityTable<Id>();
        var narrow = table.AddColumn<long>(Needs);
        var wide = table.AddWideColumn<long>(Attributes, Width);

        for (var step = 0; step < RandomOperations; step++)
        {
            switch (random.Next(10))
            {
                case < 5:
                    table.Add();
                    Tag(table, narrow, wide, table.Count - 1);
                    break;
                case < 9 when table.Count > 0:
                    table.MarkRemoved(random.Next(table.Count));
                    break;
                default:
                    table.Compact();
                    break;
            }

            AssertAligned(table, narrow, wide);
        }

        table.Compact();
        AssertAligned(table, narrow, wide);
        Assert.NotEqual(0, table.Count);
    }

    [Fact]
    public void AddColumn_OnATableWithRows_GivesTheInitialValueToOldAndNewRows()
    {
        var table = TableWith(ManyRows);
        table.MarkRemoved(0);

        var column = table.AddColumn(Needs, 7);
        table.Add();

        Assert.Equal(ManyRows + 1, column.Count);
        Assert.Equal(ManyRows + 1, column.Rows.Length);
        Assert.All(column.Rows.ToArray(), value => Assert.Equal(7, value));
        Assert.Equal(Needs, column.OwnerSystemId);
    }

    [Fact]
    public void NewRow_AfterCompaction_GetsTheInitialValueNotALeftover()
    {
        var table = TableWith(3);
        var column = table.AddColumn(Needs, 7);
        column[2] = 99;
        table.MarkRemoved(2);
        table.Compact();

        table.Add();

        Assert.Equal(7, column[2]);
    }

    [Fact]
    public void Columns_OfDifferentOwners_AreIndependent()
    {
        var table = TableWith(2);
        var first = table.AddColumn(Needs, 1);
        var second = table.AddColumn(Attributes, 2);

        first[0] = 10;
        first.Rows[1] = 11;

        Assert.Equal([10, 11], first.Rows.ToArray());
        Assert.Equal([2, 2], second.Rows.ToArray());
        Assert.Equal(Attributes, second.OwnerSystemId);
    }

    [Fact]
    public void ReadOnlyView_FollowsTheColumnThroughStructuralChanges()
    {
        var table = TableWith(2);
        var column = table.AddColumn(Needs, 7);
        var view = column.ReadOnlyView;

        column[1] = 8;
        for (var i = 0; i < ManyRows; i++)
        {
            table.Add();
        }

        table.MarkRemoved(0);
        table.Compact();

        Assert.Equal(Needs, view.OwnerSystemId);
        Assert.Equal(column.Count, view.Count);
        Assert.Equal(8, view[0]);
        Assert.Equal(column.Rows.ToArray(), view.Rows.ToArray());
        Assert.Same(view, column.ReadOnlyView);
    }

    [Theory]
    [InlineData(typeof(ReadOnlyColumn<int>))]
    [InlineData(typeof(ReadOnlyWideColumn<int>))]
    public void ReadOnlyViews_OfferNoWayToWrite(Type view)
    {
        var methods = view.GetMethods().Where(method => method.DeclaringType == view).ToArray();

        Assert.NotEmpty(methods);
        Assert.All(methods, method =>
        {
            Assert.False(method.Name.StartsWith("set_", StringComparison.Ordinal), method.Name);
            Assert.NotEqual(typeof(Span<int>), method.ReturnType);
            Assert.True(
                !method.ReturnType.IsByRef
                    || method.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(InAttribute)),
                method.Name);
        });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(Width)]
    [InlineData(40)]
    public void WideColumn_HasRowsTimesWidthValuesWithTheInitialOne(int width)
    {
        var table = TableWith(5);

        var column = table.AddWideColumn(Attributes, width, 7);
        table.Add();

        Assert.Equal(width, column.Width);
        Assert.Equal(6, column.Count);
        Assert.Equal(6 * width, column.Values.Length);
        Assert.Equal(width, column.RowAt(5).Length);
        Assert.All(column.Values.ToArray(), value => Assert.Equal(7, value));
        Assert.Equal(Attributes, column.OwnerSystemId);
    }

    [Fact]
    public void WideColumn_CompactionMovesWholeRows_AndTheViewSeesThem()
    {
        var table = TableWith(3);
        var column = table.AddWideColumn<int>(Attributes, 2);
        int[] values = [10, 11, 20, 21, 30, 31];
        values.CopyTo(column.Values);
        var view = column.ReadOnlyView;

        table.MarkRemoved(1);
        table.Compact();

        Assert.Equal([10, 11, 30, 31], column.Values.ToArray());
        Assert.Equal([30, 31], view.RowAt(1).ToArray());
        Assert.Equal(column.Values.ToArray(), view.Values.ToArray());
        Assert.Equal((2, 2, Attributes), (view.Count, view.Width, view.OwnerSystemId));
        Assert.Same(view, column.ReadOnlyView);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void AddWideColumn_WidthNotPositive_Throws(int width)
    {
        var table = TableWith(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => table.AddWideColumn<int>(Attributes, width));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void RowOutsideTheColumn_Throws(int row)
    {
        var table = TableWith(2);
        var narrow = table.AddColumn<int>(Needs);
        var wide = table.AddWideColumn<int>(Attributes, Width);

        Assert.Throws<ArgumentOutOfRangeException>(() => narrow[row]);
        Assert.Throws<ArgumentOutOfRangeException>(() => narrow.ReadOnlyView[row]);
        Assert.Throws<ArgumentOutOfRangeException>(() => wide.RowAt(row).Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => wide.ReadOnlyView.RowAt(row).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void AddingAColumn_WithoutAnOwnerSystem_Throws(string? owner)
    {
        var table = TableWith(1);

        Assert.ThrowsAny<ArgumentException>(() => table.AddColumn<int>(owner!));
        Assert.ThrowsAny<ArgumentException>(() => table.AddWideColumn<int>(owner!, Width));
    }

    [Fact]
    public void AddingAColumn_AfterTheRegistryIsClosed_Throws()
    {
        var table = TableWith(1);
        var column = table.AddColumn(Needs, 7);
        table.CloseColumnRegistry();
        table.CloseColumnRegistry();

        Assert.Throws<InvalidOperationException>(() => table.AddColumn<int>(Needs));
        Assert.Throws<InvalidOperationException>(() => table.AddWideColumn<int>(Attributes, Width));

        table.Add();
        Assert.Equal([7, 7], column.Rows.ToArray());
    }

    [Fact]
    public void ColumnsWithoutAnInitialValue_GiveNewRowsTheDefault()
    {
        var table = TableWith(1);
        var narrow = table.AddColumn<int>(Needs);
        var wide = table.AddWideColumn<int>(Attributes, 2);
        narrow[0] = 5;
        wide.RowAt(0).Fill(5);
        table.MarkRemoved(0);
        table.Compact();

        table.Add();

        Assert.Equal([0], narrow.Rows.ToArray());
        Assert.Equal([0, 0], wide.Values.ToArray());
    }

    // The traversal rule of the columns (TD-062): the spans are raw and still hold the marked rows.
    [Fact]
    public void ColumnSpans_HoldMarkedRowsUntilCompaction_AndLiveRowsSkipsThem()
    {
        var table = TableWith(3);
        var column = table.AddColumn<int>(Needs);
        int[] values = [10, 20, 30];
        values.CopyTo(column.Rows);

        table.MarkRemoved(1);

        Assert.Equal(values, column.Rows.ToArray());
        Assert.Equal([10, 30], LiveValues(table, column));
        table.Compact();
        Assert.Equal([10, 30], column.Rows.ToArray());
    }

    [Fact]
    public void Compact_InAColumnWithReferences_ReleasesWhatTheRemovedRowsHeld()
    {
        var table = TableWith(2);
        var narrow = table.AddColumn<Holder>(Needs);
        var wide = table.AddWideColumn<Holder>(Attributes, 2);
        var held = Hold(narrow, wide);

        // The first removal moves row 1 down and leaves its old copy past the end.
        table.MarkRemoved(0);
        table.Compact();
        table.MarkRemoved(0);
        table.Compact();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(held, reference => Assert.False(reference.IsAlive));
        GC.KeepAlive(table);
    }

    [Fact]
    public void AddAndCompact_WithColumnsInSteadyState_DoNotAllocate()
    {
        var table = TableWith(ManyRows);
        table.AddColumn<int>(Needs);
        table.AddWideColumn<int>(Attributes, Width);
        ReplaceEveryOtherRow(table);
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var round = 0; round < 10; round++)
        {
            ReplaceEveryOtherRow(table);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // Not inlined, so no local of the test keeps the objects alive.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] Hold(Column<Holder> narrow, WideColumn<Holder> wide)
    {
        var held = new List<WeakReference>();
        for (var row = 0; row < narrow.Count; row++)
        {
            narrow[row] = Remember(held);
            foreach (ref var slot in wide.RowAt(row))
            {
                slot = Remember(held);
            }
        }

        return [.. held];
    }

    private static Holder Remember(List<WeakReference> held)
    {
        var target = new object();
        held.Add(new WeakReference(target));
        return new Holder(target);
    }

    private static void ReplaceEveryOtherRow(EntityTable<Id> table)
    {
        for (var row = 0; row < table.Count; row += 2)
        {
            table.MarkRemoved(row);
        }

        table.Compact();
        while (table.Count < ManyRows)
        {
            table.Add();
        }
    }

    // Each owner writes values derived from the id, so a misaligned row shows.
    private static void Tag(EntityTable<Id> table, Column<long> narrow, WideColumn<long> wide, int row)
    {
        var id = table.IdAt(row).Value;
        narrow[row] = id;
        for (var slot = 0; slot < Width; slot++)
        {
            wide.RowAt(row)[slot] = (id * Width) + slot;
        }
    }

    private static void AssertAligned(EntityTable<Id> table, Column<long> narrow, WideColumn<long> wide)
    {
        Assert.Equal(table.Count, narrow.Count);
        Assert.Equal(table.Count, wide.Count);
        Assert.Equal(table.Count * Width, wide.Values.Length);
        for (var row = 0; row < table.Count; row++)
        {
            var id = table.IdAt(row).Value;
            Assert.Equal(id, narrow[row]);
            Assert.Equal([id * Width, (id * Width) + 1, (id * Width) + 2], wide.RowAt(row).ToArray());
        }
    }

    private static List<int> LiveValues(EntityTable<Id> table, Column<int> column)
    {
        var values = new List<int>();
        foreach (var row in table.LiveRows)
        {
            values.Add(column[row]);
        }

        return values;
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

    private readonly record struct Holder(object Target);

    private readonly record struct Id : IEntityId<Id>
    {
        public Id(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
