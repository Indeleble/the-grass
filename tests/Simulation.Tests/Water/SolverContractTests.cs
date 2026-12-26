using System;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>Story 053: the solver refuses what it used to drop without a word.</summary>
public class SolverContractTests
{
    private const int Substeps = 3;
    private const int Delay = 3;

    private static readonly GridShape Shape = new(32, 8, 4);

    private static readonly WaterSolverParameters Parameters = WaterTestValley.Parameters with
    {
        StepSeconds = 5,
        ActivationPeriodSubsteps = 4,
    };

    // CA-H053-1.
    [Fact]
    public void SheetOfAPastStep_IsRefused()
    {
        using var solver = Loaded();
        Step(solver, 1);
        Step(solver, 2);

        Assert.Throws<InvalidOperationException>(() => solver.RequestSheet(1));
    }

    // CA-H053-1: half way through a step, the one before is past, and the one under way and those to come are not.
    [Fact]
    public void HalfWayThroughAStep_OnlyTheSheetsOfPastStepsAreRefused()
    {
        using var solver = Loaded();
        Step(solver, 1);
        solver.BeginStep(2, new WaterStepInput(), Substeps);
        solver.Advance(1);

        Assert.Throws<InvalidOperationException>(() => solver.RequestSheet(1));
        solver.RequestSheet(3);
        solver.RequestSheet(2);
        Assert.False(solver.TryTakeSheet(out _));
        solver.Advance(Substeps);

        Assert.Equal(2, solver.WaitSheet(2).Step);
    }

    // CA-H053-1: a load starts over; an older save must get its first sheet.
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void AfterALoad_TheSheetOfAnEarlierStepIsAdmitted(long step)
    {
        using var solver = Loaded();
        Step(solver, 1);
        Step(solver, 2);

        solver.Load(Start());

        Assert.Null(Record.Exception(() => solver.RequestSheet(step)));
    }

    // CA-H053-1: a number begun before the load is not a step that has ended since.
    [Fact]
    public void AfterALoad_TheSheetOfAStepNotYetBegun_HoldsTheWaterOfItsEnd()
    {
        using var solver = Loaded();
        Step(solver, 1);
        Step(solver, 2);
        solver.Load(Start());

        solver.RequestSheet(2);
        Step(solver, 2);

        var sheet = solver.WaitSheet(2);
        var end = solver.ExportState();
        Assert.Equal(
            Enumerable.Range(0, Shape.CellCount).Select(i => end.WaterAt(new CellIndex(i))),
            sheet.Water.ToArray());
    }

    // CA-H053-2: refused and nothing changed. The load after a failure is CA-HID041-3.
    [Fact]
    public void LoadHalfWayThroughAStep_IsRefusedAndChangesNothing()
    {
        using var solver = Loaded();
        using var reference = Loaded();
        solver.BeginStep(1, new WaterStepInput(), Substeps);
        reference.BeginStep(1, new WaterStepInput(), Substeps);
        solver.Advance(1);
        reference.Advance(1);

        Assert.Throws<InvalidOperationException>(() => solver.Load(new WaterState(Shape)));
        solver.Advance(Substeps);
        reference.Advance(Substeps);

        AssertSameState(reference.ExportState(), solver.ExportState());
    }

    // CA-H053-3: characterisation, as whoever steps the water takes the summaries as they arrive.
    [Fact]
    public void SummariesNotYetUsed_DoNotPileUpInTheSolver()
    {
        using var solver = Loaded();
        var summary = new WaterChunkSummary(-1, [new ChunkWater(20_000, 1, 1, new Elevation(0))]);
        var water = new WaterSimulation(solver, Parameters, WaterSnapshot.Initial(Start(), summary, Delay));

        for (var step = 0; step < 10 * Delay; step++)
        {
            water.BeginStep(new WaterStepInput());
            water.Advance(int.MaxValue);

            Assert.InRange(solver.PendingSummaryCount, 0, 1);
        }
    }

    private static CpuWaterSolver Loaded()
    {
        var solver = new CpuWaterSolver(
            Shape, WaterTestValley.Bed(Shape, (_, _) => 0), Parameters, WaterTestValley.Runner);
        solver.Load(Start());

        return solver;
    }

    // Two metres of water held on one end of a flat floor.
    private static WaterState Start()
    {
        var state = new WaterState(Shape);
        for (var i = 0; i < Shape.CellCount; i++)
        {
            if (Shape.CellAt(new CellIndex(i)).X < 8)
            {
                state.SetWater(new CellIndex(i), 2 * WaterTestValley.UnitsPerMetre);
            }
        }

        return state;
    }

    private static void Step(CpuWaterSolver solver, long step)
    {
        solver.BeginStep(step, new WaterStepInput(), Substeps);
        solver.Advance(Substeps);
    }

    private static void AssertSameState(WaterState expected, WaterState actual)
    {
        for (var i = 0; i < expected.Shape.CellCount; i++)
        {
            Assert.Equal(expected.WaterAt(new CellIndex(i)), actual.WaterAt(new CellIndex(i)));
        }

        for (var i = 0; i < expected.Shape.FaceCount; i++)
        {
            Assert.Equal(expected.FlowAt(new FaceIndex(i)), actual.FlowAt(new FaceIndex(i)));
            Assert.Equal(expected.RemainderAt(new FaceIndex(i)), actual.RemainderAt(new FaceIndex(i)));
        }
    }
}
