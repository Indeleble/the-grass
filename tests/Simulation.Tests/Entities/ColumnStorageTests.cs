using System;
using System.Linq;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class ColumnStorageTests
{
    private const int Width = 3;

    [Theory]
    [InlineData(-1, 1, "firstRow")]
    [InlineData(int.MinValue, 0, "firstRow")]
    [InlineData(4, 0, "firstRow")]
    [InlineData(int.MaxValue, 1, "firstRow")]
    [InlineData(0, -1, "rowCount")]
    [InlineData(1, -1, "rowCount")]
    [InlineData(3, -1, "rowCount")]
    [InlineData(0, int.MinValue, "rowCount")]
    [InlineData(0, 4, "rowCount")]
    [InlineData(2, 2, "rowCount")]
    [InlineData(3, 1, "rowCount")]
    [InlineData(1, int.MaxValue, "rowCount")]
    public void RemoveRange_InvalidArguments_ThrowAndChangeNothing(int firstRow, int rowCount, string rejected)
    {
        foreach (var width in new[] { 1, Width })
        {
            var storage = Numbered(width, rows: 3);

            var error = Assert.Throws<ArgumentOutOfRangeException>(() => storage.RemoveRange(firstRow, rowCount));

            Assert.Equal(rejected, error.ParamName);
            Assert.Equal(3, storage.Count);
            Assert.Equal(ValuesOfRows(width, 0, 1, 2), storage.Values.ToArray());
        }
    }

    // First row, row count and the rows that survive out of five.
    public static readonly TheoryData<int, int, int[]> Removals = new()
    {
        { 0, 0, [0, 1, 2, 3, 4] },
        { 5, 0, [0, 1, 2, 3, 4] },
        { 0, 1, [1, 2, 3, 4] },
        { 1, 2, [0, 3, 4] },
        { 4, 1, [0, 1, 2, 3] },
        { 0, 5, [] },
    };

    [Theory]
    [MemberData(nameof(Removals))]
    public void RemoveRange_WideRows_DropsWholeRowsKeepingTheOrderOfTheRest(
        int firstRow, int rowCount, int[] survivors)
    {
        var storage = Numbered(Width, rows: 5);

        storage.RemoveRange(firstRow, rowCount);

        Assert.Equal(survivors.Length, storage.Count);
        Assert.Equal(ValuesOfRows(Width, survivors), storage.Values.ToArray());
    }

    // Four rows fill the initial capacity, so these insertions also cross a growth.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void InsertAt_WideRows_MovesWholeRowsAndFillsTheNewOne(int at)
    {
        const int Inserted = -7;
        var storage = Numbered(Width, rows: 4);

        storage.InsertAt(at, Inserted);

        var expected = ValuesOfRows(Width, 0, 1, 2, 3).ToList();
        expected.InsertRange(at * Width, Enumerable.Repeat(Inserted, Width));
        Assert.Equal(5, storage.Count);
        Assert.Equal(expected, storage.Values.ToArray());
    }

    // Whoever adds many rows to several storages reserves first, so that no append can fail halfway.
    [Fact]
    public void ReserveRows_ThenThatManyAppends_GrowsOnlyOnce()
    {
        var growths = 0;
        var storage = new ColumnStorage<int>(Width, () => growths++);
        storage.Append(1);

        storage.ReserveRows(20);
        var reserved = growths;
        for (var row = 0; row < 20; row++)
        {
            storage.Append(2);
        }

        Assert.Equal(reserved, growths);
        Assert.Equal(2, growths);
        Assert.Equal(21, storage.Count);
    }

    // Every value names its row and its offset inside it, so a misplaced one shows.
    private static ColumnStorage<int> Numbered(int width, int rows)
    {
        var storage = new ColumnStorage<int>(width);
        for (var row = 0; row < rows; row++)
        {
            storage.Append(0);
            ValuesOfRows(width, row).CopyTo(storage.RowAt(row));
        }

        return storage;
    }

    private static int[] ValuesOfRows(int width, params int[] rows) =>
        [.. rows.SelectMany(row => Enumerable.Range((row + 1) * 10, width))];
}
