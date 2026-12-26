using System;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>Story 041: a failure half way through a step does not leave the solver half done.</summary>
public class SolverFailureTests
{
    private const int NearlyFull = int.MaxValue - 10;

    // CA-HID041-1: what would overflow the destination is refused before anything is touched.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EntryThatWouldOverflowItsDestination_IsRefusedAtTheStart(int entry)
    {
        var shape = WalledShape();
        using var solver = Walled(shape);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(0), NearlyFull);
        state.SetWater(new CellIndex(2), 100);
        solver.Load(state);

        Assert.Throws<ArgumentException>(() => solver.BeginStep(1, Overflowing(entry), 1));

        Assert.Equal(NearlyFull, Water(solver, 0));
        Assert.Equal(100, Water(solver, 2));
        Step(solver, new WaterStepInput { Withdrawals = [Take(0, 5)] }, step: 1);
        Assert.Equal(NearlyFull - 5, Water(solver, 0));
    }

    // CA-HID041-2.
    [Fact]
    public void FailedAdvance_LeavesTheSolverInvalidWithoutTakingTheWaterAgain()
    {
        var shape = Valley();
        using var solver = Solver(shape, new FailingRunner(WaterTestValley.Runner, failAtCall: 1));
        solver.Load(Start(shape));
        solver.BeginStep(1, Withdrawing(), 4);

        Assert.Throws<InvalidOperationException>(() => solver.Advance(4));

        Assert.Throws<InvalidOperationException>(() => solver.Advance(4));
        Assert.Throws<InvalidOperationException>(() => solver.BeginStep(2, Withdrawing(), 4));
        Assert.Throws<InvalidOperationException>(() => solver.ExportState());
    }

    // Story 053: an invalid solver would take a request that never arrives, or hand over half a step.
    [Fact]
    public void FailedAdvance_RefusesSheetsAndSummaries()
    {
        var shape = Valley();
        using var solver = Solver(shape, new FailingRunner(WaterTestValley.Runner, failAtCall: 1));
        solver.Load(Start(shape));
        solver.BeginStep(1, Withdrawing(), 4);

        Assert.Throws<InvalidOperationException>(() => solver.Advance(4));

        Assert.Throws<InvalidOperationException>(() => solver.RequestSheet(1));
        Assert.Throws<InvalidOperationException>(() => solver.TryTakeSheet(out _));
        Assert.Throws<InvalidOperationException>(() => solver.WaitSheet(1));
        Assert.Throws<InvalidOperationException>(() => solver.TryTakeSummary(1, out _));
        Assert.Throws<InvalidOperationException>(() => solver.WaitSummary(1));
    }

    // CA-HID041-3.
    [Fact]
    public void LoadAfterAFailure_RecoversAndRunsBitForBitLikeANewSolver()
    {
        var shape = Valley();
        using var failed = Solver(shape, new FailingRunner(WaterTestValley.Runner, failAtCall: 1));
        failed.Load(Start(shape));
        failed.BeginStep(1, Withdrawing(), 4);
        Assert.Throws<InvalidOperationException>(() => failed.Advance(4));
        using var fresh = Solver(shape, WaterTestValley.Runner);

        failed.Load(Start(shape));
        fresh.Load(Start(shape));
        for (var step = 1; step <= 3; step++)
        {
            var recovered = Step(failed, Withdrawing(), step, substeps: 4);
            var expected = Step(fresh, Withdrawing(), step, substeps: 4);
            Assert.Equal(expected.ServedWithdrawals, recovered.ServedWithdrawals);
        }

        AssertSameState(fresh.ExportState(), failed.ExportState());
    }

    private static WaterStepInput Overflowing(int entry) => entry switch
    {
        0 => new WaterStepInput { Deposits = [new WaterDeposit(new CellIndex(0), 20)] },
        1 => new WaterStepInput { RiverInflows = [new WaterDeposit(new CellIndex(0), 20)] },

        // The check is conservative: it counts what the transfer asks for, not what it will get.
        2 => new WaterStepInput { Transfers = [new WaterTransfer(new CellIndex(2), new CellIndex(0), 0, 1, 1_000)] },
        _ => new WaterStepInput { Rain = [new RegionalRain(0, 20)] },
    };

    private static WaterStepInput Withdrawing() => new()
    {
        Withdrawals = [Take(3, 700), Take(40, 5), Take(900, 50)],
        Deposits = [new WaterDeposit(new CellIndex(500), 333)],
    };

    private static GridShape Valley() => new(32, 32, 16);

    private static CpuWaterSolver Solver(GridShape shape, IPartitionRunner runner) => new(
        shape,
        WaterTestValley.Bed(shape, (x, z) => (x + z) % 4 * 0.05),
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = 8 },
        runner);

    private static WaterState Start(GridShape shape)
    {
        var state = new WaterState(shape);
        for (var cell = 0; cell < 64; cell++)
        {
            state.SetWater(new CellIndex(cell), 1_000 + cell);
        }

        return state;
    }

    private static GridShape WalledShape() => new(3, 1, 1);

    // Three cells with a wall in the middle, so that nothing flows between the other two.
    private static CpuWaterSolver Walled(GridShape shape) => new(
        shape,
        WaterTestValley.Bed(shape, (x, _) => x == 1 ? 100_000 : 0),
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = 1 },
        WaterTestValley.Runner);

    private static WaterWithdrawal Take(int cell, int units) => new(new CellIndex(cell), 0, 1, units);

    private static WaterChunkSummary Step(CpuWaterSolver solver, WaterStepInput input, long step, int substeps = 1)
    {
        solver.BeginStep(step, input, substeps);
        solver.Advance(substeps);

        return solver.WaitSummary(step);
    }

    private static int Water(CpuWaterSolver solver, int cell) => solver.ExportState().WaterAt(new CellIndex(cell));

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

    // Runs every call through the inner runner, and throws after the given one (0-based) has written its part.
    private sealed class FailingRunner(IPartitionRunner inner, int failAtCall) : IPartitionRunner
    {
        private int _calls;

        public void Run(int partitionCount, Action<int> body)
        {
            inner.Run(partitionCount, body);
            if (_calls++ == failAtCall)
            {
                throw new InvalidOperationException("A partition failed.");
            }
        }
    }
}
