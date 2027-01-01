using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.Tests.Water;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using Meadow = TheGrass.Simulation.Tests.Vegetation.HerbaceousDayStepTests.Meadow;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The scenarios of the first playable, on small test maps (vegetacion 038).</summary>
[Trait("Category", "Slow")]
public sealed class MvpScenariosTests(ITestOutputHelper output)
{
    private const int SeasonDays = 15;

    // Thresholds of the acceptance criteria.
    private const double WateredShare = 0.8;
    private const double UnwateredShare = 0.25;
    private const double WastelandCover = 0.1;
    private const double WastelandDistanceM = 20;
    private const double GreenCover = 0.3;

    private const double CellM = 2;

    // The first map: a ditch along the west edge and nothing else.
    private static readonly GridShape DitchMap = new(16, 8, 8);
    private const int DitchColumn = 1;
    private const int Row = 4;

    // The second: a channel along the west edge of a slope, and a wall across its lower end.
    private const int DamWidth = 24;
    private const int DamLength = 64;
    private const int DamRow = DamLength - 6;
    private const int DamChannel = 1;
    private const double SlopePerCellM = 0.1;
    private const double CrestAboveBedM = 1.6;
    private const int PoolSteps = 1500;

    [Theory]
    [InlineData("silt", 1.0)]
    [InlineData("clay", 1.0)]
    [InlineData("sand", 0.375)]
    [InlineData("gravel", 0.125)]
    public void Ditch_AtTheEndOfTheFirstSummer_GreensItsSidesAndNotTheWasteland(string substrate, double most)
    {
        var plot = new GrassPlot(DitchMap, substrate);
        plot.Start();
        plot.Photo(Ditch(DitchMap));

        plot.Run(2 * SeasonDays);

        // Up to 2 m: the cell beside the ditch, on both sides.
        Assert.All(
            new[] { DitchColumn - 1, DitchColumn + 1 },
            x => Assert.InRange(plot.Cover(x, Row), WateredShare * most, 1));
        var wasteland = Enumerable.Range(0, DitchMap.WidthCells)
            .Where(x => (x - DitchColumn) * CellM >= WastelandDistanceM)
            .ToArray();
        Assert.NotEmpty(wasteland);
        Assert.All(wasteland, x => Assert.InRange(plot.Cover(x, Row), 0, WastelandCover));
    }

    // CA-38, only its grass.
    [Fact]
    public void WateredStrip_OnSiltAfterTwoSeasons_IsGreen()
    {
        var plot = new GrassPlot(DitchMap, "silt");
        plot.Start();
        plot.Photo(Ditch(DitchMap));

        plot.Run(2 * SeasonDays);

        var full = (int)(GrassPlot.Approved.ProvisionalMoisture.FullDistanceM / CellM);
        Assert.All(
            Enumerable.Range(DitchColumn + 1, full),
            x => Assert.True(plot.Cover(x, Row) > GreenCover, $"column {x}: {plot.Cover(x, Row)}"));
    }

    [Fact]
    public void Dam_AtTheEndOfSummer_GreensTheShoreOfThePoolThatWasWasteland()
    {
        var (walled, open) = (PoolPhotos(wall: true), PoolPhotos(wall: false));
        var shore = ShoreOfThePool(walled, open);
        Assert.NotEmpty(shore);

        foreach (var (substrate, most) in new[] { ("silt", 1.0), ("clay", 1.0), ("sand", 0.375), ("gravel", 0.125) })
        {
            var (with, without) = (AfterSummer(walled, substrate), AfterSummer(open, substrate));

            var lowest = shore.Min(cell => with.Cover(cell.X, cell.Z));
            var highest = shore.Max(cell => without.Cover(cell.X, cell.Z));
            output.WriteLine(Invariant(
                $"{substrate}: {shore.Length} cells, with the wall at least {lowest:0.000}, without at most {highest:0.000}"));
            Assert.True(lowest >= WateredShare * most, $"{substrate} with the wall: {lowest}");
            Assert.True(highest <= UnwateredShare * most, $"{substrate} without the wall: {highest}");
        }
    }

