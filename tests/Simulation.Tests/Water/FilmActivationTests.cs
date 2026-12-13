using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Films no deeper than <c>lamina_minima</c> do not move, so their chunks are left out (hidrología 040): the
/// result has to be the same, bit for bit, as computing every chunk.
/// </summary>
public sealed class FilmActivationTests
{
    private const int Metre = WaterTestValley.UnitsPerMetre;
    private const int Side = 32;
    private const int ChunkSide = 8;
    private const int ChunksPerRow = Side / ChunkSide;

    // At the default lamina_minima of the test parameters (0.1 mm), four units of 0.025 mm.
    private const int FilmUnits = 4;

    private static readonly WaterStepInput Calm = new();

    private static readonly bool[] FilmsThenEveryChunk = [false, true];

    // P1, smaller and shorter than the probe of the review: a dam of 2 m breaks on a 25 % slope with a step of 3 m.
    private static double DamSlopeBed(int x, int z) => (0.5 * (Side - z)) + (z < Side / 2 ? 3 : 0);

    private static double DamDepth(int x, int z) => z < 4 ? 2 : 0;

    // P5: a 2 % slope towards the east, under 1 cm of water, that drains through the east column.
    private static double DrainingSlopeBed(int x, int z) => 0.04 * (Side - x);

    private static double CentimetreSheet(int x, int z) => 0.01;

    private static readonly CellIndex[] EastColumn =
        Enumerable.Range(0, Side).Select(z => new CellIndex((z * Side) + Side - 1)).ToArray();

    private static WaterStepInput Draining(long step) => new() { Outlets = EastColumn };

    [Theory]
    [InlineData(1, FilmUnits, false)]
    [InlineData(1, FilmUnits + 1, true)]
    [InlineData(2, 2 * FilmUnits, false)]
    [InlineData(2, (2 * FilmUnits) + 1, true)]
    public void ChunkHoldsWater_OnlyAboveTheSheetThatCarriesFlow(int tenthsOfMillimetre, int units, bool active)
    {
        var parameters = Parameters(4) with { MinFlowDepthMetres = new Ratio(tenthsOfMillimetre, 10_000) };
        using var run = new FilmRun((_, _) => 1, (_, _) => 0, parameters, computeEveryChunk: false);
        run.SetWater(3, 3, units);

        run.Step(Calm, 2);

        Assert.Equal(active, run.ActiveChunks().Length > 0);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(8)]
    [Trait("Category", "Slow")]
    public void DamBreakOnAStep_IsTheSameAsComputingEveryChunk(int period)
    {
        AssertSameAsComputingEveryChunk(DamSlopeBed, DamDepth, period, 24, _ => Calm);
    }

    [Fact]
    public void DrainingSlope_IsTheSameAsComputingEveryChunk()
    {
        AssertSameAsComputingEveryChunk(DrainingSlopeBed, CentimetreSheet, 4, 400, Draining);
    }

    [Fact]
    public void StillChunk_KeepsItsWaterAndHasNoFlow()
    {
        using var run = new FilmRun(DrainingSlopeBed, CentimetreSheet, Parameters(4), computeEveryChunk: false);
        var outflow = 0L;
        for (var step = 1; step <= 400; step++)
        {
            outflow += run.Step(Draining(step)).OutflowUnits;
            Assert.Equal(run.InitialTotal - outflow, run.Snapshot().Water.Sum(units => (long)units));
        }

        var still = StillChunks(run);
        Assert.NotEmpty(still);
        var state = run.Snapshot();
        Assert.Contains(still.SelectMany(CellsOf), cell => state.Water[cell] > 0);
        Assert.All(still.SelectMany(CellsOf), cell =>
        {
            Assert.Equal(0, state.FlowBits[cell * 2]);
            Assert.Equal(0, state.FlowBits[(cell * 2) + 1]);
            Assert.Equal(0, state.Remainders[cell * 2]);
            Assert.Equal(0, state.Remainders[(cell * 2) + 1]);
        });
    }

    [Fact]
    public void Summary_CountsTheFilmsOfStillChunks()
    {
        using var run = new FilmRun(DrainingSlopeBed, CentimetreSheet, Parameters(4), computeEveryChunk: false);
        WaterChunkSummary summary = null!;
        for (var step = 1; step <= 400; step++)
        {
            summary = run.Step(Draining(step));
        }

        var still = StillChunks(run);
        Assert.NotEmpty(still);
        var water = run.Snapshot().Water;
        foreach (var chunk in still)
        {
            var cells = CellsOf(chunk).Select(cell => water[cell]).ToArray();
            var film = summary.At(new TerrainChunk(chunk));
            Assert.Equal(cells.Sum(units => (long)units), film.VolumeUnits);
            Assert.Equal(cells.Count(units => units > 0), film.WetCells);
            Assert.Equal((cells.Max() + 3) / 4, film.MaxDepthTenthsOfMillimetre);
        }

        Assert.Equal(water.Sum(units => (long)units), Enumerable.Range(0, ChunksPerRow * ChunksPerRow)
            .Sum(chunk => summary.At(new TerrainChunk(chunk)).VolumeUnits));
    }

