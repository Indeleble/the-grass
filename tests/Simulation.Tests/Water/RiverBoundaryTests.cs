using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Story 013: the river enters through its inlet cells and leaves through its outlet cells (hydrology rules 2 and
/// 13). One unit is 0.1 L; a step of the test parameters is 60 s, so a day of the game is 1440 steps.
/// </summary>
public class RiverBoundaryTests
{
    private const int StepsOfADay = 1440;
    private const int InflowPerStep = 2_000;

    [Fact]
    public void Split_GivesEveryInletTheSameAndKeepsTheRest()
    {
        var boundary = new RiverBoundary(Cells(0, 1, 2), Cells(3));

        var steps = Enumerable.Range(0, 3).Select(_ =>
        {
            var parts = boundary.Split(new WaterVolume(10));
            return (Parts: parts, boundary.Remainder);
        }).ToArray();

        AssertEveryInletGets(3, steps[0].Parts);
        Assert.Equal(1, steps[0].Remainder);
        AssertEveryInletGets(3, steps[1].Parts);
        Assert.Equal(2, steps[1].Remainder);
        AssertEveryInletGets(4, steps[2].Parts);
        Assert.Equal(0, steps[2].Remainder);
        Assert.Equal(Cells(0, 1, 2), steps[2].Parts.Select(part => part.Cell));
    }

    [Fact]
    public void Restore_ContinuesFromTheRemainder()
    {
        var boundary = new RiverBoundary(Cells(0, 1, 2), Cells(3));

        boundary.Restore(2);
        var parts = boundary.Split(new WaterVolume(1));

        AssertEveryInletGets(1, parts);
        Assert.Equal(0, boundary.Remainder);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Restore_RejectsARemainderNoSplitCouldLeave(long remainder)
    {
        var boundary = new RiverBoundary(Cells(0, 1, 2), Cells(3));

        Assert.Throws<ArgumentOutOfRangeException>(() => boundary.Restore(remainder));
    }

    [Fact]
    public void Boundary_RejectsNoInletAndCellsOutOfOrder()
    {
        Assert.Throws<ArgumentException>(() => new RiverBoundary(Cells(), Cells(3)));
        Assert.Throws<ArgumentException>(() => new RiverBoundary(Cells(1, 0), Cells(3)));
        Assert.Throws<ArgumentException>(() => new RiverBoundary(Cells(0), Cells(3, 3)));
    }

    [Fact]
    public void StepInput_RejectsBadBorderLists()
    {
        Assert.Throws<ArgumentException>(() => new WaterStepInput { Outlets = Cells(1, 0) });
        Assert.Throws<ArgumentException>(
            () => new WaterStepInput { RiverInflows = [new WaterDeposit(new CellIndex(0), -1)] });
    }

    [Fact]
    public void Solver_RejectsAnOutletBeyondTheMap()
    {
        using var channel = new Channel(Slope);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => channel.Solver.BeginStep(1, new WaterStepInput { Outlets = Cells(Channel.Length) }, 2));
    }

    // CA-02b, surface: every step the water changes by what entered less what left.
    [Fact]
    public void EveryStep_BalancesExactlyWhatEnteredAndLeft()
    {
        using var channel = new Channel(Slope);
        var boundary = new RiverBoundary(Cells(0), Cells(Channel.Length - 1));
        var out_ = 0L;

        for (var i = 0; i < StepsOfADay; i++)
        {
            var before = channel.Total;
            var summary = channel.Step(boundary, InflowPerStep);

            Assert.Equal(InflowPerStep, summary.RiverInflowUnits);
            Assert.Equal(before + summary.RiverInflowUnits - summary.OutflowUnits, channel.Total);
            out_ += summary.OutflowUnits;
        }

        Assert.True(out_ > 0, "The water never left through the outlet.");
    }

    // CA-16b: in the steady state the outlet lets out what enters and nothing piles up behind it.
    [Fact]
    public void Outlet_LetsTheWaterOutWithoutBackingUp()
    {
        using var channel = new Channel(Slope);
        var boundary = new RiverBoundary(Cells(0), Cells(Channel.Length - 1));
        channel.Run(boundary, InflowPerStep, StepsOfADay);
        var settled = channel.Water();

        var left = channel.Run(boundary, InflowPerStep, 100);
        var later = channel.Water();

        Assert.Equal(0, later[Channel.Length - 1]);
        Assert.InRange(left, 100L * InflowPerStep * 99 / 100, 100L * InflowPerStep * 101 / 100);
        for (var x = 0; x < Channel.Length - 1; x++)
        {
            Assert.InRange(later[x], 0, settled[x] + (settled[x] / 100) + 4);
        }
    }

    // CA-16b: a hillside cell on the downstream edge lets nothing out.
    [Fact]
    public void BorderCellThatIsNoOutlet_LetsNothingOut()
    {
        // Falls to the east, where the last cell is on the edge and is not an outlet.
        using var channel = new Channel(Slope);
        var boundary = new RiverBoundary(Cells(0), Cells());

        var left = channel.Run(boundary, InflowPerStep, 300);

        Assert.Equal(0, left);
        Assert.Equal(300L * InflowPerStep, channel.Total);
        Assert.True(channel.Water()[Channel.Length - 1] > 0, "The water never reached the edge.");
    }

    // CA-16c: a wall or a fill on the inlet gets the same volume, on top of it.
    [Theory]
    [InlineData(2.0)]
    [InlineData(1.0)]
    public void CoveredInlet_TakesTheSameVolumeOnItsSurface(double raiseMetres)
    {
        // Cell 0 is a high side the water never climbs; the inlet is cell 1.
        static double Valley(int x) => x == 0 ? 6 : Slope(x);
        using var open = new Channel(Valley);
        using var covered = new Channel(Valley);
        var openBoundary = new RiverBoundary(Cells(1), Cells(Channel.Length - 1));
        var coveredBoundary = new RiverBoundary(Cells(1), Cells(Channel.Length - 1));
        var raised = new BedElevationEdit(new CellIndex(1), Channel.ElevationOf(Valley(1) + raiseMetres));

        var first = covered.Step(coveredBoundary, InflowPerStep, raised);
        var afterFirst = covered.Water();
        var openLeft = open.Run(openBoundary, InflowPerStep, StepsOfADay);
        var coveredLeft = first.OutflowUnits + covered.Run(coveredBoundary, InflowPerStep, StepsOfADay - 1);

        Assert.Equal(InflowPerStep, first.RiverInflowUnits);
        Assert.True(afterFirst[2] > 0, "The water did not fall off the obstacle.");
        Assert.Equal(StepsOfADay * (long)InflowPerStep, open.Total + openLeft);
        Assert.Equal(StepsOfADay * (long)InflowPerStep, covered.Total + coveredLeft);
        Assert.Equal(0, covered.Water()[0]);
        Assert.True(coveredLeft > 0, "The water never reached the outlet.");
    }

    private static void AssertEveryInletGets(int units, IReadOnlyList<WaterDeposit> parts)
    {
        Assert.Equal(3, parts.Count);
        Assert.All(parts, part => Assert.Equal(units, part.Units));
    }

    // Falls 0.1 m per cell towards the east.
    private static double Slope(int x) => (Channel.Length - 1 - x) * 0.1;

    private static CellIndex[] Cells(params int[] cells) => [.. cells.Select(cell => new CellIndex(cell))];

    /// <summary>A channel one cell wide, run by the CPU twin with the planner.</summary>
    private sealed class Channel : IDisposable
    {
        public const int Length = 8;

        private readonly GridShape _shape = new(Length, 1, 1);
        private WaterChunkSummary _summary =
            new(0, Enumerable.Repeat(new ChunkWater(0, 0, 0, new Elevation(0)), Length).ToArray());

        private long _step;

        public Channel(Func<int, double> bedMetres)
        {
            var bed = Enumerable.Range(0, Length).Select(x => ElevationOf(bedMetres(x))).ToArray();
            Solver = new CpuWaterSolver(_shape, bed, WaterTestValley.Parameters with
            {
                ActivationPeriodSubsteps = 1,
            }, WaterTestValley.Runner);
        }

        public CpuWaterSolver Solver { get; }

        public long Total => Water().Sum(units => (long)units);

        public static Elevation ElevationOf(double metres) => new((int)Math.Round(metres * 10_000));

        public WaterChunkSummary Step(RiverBoundary boundary, long volume, params BedElevationEdit[] edits)
        {
            var substeps = WaterSubstepPlanner.Plan(_summary, WaterTestValley.Parameters);
            var input = new WaterStepInput
            {
                ElevationEdits = edits,
                RiverInflows = boundary.Split(new WaterVolume(volume)),
                Outlets = boundary.Outlets,
            };

            Solver.BeginStep(++_step, input, substeps);
            Solver.Advance(substeps);
            _summary = Solver.WaitSummary(_step);

            return _summary;
        }

        /// <returns>What left the map in those steps.</returns>
        public long Run(RiverBoundary boundary, long volume, int steps) =>
            Enumerable.Range(0, steps).Aggregate(0L, (left, _) => left + Step(boundary, volume).OutflowUnits);

        public int[] Water()
        {
            var state = Solver.ExportState();

            return [.. Enumerable.Range(0, Length).Select(x => state.WaterAt(new CellIndex(x)))];
        }

        public void Dispose() => Solver.Dispose();
    }
}
