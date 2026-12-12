using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Story 006: what a step takes out of the water and puts into it before its first substep (ADR-0020 D7). One
/// unit is 0.1 L: 10 m³ are 100 000 units.
/// </summary>
public class WaterSourcesTests
{
    private const int CubicMetre = 10_000;

    // CA-15a.
    [Fact]
    public void ShortWater_IsSharedInTheSameFraction()
    {
        using var solver = Cells(10 * CubicMetre);
        var input = new WaterStepInput { Withdrawals = [Take(0, 1, 8 * CubicMetre), Take(0, 2, 12 * CubicMetre)] };

        var summary = Step(solver, input);

        Assert.Equal([4 * CubicMetre, 6 * CubicMetre], summary.ServedWithdrawals);
        Assert.Equal(0, Water(solver, 0));
    }

    [Fact]
    public void EnoughWater_ServesEveryRequestWhole()
    {
        using var solver = Cells(100);

        var summary = Step(solver, new WaterStepInput { Withdrawals = [Take(0, 1, 30), Take(0, 2, 50)] });

        Assert.Equal([30, 50], summary.ServedWithdrawals);
        Assert.Equal(20, Water(solver, 0));
    }

    // CA-15c.
    [Fact]
    public void NoWater_ServesNothing()
    {
        using var solver = Cells(0);

        var summary = Step(solver, new WaterStepInput { Withdrawals = [Take(0, 1, 8), Take(0, 2, 12)] });

        Assert.Equal([0, 0], summary.ServedWithdrawals);
        Assert.Equal(0, Water(solver, 0));
    }

    [Fact]
    public void NoRequests_TakeNothing()
    {
        using var solver = Cells(100);

        var summary = Step(solver, new WaterStepInput());

        Assert.Empty(summary.ServedWithdrawals);
        Assert.Empty(summary.ServedTransfers);
        Assert.Equal(100, Water(solver, 0));
    }

    // CA-15b: whatever the order of arrival, the lists reach the solver in canonical order, and the unit left
    // over by the rounding down goes to the first one.
    [Theory]
    [InlineData(1, 2, 3)]
    [InlineData(1, 3, 2)]
    [InlineData(2, 1, 3)]
    [InlineData(2, 3, 1)]
    [InlineData(3, 1, 2)]
    [InlineData(3, 2, 1)]
    public void AnyOrderOfArrival_GivesTheSameDeliveries(int first, int second, int third)
    {
        var arrived = new[] { first, second, third }.Select(who => Take(0, who, who == 3 ? 4 : 3));
        using var solver = Cells(5);

        var summary = Step(solver, new WaterStepInput { Withdrawals = [.. arrived.OrderBy(take => take.Requester)] });

        Assert.Equal([2, 1, 2], summary.ServedWithdrawals);
    }

    [Fact]
    public void LeftOverUnits_FollowTheSystemBeforeTheRequester()
    {
        using var solver = Cells(1);
        var input = new WaterStepInput
        {
            Withdrawals = [new WaterWithdrawal(new CellIndex(0), 1, 1, 1)],
            Transfers = [new WaterTransfer(new CellIndex(0), new CellIndex(2), 0, 9, 1)],
        };

        var summary = Step(solver, input);

        Assert.Equal([0], summary.ServedWithdrawals);
        Assert.Equal([1], summary.ServedTransfers);
    }

    [Fact]
    public void HugeRequests_AreSharedWithoutOverflow()
    {
        using var solver = Cells(2_000_000_000);

        var summary = Step(
            solver, new WaterStepInput { Withdrawals = [Take(0, 1, 2_000_000_000), Take(0, 2, 2_000_000_000)] });

        Assert.Equal([1_000_000_000, 1_000_000_000], summary.ServedWithdrawals);
    }

    // CA-15h: a deposit of the same step is not yet there to be taken.
    [Fact]
    public void Withdrawals_GoBeforeDeposits()
    {
        using var solver = Cells(100);
        var input = new WaterStepInput
        {
            Withdrawals = [Take(0, 1, 200)],
            Deposits = [new WaterDeposit(new CellIndex(0), 50)],
        };

        var summary = Step(solver, input);

        Assert.Equal([100], summary.ServedWithdrawals);
        Assert.Equal(50, Water(solver, 0));
    }

