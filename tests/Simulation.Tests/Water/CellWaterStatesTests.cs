using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The states of the day by cell and the days without visible water (historia hidrologia-025): evaluated on the photo
/// of the last step of the day, one evaluation per game day.
/// </summary>
public sealed class CellWaterStatesTests
{
    private const double VisibleMinDepthM = 0.05;
    private const double DryMaxMoisturePct = 20;
    private const int MudStripDays = 10;
    private const int Cell = 5;

    private static readonly GridShape Shape = new(4, 4, 4);
    // Days d to d + 3 without visible water, day d + 4 with it.
    private static readonly bool[] DaysOfCA20d = [false, false, false, false, true];

    private static readonly int UnitsPerMetre = (int)CpuWaterSolver.UnitsPerElevationUnit * 10_000;

    // CA-08c.
    [Theory]
    [InlineData(0.049, 0, CellWaterState.Dry)]
    [InlineData(0.049, DryMaxMoisturePct, CellWaterState.Damp)]
    [InlineData(0.05, 0, CellWaterState.Wet)]
    [InlineData(0.051, 0, CellWaterState.Wet)]
    public void DepthAtTheVisibleThreshold_GivesTheStateOfTheTable(double depthM, double moisturePct, CellWaterState expected)
    {
        var states = States();

        states.Evaluate(Photo((int)System.Math.Round(depthM * UnitsPerMetre)), new FixedMoisture(moisturePct));

        Assert.Equal(expected, states.At(new CellIndex(Cell)));
    }

    // CA-20d: it loses the water on day d and gets it back on day d + 4.
    [Fact]
    public void DaysWithoutSheet_CountEachDayClosedWithoutVisibleWater()
    {
        var states = States();
        Close(states, wet: true);

        var counted = DaysOfCA20d
            .Select(wet => Close(states, wet).DaysWithoutSheetAt(new CellIndex(Cell)))
            .ToArray();

        Assert.Equal([1, 2, 3, 4, 0], counted);
    }

    // CA-20e: one count per game day evaluated; the calendar factor is not an input of the evaluation, so the strip
    // lasts ten game days with any factor.
    [Fact]
    public void MudStrip_CoversTheTenGameDaysAfterTheWaterIsLost()
    {
        var states = States();
        Close(states, wet: true);

        var inStrip = Enumerable.Range(0, MudStripDays + 1)
            .Select(_ => Close(states, wet: false).IsInMudStrip(new CellIndex(Cell)))
            .ToArray();

        Assert.All(inStrip.Take(MudStripDays), Assert.True);
        Assert.False(inStrip[MudStripDays]);
    }

    // A cell that has not had visible water since the game began is not in the strip.
    [Fact]
    public void CellNeverWet_IsNotInTheMudStrip()
    {
        var states = States();

        Close(states, wet: false);

        Assert.False(states.IsInMudStrip(new CellIndex(Cell)));
        Assert.Equal(CellWaterStates.NeverWet, states.DaysWithoutSheetAt(new CellIndex(Cell)));
    }

    // Before the first evaluation, as after the first one on a dry valley.
    [Fact]
    public void BeforeTheFirstEvaluation_EveryCellIsDryAndNeverWet()
    {
        var states = States();

        Assert.All(
            Enumerable.Range(0, Shape.CellCount).Select(cell => new CellIndex(cell)),
            cell =>
            {
                Assert.Equal(CellWaterState.Dry, states.At(cell));
                Assert.Equal(CellWaterStates.NeverWet, states.DaysWithoutSheetAt(cell));
            });
    }

    private static CellWaterStates States() =>
        new(Shape, VisibleMinDepthM, DryMaxMoisturePct, MudStripDays);

    private static CellWaterStates Close(CellWaterStates states, bool wet)
    {
        states.Evaluate(Photo(wet ? UnitsPerMetre : 0), new FixedMoisture(0));

        return states;
    }

    private static WaterSheet Photo(int unitsOfTheCell)
    {
        var water = new int[Shape.CellCount];
        water[Cell] = unitsOfTheCell;

        return new WaterSheet(1, water);
    }

    internal sealed class FixedMoisture(double percent) : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => percent;
    }
}