    [Fact]
    public void OnlyFilmsLeft_NoChunkIsActiveBeyondTheOutlets()
    {
        using var run = new FilmRun(DrainingSlopeBed, CentimetreSheet, Parameters(4), computeEveryChunk: false);
        for (var step = 1; step <= 400; step++)
        {
            run.Step(Draining(step));
        }

        var water = run.Snapshot().Water;
        Assert.Contains(water, units => units > 0);
        Assert.All(water, units => Assert.InRange(units, 0, FilmUnits));

        // The outlets keep their chunks, in the east column, and their neighbours active (CA-HID040-7).
        Assert.All(run.ActiveChunks(), chunk => Assert.True(chunk % ChunksPerRow >= ChunksPerRow - 2, $"chunk {chunk}"));
    }

    [Fact]
    public void TakingFromAFilmOrAddingToIt_IsTheSameAsComputingEveryChunk()
    {
        // A film in a still chunk of the west, and another in the second column.
        var taken = new CellIndex((2 * Side) + 2);
        var fed = new CellIndex((20 * Side) + 10);
        WaterStepInput InputOf(long step) => step == 400
            ? new WaterStepInput
            {
                Outlets = EastColumn,
                Withdrawals = [new WaterWithdrawal(taken, 0, 1, 3)],
                Deposits = [new WaterDeposit(fed, 2 * Metre / 100)],
            }
            : Draining(step);

        var still = AssertSameAsComputingEveryChunk(DrainingSlopeBed, CentimetreSheet, 4, 420, InputOf);

        Assert.True(still.Contains(0) && still.Contains((2 * ChunksPerRow) + 1), "both chunks were still");
    }

    [Fact]
    public void SavedAndLoaded_ContinuesAsIfItHadNotStopped()
    {
        using var whole = new FilmRun(DrainingSlopeBed, CentimetreSheet, Parameters(4), computeEveryChunk: false);
        using var first = new FilmRun(DrainingSlopeBed, CentimetreSheet, Parameters(4), computeEveryChunk: false);
        for (var step = 1; step <= 300; step++)
        {
            whole.Step(Draining(step));
            first.Step(Draining(step));
        }

        Assert.NotEmpty(StillChunks(first));
        using var resumed = first.SavedAndLoaded();
        for (var step = 301; step <= 340; step++)
        {
            var expected = whole.Step(Draining(step));
            var actual = resumed.Step(Draining(step));
            AssertSameStep(step, whole.Snapshot(), expected, resumed.Snapshot(), actual);
        }
    }

    [Fact]
    public void FilmOnAnOutletInAStillChunk_LeavesOnce()
    {
        var outlet = new CellIndex((5 * Side) + 5);
        var input = new WaterStepInput { Outlets = [outlet] };
        var runs = FilmsThenEveryChunk
            .Select(every => new FilmRun((_, _) => 1, (_, _) => 0, Parameters(2), every))
            .ToArray();
        try
        {
            foreach (var run in runs)
            {
                run.SetWater(5, 5, FilmUnits - 1);

                var summary = run.Step(input, 5);
                Assert.Equal(FilmUnits - 1, summary.OutflowUnits);
                Assert.Equal(0L, run.Snapshot().Water.Sum(units => (long)units));

                // With an odd number of substeps the other copy is read next: it has to be dry too.
                run.Step(Calm, 3);
                Assert.Equal(0L, run.Snapshot().Water.Sum(units => (long)units));
            }

            Assert.Equal(runs[1].Snapshot().Water, runs[0].Snapshot().Water);
        }
        finally
        {
            Array.ForEach(runs, run => run.Dispose());
        }
    }

