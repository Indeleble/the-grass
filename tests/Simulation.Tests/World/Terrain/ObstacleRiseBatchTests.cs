using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// A batch of rises sorted by cell is set cell by cell, or merged into the table in one pass if it adds or
// removes many rows.
public class ObstacleRiseBatchTests
{
    private const int Seed = 14;
    private const int CellRange = 40;

    private static CellThickness On(int cell, int rise) => new(new CellIndex(cell), rise);

    private static ObstacleRiseRow Row(int cell, int rise) => new(new CellIndex(cell), rise);

    private static CellIndex[] Cells(params int[] cells) => cells.Select(cell => new CellIndex(cell)).ToArray();

    private static ObstacleRises TableOf(params CellThickness[] rises)
    {
        var table = new ObstacleRises();
        foreach (var (cell, rise) in rises)
        {
            table.Set(cell, rise);
        }

        return table;
    }

    // Ten rows added or removed, enough to merge; rows 0 and 30 lie before and after the cells of the batch.
    [Fact]
    public void Apply_ABatch_MergesItAndReturnsTheChangedCellsInOrder()
    {
        var table = TableOf(On(0, 1), On(2, 1), On(4, 1), On(6, 1), On(8, 1), On(30, 1));
        var added = Enumerable.Range(9, 8).ToArray();

        var changed = table.Apply(
            [On(1, 5), On(4, 0), On(6, 1), On(8, 2), .. added.Select(cell => On(cell, 3))]);

        Assert.Equal(
            [Row(0, 1), Row(1, 5), Row(2, 1), Row(6, 1), Row(8, 2), .. added.Select(cell => Row(cell, 3)), Row(30, 1)],
            table.All.ToArray());
        Assert.Equal(Cells([1, 4, 8, .. added]), changed);
    }

    // A batch that adds no row moves none, whatever its size: a finished wall segment raises about 4 cells.
    [Theory]
    [InlineData(4)]
    [InlineData(64)]
    public void Apply_NewValuesAtTheStartOfALargeTable_DoesNotCopyTheRows(int size)
    {
        const int rows = 10_000;
        var table = TableOf(Enumerable.Range(0, rows).Select(cell => On(cell, 1)).ToArray());
        var batch = Enumerable.Range(0, size).Select(cell => On(cell, 2)).ToArray();

        var before = GC.GetAllocatedBytesForCurrentThread();
        var changed = table.Apply(batch);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(size, changed.Count);
        Assert.InRange(allocated, 0, 4_096);
    }

    // The model is a sorted dictionary of its own, changed one entry at a time.
    [Fact]
    public void Apply_RandomBatches_MatchSettingEveryCellInTurn()
    {
        var random = new Random(Seed);
        var table = new ObstacleRises();
        var model = new SortedDictionary<int, int>();

        for (var round = 0; round < 500; round++)
        {
            // Few cells and rises, so that repeats, removals and values that stay are all common.
            // Up to 100 changes, so that both small and large batches come up.
            var batch = Enumerable.Range(0, random.Next(0, 100))
                .Select(_ => On(random.Next(CellRange), random.Next(0, 4)))
                .OrderBy(change => change.Cell.Value)
                .ToArray();
            var expected = new SortedSet<int>();
            foreach (var (cell, rise) in batch)
            {
                if (rise != model.GetValueOrDefault(cell.Value))
                {
                    expected.Add(cell.Value);
                }

                model[cell.Value] = rise;
                if (rise == 0)
                {
                    model.Remove(cell.Value);
                }
            }

            var changed = table.Apply(batch);

            Assert.Equal(Cells(expected.ToArray()), changed);
            Assert.Equal(model.Select(entry => Row(entry.Key, entry.Value)), table.All.ToArray());
            Assert.All(Enumerable.Range(0, CellRange), cell =>
                Assert.Equal(model.GetValueOrDefault(cell), table.Of(new CellIndex(cell))));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Apply_ABatchThatChangesNothing_LeavesTheTableAndReturnsNoCell(bool isEmpty)
    {
        var table = TableOf(On(3, 2), On(7, 4));
        CellThickness[] batch = isEmpty ? [] : [On(1, 0), On(3, 2), On(7, 4), On(9, 0)];

        var changed = table.Apply(batch);

        Assert.Empty(changed);
        Assert.Equal([Row(3, 2), Row(7, 4)], table.All.ToArray());
    }
}