    [Fact]
    public void DrySummer_WithersTheGrassKeepingItsMassAndTheWaterGreensItAgain()
    {
        var plot = new GrassPlot(DitchMap, "silt");
        plot.Start();
        plot.Photo(Ditch(DitchMap));
        plot.Run(SeasonDays);
        var beside = new[] { DitchColumn - 1, DitchColumn + 1 };
        Assert.All(beside, x => Assert.True(plot.Cover(x, Row) > WateredShare));

        // Day by day: the grass still grows for a few days on the moisture it felt, and from then on whatever leaves
        // the green of a cell is in its dry grass, to the unit.
        plot.Photo(new int[DitchMap.CellCount]);
        for (var day = 0; day < SeasonDays; day++)
        {
            var before = beside.Select(x => (Green: plot.Green(x, Row), Dry: plot.Dry(x, Row))).ToArray();
            plot.Run(1);
            Assert.Equal(
                beside.Select((x, at) => before[at].Dry + Math.Max(0, before[at].Green - plot.Green(x, Row))),
                beside.Select(x => plot.Dry(x, Row)));
        }

        Assert.All(beside, x => Assert.InRange(plot.Cover(x, Row), 0, GreenCover));
        var withered = beside.Select(x => plot.Dry(x, Row)).ToArray();
        Assert.All(withered, dry => Assert.True(dry > 0));

        plot.Photo(Ditch(DitchMap));
        plot.Run(SeasonDays);

        Assert.All(beside, x => Assert.True(plot.Cover(x, Row) > WateredShare));
        Assert.Equal(withered, beside.Select(x => plot.Dry(x, Row)));
    }

