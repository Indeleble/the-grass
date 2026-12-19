using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The bank beside each cell (historia hidrologia-026; hydrology rule 14) on a map of real size: the cost of finding it
/// is bounded by the points near the cell, not by the whole centre line, and the result is that of comparing every
/// point.
/// </summary>
public sealed class BankElevationTests
{
    private const int MmPerMetre = 1000;

    // The channel of a 4 km map with a point by cell, as the review measured it, and a floodplain row 20 m away.
    private const int LongChannelCells = 2000;
    private const int FloodplainRow = 10;

    // With zones as wide as the tolerance, a cell 20 m from the channel looks at most two zones either way along it,
    // five zones of 30 points: 150 distances. A pass over the whole line would be 2000.
    private const int MostDistancesPerCell = 200;

    [Fact]
    public void TheBankOfACell_LooksOnlyAtThePointsNearIt()
    {
        var shape = new GridShape(LongChannelCells, 64, 16);
        var points = Enumerable.Range(0, LongChannelCells)
            .Select(x => new ChannelBankPoint(Centre(shape, new GridCell(x, 0)), new Elevation(10_000 + x)))
            .ToArray();
        var banks = new BankElevation(shape, points, 60);

        for (var x = 0; x < LongChannelCells; x++)
        {
            Assert.True(banks.TryGetAt(shape.IndexOf(new GridCell(x, FloodplainRow)), out _));
        }

        Assert.InRange(banks.DistancesMeasured, 1, (long)LongChannelCells * MostDistancesPerCell);
    }

    // The bank is worked out once per cell in the daily step of a large flood, so it must leave no garbage behind. The
    // first half of the floodplain row warms the lists to the most points a cell sees (five zones away from the ends);
    // the cells of the second half, not yet worked out, see no more than that and walk three rings each, so whatever
    // they allocate is garbage by zone or by cell, and the tolerance is 0 bytes.
    [Fact]
    public void WorkingOutTheBankOfACell_AllocatesNothing_OnceWarm()
    {
        var shape = new GridShape(LongChannelCells, 64, 16);
        var points = Enumerable.Range(0, LongChannelCells)
            .Select(x => new ChannelBankPoint(Centre(shape, new GridCell(x, 0)), new Elevation(10_000 + x)))
            .ToArray();
        var banks = new BankElevation(shape, points, 60);
        for (var x = 0; x < LongChannelCells / 2; x++)
        {
            _ = banks.TryGetAt(shape.IndexOf(new GridCell(x, FloodplainRow)), out _);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var x = LongChannelCells / 2; x < LongChannelCells; x++)
        {
            _ = banks.TryGetAt(shape.IndexOf(new GridCell(x, FloodplainRow)), out _);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // A meander whose loops come within the tolerance of each other, with banks that rise and fall along it.
    [Theory]
    [InlineData(0)]
    [InlineData(0.7)]
    [InlineData(15)]
    [InlineData(60)]
    [InlineData(500)]
    public void TheBankOfEveryCell_IsThatOfComparingEveryPoint_BesideACurvedChannel(double toleranceM)
    {
        var shape = new GridShape(64, 64, 16);
        var points = Meander();
        var banks = new BankElevation(shape, points, toleranceM);

        for (var index = 0; index < shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            Assert.True(banks.TryGetAt(cell, out var bank));
            Assert.Equal(BruteForceBank(points, Centre(shape, shape.CellAt(cell)), toleranceM), bank.Units);
        }
    }

    // Every 0.5 m along a sine of 30 m around z = 64 m, 20 m of wavelength over 128 m, in a shuffled order.
    private static ChannelBankPoint[] Meander()
    {
        var points = Enumerable.Range(0, 256)
            .Select(step =>
            {
                var t = step * 0.5;
                var z = 64 + (30 * Math.Sin(t / 20 * 2 * Math.PI));
                var bank = 20_000 - (step * 20) + (step % 7 * 900);
                return new ChannelBankPoint(
                    new Mm2((int)Math.Round(t * MmPerMetre), (int)Math.Round(z * MmPerMetre)), new Elevation(bank));
            })
            .ToArray();

        return [.. points.Where((_, i) => i % 2 == 1).Reverse(), .. points.Where((_, i) => i % 2 == 0)];
    }

    private static int BruteForceBank(ChannelBankPoint[] points, Mm2 centre, double toleranceM)
    {
        var reach = points.Min(point => Distance(centre, point.Position)) + (toleranceM * MmPerMetre);
        return points.Where(point => Distance(centre, point.Position) <= reach).Max(point => point.Bank.Units);
    }

    private static double Distance(Mm2 from, Mm2 to)
    {
        var dx = (long)to.X - from.X;
        var dz = (long)to.Z - from.Z;
        return TheGrass.ModApi.Numerics.DetMath.Sqrt((double)((dx * dx) + (dz * dz)));
    }

    private static Mm2 Centre(GridShape shape, GridCell at) => new(
        (at.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2),
        (at.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));
}
