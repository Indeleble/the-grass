using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>Story 005: only the active chunks are computed, and neither that, nor the threads, nor how a step is
/// cut changes the result.</summary>
public class CpuWaterSolverDeterminismTests
{
    private const int Metre = WaterTestValley.UnitsPerMetre;
    private const int Period = 4;

    private static readonly WaterSolverParameters Parameters =
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = Period };

    [Fact]
    public void DryMap_ComputesNoChunk()
    {
        var runner = new CountingRunner();
        using var solver = Solver(new GridShape(32, 32, 4), runner, (_, _) => 0);

        Run(solver, 1, substeps: 8);

        Assert.NotEmpty(runner.Counts);
        Assert.All(runner.Counts, count => Assert.Equal(0, count));
    }

    [Theory]
    // A cell at (1, 1) of a chunk of 4 reaches, within 4 cells, the four sides and the north-west corner only
    // (hidrología 044); the neighbours beyond the map are left out.
    [InlineData(3, 3, 6)]
    [InlineData(0, 0, 3)]
    [InlineData(7, 3, 5)]
    public void WetChunk_ActivatesTheNeighboursItsWaterCanReach(int chunkX, int chunkZ, int expected)
    {
        var runner = new CountingRunner();
        var shape = new GridShape(32, 32, 4);
        using var solver = Solver(shape, runner, (_, _) => 0);
        var state = new WaterState(shape);
        state.SetWater(shape.IndexOf(new GridCell((chunkX * 4) + 1, (chunkZ * 4) + 1)), 100);
        solver.Load(state);

        Run(solver, 1, substeps: 1);

        Assert.Equal(expected, runner.Counts.Max());
    }

    [Fact]
    public void ActiveChunks_AreRefreshedEveryPeriodFromSubstepZero()
    {
        var runner = new CountingRunner();
        var shape = new GridShape(32, 4, 4);
        using var solver = Solver(shape, runner, (_, _) => 0);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(3), 5 * Metre);
        solver.Load(state);
        solver.BeginStep(1, new WaterStepInput(), 3 * Period);

        var perSubstep = new List<int>();
        for (var substep = 0; substep < 3 * Period; substep++)
        {
            runner.Counts.Clear();
            solver.Advance(1);
            perSubstep.Add(runner.Counts.DefaultIfEmpty().Max());
        }

        Assert.Equal([2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4], perSubstep);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(4, 4)]
    [InlineData(8, 4)]
    [InlineData(16, 8)]
    public void SparseActivation_GivesTheSameStateAsEverythingActive(int chunkSide, int period)
    {
        var runner = new CountingRunner();
        var parameters = Parameters with { ActivationPeriodSubsteps = period };
        var sparseShape = new GridShape(64, 64, chunkSide);
        // One chunk as large as the map: whenever there is water, everything is computed.
        var denseShape = new GridShape(64, 64, 64);
        using var sparse = Spill(sparseShape, runner, parameters);
        using var dense = Spill(denseShape, new CountingRunner(), parameters);

        for (var step = 1; step <= 12; step++)
        {
            Run(sparse, step, substeps: 21);
            Run(dense, step, substeps: 21);
            AssertSameState(dense.ExportState(), sparse.ExportState());
        }

        Assert.InRange(runner.Counts.Max(), 1, sparseShape.ChunkCount - 1);
    }

    [Fact]
    public void LoadAfterAWetRun_LeavesNothingOfItInTheInactiveChunks()
    {
        var runner = new CountingRunner();
        var shape = new GridShape(32, 32, 4);
        using var used = Spill(shape, runner, Parameters);
        using var fresh = Spill(shape, new CountingRunner(), Parameters);
        Run(used, 1, substeps: 60);
        var corner = new WaterState(shape);
        corner.SetWater(new CellIndex(shape.CellCount - 1), Metre);
        used.Load(corner);
        fresh.Load(corner);

        for (var step = 2; step <= 4; step++)
        {
            runner.Counts.Clear();
            Run(used, step, substeps: 9);
            Run(fresh, step, substeps: 9);
            AssertSameState(fresh.ExportState(), used.ExportState());
        }

        Assert.InRange(runner.Counts.Max(), 1, 16);
    }

    [Fact]
    public void OneAndSixteenThreads_GiveTheSameState()
    {
        var counting = new CountingRunner();
        using var single = new PartitionRunner(1);
        using var many = new PartitionRunner(16);
        var shape = new GridShape(64, 64, 8);
        using var one = Spill(shape, single, Parameters);
        using var sixteen = Spill(shape, new CountingRunner(many, counting.Counts), Parameters);

        for (var step = 1; step <= 10; step++)
        {
            Run(one, step, substeps: 20);
            Run(sixteen, step, substeps: 20);
        }

        AssertSameState(one.ExportState(), sixteen.ExportState());
        Assert.True(counting.Counts.DefaultIfEmpty().Max() > 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(7)]
    public void AnyCutOfAStep_GivesTheSameStateAndCountsDown(int slice)
    {
        var shape = new GridShape(32, 32, 4);
        using var whole = Spill(shape, new CountingRunner(), Parameters);
        using var cut = Spill(shape, new CountingRunner(), Parameters);
        const int substeps = 21;
        whole.BeginStep(1, new WaterStepInput(), substeps);
        cut.BeginStep(1, new WaterStepInput(), substeps);

        Assert.Equal(0, whole.Advance(substeps));
        for (var left = substeps; left > 0;)
        {
            left = Math.Max(0, left - slice);
            Assert.Equal(left, cut.Advance(slice));
        }

        AssertSameState(whole.ExportState(), cut.ExportState());
    }

    [Fact]
    public void BeginStep_BeforeThePreviousOneEnds_Throws()
    {
        var shape = new GridShape(8, 8, 4);
        using var solver = Spill(shape, new CountingRunner(), Parameters);
        solver.BeginStep(1, new WaterStepInput(), 5);
        solver.Advance(2);

        Assert.Throws<InvalidOperationException>(() => solver.BeginStep(2, new WaterStepInput(), 5));
    }

    // Water moves at most one cell per substep: a longer period than the chunk side would let it leave the
    // active neighbourhood.
    [Fact]
    public void ActivationPeriodLongerThanAChunk_IsRejected()
    {
        var shape = new GridShape(8, 8, 2);

        Assert.Throws<ArgumentException>(() => Solver(shape, new CountingRunner(), (_, _) => 0));
    }

    private static CpuWaterSolver Solver(GridShape shape, IPartitionRunner runner, Func<int, int, double> bed) =>
        new(shape, WaterTestValley.Bed(shape, bed), Parameters, runner);

    // Three deep cells on a rough slope with a corner of the map that the water does not reach at once.
    private static CpuWaterSolver Spill(GridShape shape, IPartitionRunner runner, WaterSolverParameters parameters)
    {
        var bed = WaterTestValley.Bed(shape, (x, z) => ((shape.WidthCells - x) * 0.02) + (((x * 7) + (z * 5)) % 4 * 0.05));
        var solver = new CpuWaterSolver(shape, bed, parameters, runner);
        var state = new WaterState(shape);
        foreach (var x in new[] { 2, 3, 4 })
        {
            state.SetWater(shape.IndexOf(new GridCell(x, 3)), 2 * Metre);
        }

        solver.Load(state);

        return solver;
    }

    private static void Run(CpuWaterSolver solver, long step, int substeps)
    {
        solver.BeginStep(step, new WaterStepInput(), substeps);
        solver.Advance(substeps);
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

    // Keeps the partition count of every section; runs them in order unless given a runner.
    private sealed class CountingRunner(IPartitionRunner? inner = null, List<int>? counts = null) : IPartitionRunner
    {
        public List<int> Counts { get; } = counts ?? [];

        public void Run(int partitionCount, Action<int> body)
        {
            Counts.Add(partitionCount);
            if (inner is not null)
            {
                inner.Run(partitionCount, body);
                return;
            }

            for (var partition = 0; partition < partitionCount; partition++)
            {
                body(partition);
            }
        }
    }
}