    // Data for the user, with no threshold: how much of the green strip of a bank the summer takes.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Summer_OnTheRiverLeftAlone_MeasuresWhatTheGreenStripLoses(int channelCells)
    {
        var river = TestRiver.Of(channelCells);
        var plot = new GrassPlot(TestRiver.Shape, "silt");
        plot.Photo(river.Spring);
        plot.Start();
        plot.Run(SeasonDays);
        var spring = StripM(plot, channelCells);

        plot.Photo(river.Summer);
        plot.Run(SeasonDays);
        var summer = StripM(plot, channelCells);

        output.WriteLine(Invariant(
            $"channel of {channelCells} cells: depth {TestRiver.DepthM(river.Spring):0.000} m in spring and {TestRiver.DepthM(river.Summer):0.000} m in summer"));
        output.WriteLine(Invariant(
            $"overflow of one bank: {OverflowM(river.Spring, channelCells)} m in spring and {OverflowM(river.Summer, channelCells)} m in summer"));
        output.WriteLine(Invariant(
            $"green strip of one bank: {spring} m at the end of spring, {summer} m at the end of summer"));
        output.WriteLine(Invariant(
            $"greenest cell of that bank at the end of summer: {GreenestOfTheBank(plot, channelCells):0.000}"));
        Assert.True(spring > 0);
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static double StripM(GrassPlot plot, int channelCells) =>
        CellM * BankColumns(channelCells).Count(x => plot.Cover(x, TestRiver.MeasuredRow) > GreenCover);

    private static double GreenestOfTheBank(GrassPlot plot, int channelCells) =>
        BankColumns(channelCells).Max(x => plot.Cover(x, TestRiver.MeasuredRow));

    // Water that can be seen on the measured bank, out of the channel.
    private static double OverflowM(int[] water, int channelCells)
    {
        var visible = CellWaterStates.VisibleUnits(GrassPlot.Hydrology.Surface.VisibleMinDepthM);
        var row = TestRiver.MeasuredRow * TestRiver.Shape.WidthCells;

        return CellM * BankColumns(channelCells).Count(x => water[row + x] >= visible);
    }

    private static IEnumerable<int> BankColumns(int channelCells)
    {
        var first = TestRiver.FirstChannelColumn + channelCells;

        return Enumerable.Range(first, TestRiver.Shape.WidthCells - first);
    }

    private static int[] Ditch(GridShape shape)
    {
        var water = new int[shape.CellCount];
        for (var z = 0; z < shape.HeightCells; z++)
        {
            water[(z * shape.WidthCells) + DitchColumn] = CellWaterStates.VisibleUnits(0.3);
        }

        return water;
    }

    // Spring and then summer on the slope, with the water of the CPU solver.
    private static (int[] Spring, int[] Summer) PoolPhotos(bool wall)
    {
        var inflow = GrassPlot.Hydrology.Inflow;
        using var valley = new WaterTestValley(
            DamWidth, DamLength, (x, z) => DamBed(x, z, wall), (_, _) => 0);
        var inlets = new[] { new CellIndex(DamChannel) };
        var outlets = Enumerable.Range(0, DamWidth)
            .Select(x => new CellIndex(((DamLength - 1) * DamWidth) + x))
            .ToArray();
        TestRiver.Flow(valley, inflow.SpringM3PerS, inlets, outlets, PoolSteps);
        var spring = valley.Water();
        TestRiver.Flow(valley, inflow.SummerM3PerS, inlets, outlets, PoolSteps);

        return (spring, valley.Water());
    }

    private static double DamBed(int x, int z, bool wall)
    {
        var channelBed = (DamLength - 1 - z) * CellM * TestRiver.Gradient;
        var bank = x == DamChannel ? 0 : TestRiver.ChannelDepthM + (Math.Max(x - DamChannel - 1, 0) * SlopePerCellM);
        var bed = channelBed + bank;

        return wall && z == DamRow
            ? Math.Max(bed, ((DamLength - 1 - DamRow) * CellM * TestRiver.Gradient) + CrestAboveBedM)
            : bed;
    }

    // Dry cells up to the full distance from the pool, and beyond reach of any water on the map without the wall.
    private static GridCell[] ShoreOfThePool((int[] Spring, int[] Summer) walled, (int[] Spring, int[] Summer) open)
    {
        var moisture = GrassPlot.Approved.ProvisionalMoisture;
        var pool = Wet(walled.Summer);
        var river = Wet(open.Spring).Concat(Wet(open.Summer)).Distinct().ToArray();

        return
        [
            .. from z in Enumerable.Range(2, DamRow - 4)
               from x in Enumerable.Range(0, DamWidth)
               let cell = new GridCell(x, z)
               where !pool.Contains(cell)
                   && pool.Min(water => DistanceM(cell, water)) <= moisture.FullDistanceM
                   && river.Min(water => DistanceM(cell, water)) >= moisture.ReachM
               select cell,
        ];
    }

    private static HashSet<GridCell> Wet(int[] water)
    {
        var visible = CellWaterStates.VisibleUnits(GrassPlot.Hydrology.Surface.VisibleMinDepthM);

        return
        [
            .. Enumerable.Range(0, water.Length)
                .Where(cell => water[cell] >= visible)
                .Select(cell => new GridCell(cell % DamWidth, cell / DamWidth)),
        ];
    }

    private static double DistanceM(GridCell one, GridCell other) =>
        CellM * DetMath.Sqrt(((one.X - other.X) * (one.X - other.X)) + ((one.Z - other.Z) * (one.Z - other.Z)));

    private static GrassPlot AfterSummer((int[] Spring, int[] Summer) photos, string substrate)
    {
        var plot = new GrassPlot(new GridShape(DamWidth, DamLength, 8), substrate);
        plot.Start();
        plot.Photo(photos.Spring);
        plot.Run(SeasonDays);
        plot.Photo(photos.Summer);
        plot.Run(SeasonDays);

        return plot;
    }
}

/// <summary>The grass of a flat map with the parameters of data/, on the water of the photos it is shown.</summary>
internal sealed class GrassPlot
{
    public static readonly VegetationParameters Approved =
        SessionBase.TableOf<VegetationParameters>(SessionFixture.Content).Get(0);

    public static readonly HydrologyParameters Hydrology =
        SessionBase.TableOf<HydrologyParameters>(SessionFixture.Content).Get(0);

    private readonly Meadow _meadow;
    private readonly CellWaterStates _water;
    private readonly WaterProximityMoisture _moisture;
    private readonly HerbaceousDayStep _step;
    private long _photos;

    public GrassPlot(GridShape shape, string substrate)
    {
        _meadow = new Meadow(shape);
        _water = new CellWaterStates(
            shape,
            Hydrology.Surface.VisibleMinDepthM,
            Hydrology.Surface.DryMaxMoisturePct,
            Hydrology.Flood.MudStripDays);
        _moisture = new WaterProximityMoisture(shape, Approved.ProvisionalMoisture);

        // The whole map is of the first substrate of the meadow, which takes the fertility of the one asked for.
        var fertility = new double[_meadow.Sources.Substrates.Count];
        fertility[HerbaceousDayStepTests.Loam] =
            Approved.Fertility.Single(entry => entry.SubstrateId == substrate).Fertility;
        _step = new HerbaceousDayStep(
            _meadow.Layer,
            new HerbaceousConditions(
                new FreeCells(_meadow.Sources with { Water = _water }), fertility, Approved.Herb),
            new OrganicMatterTally());
    }

