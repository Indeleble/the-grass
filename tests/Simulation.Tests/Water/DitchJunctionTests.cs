using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Junctions of three and four ditches built by the game, with water (obras hidráulicas 032; CA-45). Ditches of
/// 0.5 × 0.5 m unless a case says otherwise.
/// </summary>
[Trait("Category", "Slow")]
public sealed class DitchJunctionTests(ITestOutputHelper output)
{
    private const double Land = 10;
    private const double Slope = 0.003;
    private const double Fall = 2 * Slope;

    // The junction of the splits and the confluences, and the length of each arm in cells (100 m).
    private const int Arm = 50;
    private const int Row = 56;
    private const int Junction = 55;
    private const int Head = Junction - Arm;

    // ----- A junction is no hindrance (CA-45) -----

    [Fact]
    public void ABlindBranch_DoesNotHinderTheDitch()
    {
        const int head = 5;
        const int row = 16;
        const int end = head + 150;
        const int branch = head + 75;
        BuiltDitchRig Ditch(bool withBranch)
        {
            var main = new Trace([new(head, row), new(end, row)]) { Slope = 0.001 };
            var rig = new BuiltDitchRig(new BuiltMap
            {
                Width = 176,
                Height = 32,
                Ground = (x, z) => Land - (0.002 * x) + (0.02 * (row - z)),
                Traces = withBranch
                    ? [main, new Trace([new(branch, row), new(branch, row - 2)]) { Slope = 0.001 }]
                    : [main],
            });
            rig.Inflows[new GridCell(head, row)] = 0.03;
            rig.Outlets.Add(new(end, row));

            return rig;
        }

        using var with = Ditch(true);
        using var without = Ditch(false);
        int[] places = [head + 37, branch, head + 112];

        var (arrival, discharges, stored) = TwoHours(with, row, places, head, end);
        var (arrivalAlone, alone, storedAlone) = TwoHours(without, row, places, head, end);

        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"L/s {Litres(discharges)} (alone {Litres(alone)}), at 225 m after {arrival} s ({arrivalAlone}), "
            + $"stored {stored / 1e4:0.##} m3 ({storedAlone / 1e4:0.##})"));
        Assert.All(discharges.Zip(alone), pair => Assert.InRange(pair.First, 0.95 * pair.Second, 1.05 * pair.Second));
        Assert.InRange(arrival, 0.9 * arrivalAlone, 1.1 * arrivalAlone);
        Assert.InRange(stored, 0.9 * storedAlone, 1.1 * storedAlone);
        Assert.Equal(0, with.WaterOutside(
            [.. Enumerable.Range(head, 151).Select(x => new GridCell(x, row)), .. Southwards(branch, row - 2, row - 1)]));
        with.AssertBalance();
        without.AssertBalance();
    }

    // ----- One into two -----

    [Theory]
    [InlineData(50, 0.5, 0.03, true)]
    [InlineData(50, 0.5, 0.015, false)]
    [InlineData(100, 0.5, 0.06, true)]
    [InlineData(20, 0.3, 0.005, true)]
    public void ADitchThatSplitsInTwoAlike_GivesHalfToEach(int widthCm, double depth, double inflow, bool sloping)
    {
        using var rig = Split(widthCm, depth, inflow, sloping, outlets: true);

        var measured = rig.RunToRegime(
            () => -rig.Discharge(rig.South(Junction, Row - 26)), () => rig.Discharge(rig.South(Junction, Row + 25)));

        var (north, south) = (measured[0], measured[1]);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"north {north * 1000:0.###} L/s, south {south * 1000:0.###} L/s, at the junction "
            + $"{rig.Depth(new(Junction, Row)):0.###} m, {rig.Seconds:0} s"));
        Assert.InRange(north, 0.475 * inflow, 0.525 * inflow);
        Assert.InRange(south, 0.475 * inflow, 0.525 * inflow);
        Assert.InRange(Math.Abs(north - south), 0, 0.02 * Math.Max(north, south));
        Assert.InRange(north + south, 0.95 * inflow, 1.05 * inflow);
        Assert.Equal(0, rig.WaterOutside(SplitCells()));

        // Half of what its three faces of 2 m cover.
        Assert.Equal(300 * widthCm, rig.AreaOf(new(Junction, Row)));
        rig.AssertBalance();
    }

    // ----- Different sizes -----

    [Fact]
    public void AWiderBranch_TakesItsShareByManning()
    {
        using var rig = Branch(100, 0.5, blind: false);
        var arrivals = Arrivals(rig, 3_600);

        var measured = rig.RunToRegime(
            () => rig.Discharge(rig.East(80, BranchRow)), () => rig.Discharge(rig.South(Junction, 40)));

        var (main, branch) = (measured[0], measured[1]);
        var (expectedMain, expectedBranch) = ByManning(0.5, 1, 0.03);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"main {main * 1000:0.##} L/s (Manning {expectedMain * 1000:0.##}), branch {branch * 1000:0.##} L/s "
            + $"({expectedBranch * 1000:0.##}); {arrivals}; junction cell {rig.WaterOf([new(Junction, BranchRow)])} units"));
        Assert.InRange(main, expectedMain - 0.003, expectedMain + 0.003);
        Assert.InRange(branch, expectedBranch - 0.003, expectedBranch + 0.003);
        Assert.InRange(main + branch, 0.95 * 0.03, 1.05 * 0.03);
        Assert.Equal(0, rig.WaterOutside(BranchCells()));
        rig.AssertBalance();
    }

    [Fact]
    public void ADeeperNarrowBranch_TakesTheWater()
    {
        using var rig = Branch(20, 1, blind: false);
        var arrivals = Arrivals(rig, 3_600);

        var measured = rig.RunToRegime(
            () => rig.Discharge(rig.East(80, BranchRow)), () => rig.Discharge(rig.South(Junction, 40)));

        var (main, branch) = (measured[0], measured[1]);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"main {main * 1000:0.##} L/s, branch {branch * 1000:0.##} L/s; {arrivals}; "
            + $"junction cell {rig.WaterOf([new(Junction, BranchRow)])} units"));
        Assert.True(branch >= 0.9 * 0.03, $"The branch takes {branch * 1000} L/s.");
        Assert.InRange(main + branch, 0.95 * 0.03, 1.05 * 0.03);
        Assert.Equal(0, rig.WaterOutside(BranchCells()));
        rig.AssertBalance();
    }

    [Fact]
    public void ADeeperBlindBranch_FillsFirst_AndThenTheDitchCarriesItAll()
    {
        using var rig = Branch(20, 1, blind: true);

        var measured = rig.RunToRegime(() => rig.Discharge(rig.East(80, BranchRow)))[0];

        var stored = rig.WaterOf(Southwards(Junction, BranchRow + 1, BranchRow + Arm));
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"main {measured * 1000:0.##} L/s, {stored / 1e4:0.##} m3 in the branch"));
        Assert.InRange(measured, 0.95 * 0.03, 1.05 * 0.03);
        Assert.True(stored > 100_000, $"Only {stored} units in the branch.");
        Assert.Equal(0, rig.WaterOutside(BranchCells()));
        rig.AssertBalance();
    }

    // ----- Two into one -----

    [Theory]
    [InlineData(50, 0.5, 0.03)]
    [InlineData(100, 0.5, 0.06)]
    public void TwoDitchesThatMeet_CarryBothAsOneDitch(int widthCm, double depth, double inflow)
    {
        static double Ground(int x, int z) => Land - (Fall * Math.Max(0, x - Junction)) + (Fall * Math.Abs(z - Row));
        Trace Ditch(GridCell from, GridCell to) =>
            new([from, to]) { WidthCm = widthCm, Depth = depth, Slope = Slope };
        GridCell junction = new(Junction, Row);
        using var rig = new BuiltDitchRig(new BuiltMap
        {
            Width = 112,
            Height = 112,
            Ground = Ground,
            Traces =
            [
                Ditch(new(Junction, Row - Arm), junction),
                Ditch(new(Junction, Row + Arm), junction),
                Ditch(junction, new(Junction + Arm, Row)),
            ],
        });
        rig.Inflows[new GridCell(Junction, Row - Arm)] = inflow / 2;
        rig.Inflows[new GridCell(Junction, Row + Arm)] = inflow / 2;
        rig.Outlets.Add(new(Junction + Arm, Row));
        using var alone = new BuiltDitchRig(new BuiltMap
        {
            Width = 112,
            Height = 112,
            Ground = Ground,
            Traces = [Ditch(junction, new(Junction + Arm, Row))],
        });
        alone.Inflows[junction] = inflow;
        alone.Outlets.Add(new(Junction + Arm, Row));
        var at50 = new GridCell(Junction + 25, Row);
        alone.RunToRegime(() => alone.Discharge(alone.East(at50.X, Row)));

        var measured = rig.RunToRegime(() => rig.Discharge(rig.East(at50.X, Row)))[0];

        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{measured * 1000:0.##} L/s, {rig.Depth(at50):0.###} m at 50 m (alone {alone.Depth(at50):0.###})"));
        Assert.InRange(measured, 0.95 * inflow, 1.05 * inflow);
        Assert.InRange(rig.Depth(at50), 0.9 * alone.Depth(at50), 1.1 * alone.Depth(at50));
        Assert.Equal(0, rig.WaterOutside(
        [
            .. Southwards(Junction, Row - Arm, Row + Arm),
            .. Enumerable.Range(Junction + 1, Arm).Select(x => new GridCell(x, Row)),
        ]));
        rig.AssertBalance();
        alone.AssertBalance();
    }

    // ----- Four faces -----

    [Fact]
    public void ADitchThatCrossesADryLevelOne_SharesItsWaterWithBothItsArms()
    {
        using var rig = Cross();

        var measured = rig.RunToRegime(
            () => rig.Discharge(rig.East(44, Row)),
            () => -rig.Discharge(rig.South(CrossAt, Row - 13)),
            () => rig.Discharge(rig.South(CrossAt, Row + 12)));

        var (east, north, south) = (measured[0], measured[1], measured[2]);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"ahead {east * 1000:0.##} L/s, north {north * 1000:0.###}, south {south * 1000:0.###}"));
        Assert.Equal(20_000, rig.AreaOf(new(CrossAt, Row)));
        Assert.All(measured, discharge => Assert.True(discharge > 0, $"{discharge} m3/s by an arm."));
        Assert.InRange(Math.Abs(north - south), 0, 0.02 * Math.Max(north, south));
        Assert.InRange(east + north + south, 0.95 * 0.03, 1.05 * 0.03);
        Assert.Equal(0, rig.WaterOutside(
        [
            .. Enumerable.Range(Head, Arm + 1).Where(x => x != CrossAt).Select(x => new GridCell(x, Row)),
            .. Southwards(CrossAt, Row - 25, Row + 25),
        ]));
        rig.AssertBalance();
    }

    // ----- Different beds -----

    [Fact]
    public void AShallowBranch_GetsWaterOnlyWhenTheDitchBacksUp()
    {
        const int head = 5;
        const int end = head + Arm;
        const int at = head + 33;
        const int row = 8;
        using var rig = new BuiltDitchRig(new BuiltMap
        {
            Width = 64,
            Height = 48,
            Traces =
            [
                new Trace([new(head, row), new(end, row)]) { Depth = 0.5, Slope = Slope },
                new Trace([new(at, row), new(at, row + 25)]) { Depth = 0.3 },
            ],
        });
        rig.Inflows[new GridCell(head, row)] = 0.03;
        rig.Outlets.Add(new(end, row));
        var branch = Southwards(at, row + 1, row + 25);
        var most = 0L;

        rig.RunSeconds(3_600, () => most = Math.Max(most, rig.WaterOf(branch)));
        var depth = rig.Depth(new(at, row));

        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{depth:0.###} m at the junction, {most} units in the branch"));
        Assert.Equal(0, most);
        rig.Outlets.Clear();
        rig.RunSeconds(1_200);
        Assert.True(rig.WaterOf(branch) > 0, "The branch gets nothing with the ditch shut.");
        rig.AssertBalance();
    }

    // ----- Overflow -----

    [Fact]
    public void WithBlindBranches_NothingLeavesUntilTheDitchesAreFull()
    {
        using var rig = Split(50, 0.5, 0.015, sloping: false, outlets: false);
        var cells = SplitCells();
        var highestWhenOut = 0.0;

        rig.RunSeconds(7_200, () =>
        {
            if (highestWhenOut == 0 && rig.WaterOutside(cells) > 0)
            {
                highestWhenOut = cells.Max(rig.Surface);
            }
        });

        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"first out with a cell at {highestWhenOut:0.####} m"));
        Assert.True(highestWhenOut > Land - 0.03, $"Water out with no cell over {highestWhenOut} m.");
        rig.AssertBalance();
    }

    // ----- A junction as large as its cell -----

    // The strokes weave from side to side of their cells, so that each face takes a long share of their length: half
    // of what they cover is 52,200 to 98,800 cm², more than the cell has (obras hidráulicas 055).
    [Theory]
    [InlineData(900, 1_000)]
    [InlineData(1_800, 1_000)]
    [InlineData(1_800, 750)]
    public void AWeavingCross_IsBuiltWithAJunctionNoLargerThanItsCell(int swingMm, int stepMm)
    {
        const int centre = 8;
        using var rig = new BuiltDitchRig(new BuiltMap
        {
            Width = 16,
            Height = 16,
            Traces =
            [
                new Trace([]) { WidthCm = 100, Points = Weave(centre, swingMm, stepMm, eastwards: true) },
                new Trace([]) { WidthCm = 100, Points = Weave(centre, swingMm, stepMm, eastwards: false) },
            ],
        });

        var area = rig.AreaOf(new(centre, centre));

        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"swing {swingMm} mm every {stepMm} mm: {area} cm2"));
        Assert.Equal(40_000, area);
    }

    // ----- Determinism -----

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AJunction_IsTheSameWithOneAndSixteenThreads(bool cross)
    {
        BuiltDitchRig Rig(int threads) =>
            cross ? Cross(threads) : Split(50, 0.5, 0.03, sloping: true, outlets: true, threads);
        using var one = Rig(1);
        using var sixteen = Rig(16);

        one.Run(600);
        sixteen.Run(600);

        Assert.Equal(one.Outflow, sixteen.Outflow);
        ChannelTestSolver.AssertSameState(one.Solver.State, sixteen.Solver.State);
        one.AssertBalance();
    }

    // ----- Rigs -----

    private const int BranchRow = 16;
    private const int CrossAt = 30;

    private static GridCell[] Southwards(int x, int from, int to) =>
        [.. Enumerable.Range(from, to - from + 1).Select(z => new GridCell(x, z))];

    private static GridCell[] BranchCells() =>
    [
        .. Enumerable.Range(Head, (2 * Arm) + 1).Select(x => new GridCell(x, BranchRow)),
        .. Southwards(Junction, BranchRow + 1, BranchRow + Arm),
    ];

    private static GridCell[] SplitCells() =>
    [
        .. Enumerable.Range(Head, Arm).Select(x => new GridCell(x, Row)),
        .. Southwards(Junction, Row - Arm, Row + Arm),
    ];

    // A ditch fed at its head that ends in a cell two others leave from, one to each side; the ground in mirror.
    private static BuiltDitchRig Split(
        int widthCm, double depth, double inflow, bool sloping, bool outlets, int threads = 1)
    {
        var fall = sloping ? Fall : 0;
        Trace Ditch(GridCell from, GridCell to) =>
            new([from, to]) { WidthCm = widthCm, Depth = depth, Slope = sloping ? Slope : 0 };
        GridCell junction = new(Junction, Row);
        var rig = new BuiltDitchRig(
            new BuiltMap
            {
                Width = 64,
                Height = 112,
                Ground = (x, z) => Land + (fall * (Junction - x)) - (fall * Math.Abs(z - Row)),
                Traces =
                [
                    Ditch(new(Head, Row), junction),
                    Ditch(junction, new(Junction, Row - Arm)),
                    Ditch(junction, new(Junction, Row + Arm)),
                ],
            },
            threads);
        rig.Inflows[new GridCell(Head, Row)] = inflow;
        if (outlets)
        {
            rig.Outlets.Add(new(Junction, Row - Arm));
            rig.Outlets.Add(new(Junction, Row + Arm));
        }

        return rig;
    }

    // A ditch of 0.5 × 0.5 m that goes on for 100 m beyond the 100 m where a branch leaves it to the south.
    private static BuiltDitchRig Branch(int widthCm, double depth, bool blind)
    {
        var rig = new BuiltDitchRig(new BuiltMap
        {
            Width = 112,
            Height = 80,
            Ground = (x, z) => Land - (Fall * (x - Head)) - (Fall * Math.Abs(z - BranchRow)),
            Traces =
            [
                new Trace([new(Head, BranchRow), new(Junction + Arm, BranchRow)]) { Depth = 0.5, Slope = Slope },
                new Trace([new(Junction, BranchRow), new(Junction, BranchRow + Arm)])
                {
                    WidthCm = widthCm, Depth = depth, Slope = Slope,
                },
            ],
        });
        rig.Inflows[new GridCell(Head, BranchRow)] = 0.03;
        rig.Outlets.Add(new(Junction + Arm, BranchRow));
        if (!blind)
        {
            rig.Outlets.Add(new(Junction, BranchRow + Arm));
        }

        return rig;
    }

    // A ditch of 100 m fed with 30 L/s that crosses a level dry one, free at both ends, in the middle of both.
    private static BuiltDitchRig Cross(int threads = 1)
    {
        var rig = new BuiltDitchRig(
            new BuiltMap
            {
                Width = 64,
                Height = 96,
                Ground = (x, _) => Land - (Fall * (x - Head)),
                Traces =
                [
                    new Trace([new(Head, Row), new(Head + Arm, Row)]) { Depth = 0.5, Slope = Slope },
                    new Trace([new(CrossAt, Row - 25), new(CrossAt, Row + 25)]) { Depth = 0.5 },
                ],
            },
            threads);
        rig.Inflows[new GridCell(Head, Row)] = 0.03;
        rig.Outlets.Add(new(Head + Arm, Row));
        rig.Outlets.Add(new(CrossAt, Row - 25));
        rig.Outlets.Add(new(CrossAt, Row + 25));

        return rig;
    }

    // From three cells before the centre to three after it, swinging across the row or column.
    private static Mm2[] Weave(int centre, int swingMm, int stepMm, bool eastwards)
    {
        const int cellMm = 2_000;
        var middle = (centre * cellMm) + (cellMm / 2);
        var first = middle - (3 * cellMm);
        var steps = 6 * cellMm / stepMm;

        return [.. Enumerable.Range(0, steps + 1).Select(i =>
        {
            var along = first + (i * stepMm);
            var across = middle + (i == 0 || i == steps ? 0 : (i % 2 == 0 ? -1 : 1) * swingMm / 2);

            return eastwards ? new Mm2(along, across) : new Mm2(across, along);
        })];
    }

    // Two hours: when the water gets to the last place, the mean discharges of the last ten minutes and the water.
    private static (double Arrival, double[] Discharges, double Stored) TwoHours(
        BuiltDitchRig rig, int row, int[] places, int head, int end)
    {
        var arrival = 0.0;
        var last = new GridCell(places[^1], row);
        var sums = new double[places.Length];
        var samples = 0;

        rig.RunSeconds(7_200, () =>
        {
            if (arrival == 0 && rig.WaterOf([last]) > 0)
            {
                arrival = rig.Seconds;
            }

            if (rig.Seconds <= 6_600)
            {
                return;
            }

            samples++;
            for (var i = 0; i < places.Length; i++)
            {
                sums[i] += rig.Discharge(rig.East(places[i], row));
            }
        });
        var stored = rig.WaterOf(Enumerable.Range(head, end - head + 1).Select(x => new GridCell(x, row)));

        return (arrival, [.. sums.Select(sum => sum / samples)], stored);
    }

    // When the water gets to the end of the ditch and to that of the branch.
    private static string Arrivals(BuiltDitchRig rig, double seconds)
    {
        var (main, branch) = (0.0, 0.0);
        rig.RunSeconds(seconds, () =>
        {
            main = main == 0 && rig.WaterOf([new(Junction + Arm - 1, BranchRow)]) > 0 ? rig.Seconds : main;
            branch = branch == 0 && rig.WaterOf([new(Junction, BranchRow + Arm - 1)]) > 0 ? rig.Seconds : branch;
        });

        return string.Create(CultureInfo.InvariantCulture, $"ends reached after {main} s (main) and {branch} s (branch)");
    }

    // The discharges of two widths with the same depth that add up to the total, by Manning with their walls.
    private static (double First, double Second) ByManning(double first, double second, double total)
    {
        var (low, high) = (0.0, 1.0);
        for (var i = 0; i < 50; i++)
        {
            var middle = 0.5 * (low + high);
            var sum = ChannelNarrowBackwater.Discharge(first, middle, Slope)
                + ChannelNarrowBackwater.Discharge(second, middle, Slope);
            (low, high) = sum < total ? (middle, high) : (low, middle);
        }

        return (ChannelNarrowBackwater.Discharge(first, low, Slope),
            ChannelNarrowBackwater.Discharge(second, low, Slope));
    }

    private static string Litres(IEnumerable<double> discharges) =>
        string.Join(" / ", discharges.Select(discharge => string.Create(CultureInfo.InvariantCulture, $"{discharge * 1000:0.##}")));
}