    private static WaterSolverParameters Parameters(int period) =>
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = period };

    private static IEnumerable<int> CellsOf(int chunk)
    {
        var x = chunk % ChunksPerRow * ChunkSide;
        var z = chunk / ChunksPerRow * ChunkSide;
        for (var row = z; row < z + ChunkSide; row++)
        {
            for (var column = x; column < x + ChunkSide; column++)
            {
                yield return (row * Side) + column;
            }
        }
    }

    private static int[] StillChunks(FilmRun run) =>
        Enumerable.Range(0, ChunksPerRow * ChunksPerRow).Except(run.ActiveChunks()).ToArray();

    // Returns every chunk that was still at the end of some step.
    private static HashSet<int> AssertSameAsComputingEveryChunk(
        Func<int, int, double> bed, Func<int, int, double> depth, int period, int steps,
        Func<long, WaterStepInput> inputOf)
    {
        using var films = new FilmRun(bed, depth, Parameters(period), computeEveryChunk: false);
        using var every = new FilmRun(bed, depth, Parameters(period), computeEveryChunk: true);
        var still = new HashSet<int>();
        for (var step = 1; step <= steps; step++)
        {
            var expected = every.Step(inputOf(step));
            var actual = films.Step(inputOf(step));
            AssertSameStep(step, every.Snapshot(), expected, films.Snapshot(), actual);
            still.UnionWith(StillChunks(films));
        }

        Assert.NotEmpty(still);

        return still;
    }

    private static void AssertSameStep(
        int step, StepState expected, WaterChunkSummary expectedSummary, StepState actual,
        WaterChunkSummary actualSummary)
    {
        Assert.True(expected.Water.SequenceEqual(actual.Water), $"water at step {step}");
        Assert.True(expected.FlowBits.SequenceEqual(actual.FlowBits), $"flow at step {step}");
        Assert.True(expected.Remainders.SequenceEqual(actual.Remainders), $"remainder at step {step}");
        Assert.Equal(expectedSummary.OutflowUnits, actualSummary.OutflowUnits);
        Assert.Equal(expectedSummary.ServedWithdrawals, actualSummary.ServedWithdrawals);
        for (var chunk = 0; chunk < expectedSummary.ChunkCount; chunk++)
        {
            Assert.True(
                expectedSummary.At(new TerrainChunk(chunk)) == actualSummary.At(new TerrainChunk(chunk)),
                $"summary of chunk {chunk} at step {step}");
        }
    }

    internal sealed record StepState(int[] Water, long[] FlowBits, int[] Remainders);

    /// <summary>A 32 × 32 map of 8-cell chunks run by the twin, with the substeps from the planner.</summary>
    private sealed class FilmRun : IDisposable
    {
        private readonly GridShape _shape;
        private readonly IReadOnlyList<Elevation> _bed;
        private readonly WaterSolverParameters _parameters;
        private readonly bool _computeEveryChunk;
        private readonly CpuWaterSolver _solver;
        private WaterState _initial;
        private WaterChunkSummary _summary;
        private long _step;

        public FilmRun(
            Func<int, int, double> bedMetres, Func<int, int, double> depthMetres, WaterSolverParameters parameters,
            bool computeEveryChunk)
        {
            _shape = new GridShape(Side, Side, ChunkSide);
            _bed = WaterTestValley.Bed(_shape, bedMetres);
            _parameters = parameters;
            _computeEveryChunk = computeEveryChunk;
            _solver = NewSolver();
            _initial = new WaterState(_shape);
            var deepest = 0;
            for (var i = 0; i < _shape.CellCount; i++)
            {
                var cell = _shape.CellAt(new CellIndex(i));
                var units = (int)Math.Round(depthMetres(cell.X, cell.Z) * Metre);
                _initial.SetWater(new CellIndex(i), units);
                deepest = Math.Max(deepest, units);
            }

            _solver.Load(_initial);
            _summary = new WaterChunkSummary(0, [new ChunkWater((deepest + 3) / 4, deepest, 1, new Elevation(0))]);
            InitialTotal = Snapshot().Water.Sum(units => (long)units);
        }

        private FilmRun(FilmRun saved)
        {
            _shape = saved._shape;
            _bed = saved._bed;
            _parameters = saved._parameters;
            _computeEveryChunk = saved._computeEveryChunk;
            _solver = NewSolver();
            _initial = saved._solver.ExportState();
            _solver.Load(_initial);
            _summary = saved._summary;
            _step = saved._step;
        }

        public long InitialTotal { get; private set; }

        public FilmRun SavedAndLoaded() => new(this);

        public void SetWater(int x, int z, int units)
        {
            _initial.SetWater(new CellIndex((z * Side) + x), units);
            _solver.Load(_initial);
            InitialTotal = Snapshot().Water.Sum(water => (long)water);
        }

        public WaterChunkSummary Step(WaterStepInput input, int? substeps = null)
        {
            _step++;
            var count = substeps ?? WaterSubstepPlanner.Plan(_summary, _parameters);
            _solver.BeginStep(_step, input, count);
            _solver.Advance(count);
            _summary = _solver.WaitSummary(_step);

            return _summary;
        }

        public int[] ActiveChunks() => _solver.ActiveChunkList();

        public StepState Snapshot()
        {
            var state = _solver.ExportState();
            var faces = Enumerable.Range(0, _shape.FaceCount).Select(face => new FaceIndex(face)).ToArray();

            return new StepState(
                Enumerable.Range(0, _shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell))).ToArray(),
                faces.Select(face => BitConverter.DoubleToInt64Bits(state.FlowAt(face))).ToArray(),
                faces.Select(state.RemainderAt).ToArray());
        }

        public void Dispose() => _solver.Dispose();

        private CpuWaterSolver NewSolver() =>
            new(_shape, _bed, _parameters, WaterTestValley.Runner) { ComputeEveryChunk = _computeEveryChunk };
    }
}