    // CA-15h: what a transfer takes reaches its destination in the same step, after every extraction, even if
    // the destination comes first in the list of cells.
    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 0)]
    public void Transfer_PutsWhatItServedInTheDestinationAfterEveryExtraction(int source, int destination)
    {
        var shape = WalledShape();
        using var solver = Walled(shape);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(source), 70);
        solver.Load(state);
        var input = new WaterStepInput
        {
            Withdrawals = [Take(destination, 1, 30)],
            Transfers = [new WaterTransfer(new CellIndex(source), new CellIndex(destination), 2, 1, 100)],
        };

        var summary = Step(solver, input);

        Assert.Equal([0], summary.ServedWithdrawals);
        Assert.Equal([70], summary.ServedTransfers);
        Assert.Equal(0, Water(solver, source));
        Assert.Equal(70, Water(solver, destination));
    }

    [Fact]
    public void ServedAmounts_ComeBackInTheOrderOfTheInputAndTheBalanceIsExact()
    {
        var shape = new GridShape(32, 32, 16);
        using var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (x, z) => (x + z) % 4 * 0.05), Parameters(8), WaterTestValley.Runner);
        var state = new WaterState(shape);
        for (var cell = 0; cell < 64; cell++)
        {
            state.SetWater(new CellIndex(cell), 1_000 + cell);
        }

        solver.Load(state);
        var total = Total(solver, shape);

        for (var step = 1; step <= 5; step++)
        {
            var input = new WaterStepInput
            {
                Withdrawals = [Take(3, 1, 700), Take(3, 2, 900), Take(40, 1, 5), Take(900, 1, 50)],
                Transfers = [new WaterTransfer(new CellIndex(10), new CellIndex(1_000), 2, 7, 5_000)],
                Deposits = [new WaterDeposit(new CellIndex(500), 333)],
            };
            var summary = Step(solver, input, step, substeps: 4);

            total += 333 - summary.ServedWithdrawals.Sum(units => (long)units);
            Assert.Equal(4, summary.ServedWithdrawals.Count);
            Assert.All(
                summary.ServedWithdrawals.Zip(input.Withdrawals), pair => Assert.InRange(pair.First, 0, pair.Second.Units));
            Assert.Equal(total, Total(solver, shape));
        }
    }

    // A chunk with inputs is computed even if it was dry (story 005).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WaterPutIntoADryChunk_FlowsInTheSameStep(bool byTransfer)
    {
        var shape = new GridShape(32, 32, 8);
        using var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (_, _) => 0), Parameters(8), WaterTestValley.Runner);
        var target = shape.IndexOf(new GridCell(27, 27));
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(0), 40_000);
        solver.Load(state);
        Step(solver, new WaterStepInput(), step: 1, substeps: 1);
        var input = byTransfer
            ? new WaterStepInput { Transfers = [new WaterTransfer(new CellIndex(0), target, 0, 1, 1_000)] }
            : new WaterStepInput { Deposits = [new WaterDeposit(target, 40_000)] };

        Step(solver, input, step: 2, substeps: 4);

        Assert.True(Water(solver, target.Value + 1) > 0);
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 0, -1)]
    public void NegativeAmounts_AreRejected(int taken, int moved, int deposited)
    {
        Assert.Throws<ArgumentException>(() => new WaterStepInput
        {
            Withdrawals = [Take(0, 1, taken)],
            Transfers = [new WaterTransfer(new CellIndex(0), new CellIndex(1), 0, 1, moved)],
            Deposits = [new WaterDeposit(new CellIndex(0), deposited)],
        });
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    public void CellBeyondTheMap_IsRejectedBeforeTheStepStarts(int source, int destination)
    {
        using var solver = Cells(10);
        var input = new WaterStepInput
        {
            Transfers = [new WaterTransfer(new CellIndex(source), new CellIndex(destination), 0, 1, 1)],
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => solver.BeginStep(1, input, 1));
        Assert.Equal(10, Water(solver, 0));
    }

    private static WaterSolverParameters Parameters(int period) =>
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = period };

    private static GridShape WalledShape() => new(3, 1, 1);

    // Three cells with a wall in the middle, so that nothing flows between the other two.
    private static CpuWaterSolver Walled(GridShape shape) => new(
        shape, WaterTestValley.Bed(shape, (x, _) => x == 1 ? 100_000 : 0), Parameters(1), WaterTestValley.Runner);

    private static CpuWaterSolver Cells(int firstCell)
    {
        var shape = WalledShape();
        var solver = Walled(shape);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(0), firstCell);
        solver.Load(state);

        return solver;
    }

    private static WaterWithdrawal Take(int cell, long requester, int units) =>
        new(new CellIndex(cell), 0, requester, units);

    private static WaterChunkSummary Step(
        CpuWaterSolver solver, WaterStepInput input, long step = 1, int substeps = 1)
    {
        solver.BeginStep(step, input, substeps);
        solver.Advance(substeps);

        return solver.WaitSummary(step);
    }

    private static int Water(CpuWaterSolver solver, int cell) => solver.ExportState().WaterAt(new CellIndex(cell));

    private static long Total(CpuWaterSolver solver, GridShape shape)
    {
        var state = solver.ExportState();

        return Enumerable.Range(0, shape.CellCount).Sum(cell => (long)state.WaterAt(new CellIndex(cell)));
    }
}
