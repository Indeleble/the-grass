using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// Free evaporation of the sheet and the cover of its shore (hydrology story 020, F4).
public sealed class OpenWaterEvaporationTests
{
    private const int Side = 16;
    private const int ChunkSide = 8;
    private const int Cells = Side * Side;
    private const int One = 65_536;
    private const int Quarter = One / 4;

    // 1 mm over a cell is 40 units of 0.1 L, of 65,536 units f each.
    private const double FinePerMm = 40.0 * 65_536;
    private const long Fine = 65_536;
    private const int UnitsPerMm = 40;

    private static readonly GridShape Shape = new(Side, Side, ChunkSide);
    private static readonly CellIndex Pond = At(5, 5);

    private static CellIndex At(int column, int row) => new((row * Side) + column);

    private static long Q16(double fraction) => (long)(fraction * One);

    private static EvaporationConditions Conditions(double et0Mm, double shade, int cover = 0) =>
        new((long)(et0Mm * FinePerMm), (int)Q16(shade))
        {
            CoverQ16 = Enumerable.Repeat(cover, Cells).ToArray(),
            ShoreRadiusCells = 1,
        };

    // What the cell holds on the sheet, in units f, the remainder included.
    private static long Held(WaterState sheet, SoilWater soil, CellIndex cell) =>
        (sheet.WaterAt(cell) * Fine) + soil.RemainderAt(cell);

    private static long RunDay(OpenWaterEvaporation evaporation, WaterState sheet, in EvaporationConditions conditions)
    {
        long total = 0;
        for (var step = 0; step < 4; step++)
        {
            total += evaporation.Run(Quarter, sheet, conditions, WaterTestValley.Runner);
        }

        return total;
    }

    // CA-13a: ET0 7, shade 0.4 and shore at 50 %: 5.6 mm in the natural day.
    [Fact]
    public void Pond_InSummer_LosesFivePointSixMillimetresADay()
    {
        var soil = new SoilWater(Shape);
        var sheet = new WaterState(Shape);
        sheet.SetWater(Pond, 20 * UnitsPerMm);

        var taken = RunDay(new OpenWaterEvaporation(soil), sheet, Conditions(7, 0.4, cover: (int)Q16(0.5)));

        Assert.Equal(5.6, taken / FinePerMm, 3);
        Assert.Equal((20 * UnitsPerMm * Fine) - taken, Held(sheet, soil, Pond));
    }

    // CA-13b: it never goes below zero.
    [Fact]
    public void Sheet_ThinnerThanTheDemand_DriesToZeroAndNoFurther()
    {
        var soil = new SoilWater(Shape);
        var sheet = new WaterState(Shape);
        sheet.SetWater(Pond, UnitsPerMm);

        var taken = RunDay(new OpenWaterEvaporation(soil), sheet, Conditions(7, 0.4, cover: (int)Q16(0.5)));

        Assert.Equal(UnitsPerMm * Fine, taken);
        Assert.Equal(0, sheet.WaterAt(Pond));
        Assert.Equal(0, soil.RemainderAt(Pond));
    }

    // The part of a unit that is not taken waits in the remainder, so nothing is lost to the rounding.
    [Fact]
    public void Evaporation_OfLessThanAUnit_WaitsInTheRemainderOfTheCell()
    {
        var soil = new SoilWater(Shape);
        var sheet = new WaterState(Shape);
        sheet.SetWater(Pond, 10);

        var taken = new OpenWaterEvaporation(soil).Run(Quarter / 100, sheet, Conditions(1, 0), WaterTestValley.Runner);

        Assert.True(taken is > 0 and < Fine);
        Assert.Equal((10 * Fine) - taken, Held(sheet, soil, Pond));
    }

    // CA-45: with a sheet it evaporates as free water in that substep; without one it does not touch the cell.
    [Fact]
    public void Run_OnlyDriesTheCellsThatHaveASheetInThatSubstep()
    {
        var soil = new SoilWater(Shape);
        var sheet = new WaterState(Shape);
        var evaporation = new OpenWaterEvaporation(soil);
        sheet.SetWater(Pond, UnitsPerMm);
        var conditions = Conditions(8, 0);

        var first = evaporation.Run(Quarter, sheet, conditions, WaterTestValley.Runner);
        sheet.SetWater(Pond, 0);
        var second = evaporation.Run(Quarter, sheet, conditions, WaterTestValley.Runner);

        Assert.True(first > 0);
        Assert.Equal(0, second);
    }