    public HerbaceousLayer Grass => _meadow.Layer;

    public void Photo(int[] water)
    {
        _water.Evaluate(new WaterSheet(++_photos, water), AbsentCellMoisture.Instance);
        _moisture.Evaluate(_water, new PartitionRunner(1));
    }

    public void Start() => _step.Start(_moisture, new PartitionRunner(1));

    public void Run(int days)
    {
        for (var day = 0; day < days; day++)
        {
            _step.Run(HerbaceousGrowthTests.DailyStep, _moisture, new PartitionRunner(1));
        }
    }

    public double Cover(int x, int z) => _meadow.Cover(At(x, z));

    public int Dry(int x, int z) => Grass.DryAt(At(x, z));

    /// <returns>The green cover in the units of the layer.</returns>
    public int Green(int x, int z) => Grass.CoverAt(At(x, z));

    private CellIndex At(int x, int z) => new((z * Grass.Shape.WidthCells) + x);
}

/// <summary>A straight channel of 0.5 m deep on flat banks, with the water of each season as the CPU solver leaves it.
/// The channel of 3 m of data/ takes one or two cells of 2 m, so both are built.</summary>
internal sealed class TestRiver
{
    public const double ChannelDepthM = 0.5;
    public const double Gradient = 0.0006;
    public const int FirstChannelColumn = 11;

    // Far from the outfall, which draws the water down.
    public const int MeasuredRow = 60;

    private const int Length = 240;
    private const int Steps = 2000;
    private const double CellM = 2;

    public static readonly GridShape Shape = new(24, Length, 8);

    private static readonly Lazy<TestRiver> OneCell = new(() => new TestRiver(1));
    private static readonly Lazy<TestRiver> TwoCells = new(() => new TestRiver(2));

    private TestRiver(int channelCells)
    {
        var inflow = GrassPlot.Hydrology.Inflow;
        var columns = Enumerable.Range(FirstChannelColumn, channelCells).ToArray();
        using var valley = new WaterTestValley(
            Shape.WidthCells,
            Length,
            (x, z) => ((Length - 1 - z) * CellM * Gradient) + (columns.Contains(x) ? 0 : ChannelDepthM),
            (_, _) => 0);
        CellIndex[] RowOfTheChannel(int z) => [.. columns.Select(x => new CellIndex((z * Shape.WidthCells) + x))];
        int[] Season(Ratio discharge)
        {
            Flow(valley, discharge, RowOfTheChannel(0), RowOfTheChannel(Length - 1), Steps);

            return valley.Water();
        }

        Spring = Season(inflow.SpringM3PerS);
        Summer = Season(inflow.SummerM3PerS);
        Autumn = Season(inflow.AutumnM3PerS);
        Winter = Season(inflow.WinterM3PerS);
    }

    public int[] Spring { get; }

    public int[] Summer { get; }

    public int[] Autumn { get; }

    public int[] Winter { get; }

    public static TestRiver Of(int channelCells) => channelCells == 1 ? OneCell.Value : TwoCells.Value;

    /// <param name="baseM3PerS">A flow of data/: the game brings it in times the calendar factor.</param>
    public static void Flow(
        WaterTestValley valley, Ratio baseM3PerS, CellIndex[] inlets, CellIndex[] outlets, int steps)
    {
        var time = SessionBase.TableOf<WorldTimeParameters>(SessionFixture.Content).Get(0);
        var factor = new TheGrass.Simulation.Time.Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay).Factor;

        // A cubic metre is 10,000 units of water.
        var units = (int)(baseM3PerS.Numerator * factor.Numerator * WaterTestValley.Parameters.StepSeconds * 10_000
            / (baseM3PerS.Denominator * factor.Denominator) / inlets.Length);
        var input = new WaterStepInput
        {
            RiverInflows = [.. inlets.Select(cell => new WaterDeposit(cell, units))],
            Outlets = outlets,
        };

        valley.Run(steps, _ => input);
    }

    public static double DepthM(int[] water) =>
        (double)water[(MeasuredRow * Shape.WidthCells) + FirstChannelColumn] / WaterTestValley.UnitsPerMetre;
}