    // D19: the cells of any chunk dry the same, however the surface chooses the chunks it computes.
    [Fact]
    public void Run_DriesTheSheetOfEveryChunkTheSame()
    {
        var soil = new SoilWater(Shape);
        var sheet = new WaterState(Shape);
        var far = At(Side - 2, Side - 2);
        sheet.SetWater(Pond, 20);
        sheet.SetWater(far, 20);

        new OpenWaterEvaporation(soil).Run(Quarter, sheet, Conditions(8, 0), WaterTestValley.Runner);

        Assert.Equal(Held(sheet, soil, Pond), Held(sheet, soil, far));
        Assert.True(Held(sheet, soil, far) < 20 * Fine);
    }

    // Hydrology 056: two cells of visible water shade each other as they were at the start, whichever dries first.
    [Fact]
    public void Run_ReadsTheShoreOfTheSheetAtItsStart()
    {
        var soil = new SoilWater(Shape);
        var sheet = new WaterState(Shape);
        var beside = At(6, 5);
        sheet.SetWater(Pond, 4);
        sheet.SetWater(beside, 4);
        var conditions = Conditions(0.2, 0.9, cover: (int)Q16(0.9)) with { VisibleWaterUnits = 4 };

        new OpenWaterEvaporation(soil).Run(Quarter, sheet, conditions, WaterTestValley.Runner);

        Assert.True(sheet.WaterAt(Pond) < 4, "the first cell is no longer visible water when the second dries");
        Assert.Equal(Held(sheet, soil, Pond), Held(sheet, soil, beside));
    }

    [Fact]
    public void Run_SharedOutByRows_DriesTheSameInAnyOrderAndWith1Or16Threads()
    {
        var order = new ReversedRunner();
        var conditions = Conditions(3, 0.9, cover: (int)Q16(0.9)) with { ShoreRadiusCells = 2, VisibleWaterUnits = 30 };

        var one = RunScattered(conditions, new PooledPartitionRunner(1));

        Assert.True(one.Taken > 0);
        Assert.Equal(one, RunScattered(conditions, order));
        Assert.Equal(one, RunScattered(conditions, new PooledPartitionRunner(16)));
        Assert.NotEmpty(order.Sections);
        Assert.All(order.Sections, partitions => Assert.Equal(Side, partitions));
    }

    private static (long Taken, string Cells) RunScattered(EvaporationConditions conditions, IPartitionRunner runner)
    {
        var soil = new SoilWater(Shape);
        var sheet = new WaterState(Shape);
        for (var cell = 0; cell < Cells; cell++)
        {
            sheet.SetWater(new CellIndex(cell), cell % 3 == 0 ? 0 : 20 + (cell * 7 % 40));
        }

        var evaporation = new OpenWaterEvaporation(soil);
        long taken = 0;
        for (var substep = 0; substep < 6; substep++)
        {
            taken += evaporation.Run(Quarter, sheet, conditions, runner);
        }

        return (taken, string.Join(
            ';', Enumerable.Range(0, Cells).Select(cell => Held(sheet, soil, new CellIndex(cell)))));
    }

    // CA-13d: the mean of the cover around the cell, water that is visible counting as no cover.
    [Fact]
    public void ShoreCover_IsTheMeanOfTheCellsAroundWithVisibleWaterAsZero()
    {
        var cover = new int[Cells];
        var sheet = new WaterState(Shape);
        cover[At(4, 5).Value] = (int)Q16(0.8);
        cover[At(6, 5).Value] = (int)Q16(0.4);
        cover[At(5, 4).Value] = (int)Q16(0.6);
        sheet.SetWater(At(5, 4), 4);
        sheet.SetWater(Pond, 40);

        var shore = ShoreCover.At(Shape, Pond, radiusCells: 1, cover, sheet, visibleWaterUnits: 4);

        Assert.Equal(0.3, shore / (double)One, 3);
    }

    [Fact]
    public void ShoreCover_WithNoDryCellInTheRadius_IsZero()
    {
        var cover = Enumerable.Repeat((int)Q16(0.9), Cells).ToArray();
        var sheet = new WaterState(Shape);
        foreach (var cell in new[] { At(4, 5), At(6, 5), At(5, 4), At(5, 6) })
        {
            sheet.SetWater(cell, 40);
        }

        Assert.Equal(0, ShoreCover.At(Shape, Pond, radiusCells: 1, cover, sheet, visibleWaterUnits: 4));
    }

    [Fact]
    public void ShoreCover_AtTheEdgeOfTheMap_CountsOnlyTheCellsThatExist()
    {
        var cover = Enumerable.Repeat((int)Q16(0.5), Cells).ToArray();

        var shore = ShoreCover.At(Shape, At(0, 0), radiusCells: 1, cover, new WaterState(Shape), visibleWaterUnits: 4);

        Assert.Equal(0.5, shore / (double)One, 3);
    }
}
