using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// A chunk with water activates only the neighbours its water can reach before the next activation (hidrología
/// 044, D103): a reach of max(period, 2) cells, counted in rows plus columns from one same cell. The result has to
/// be the same, bit for bit, as computing every chunk.
/// </summary>
public sealed class DirectionalActivationTests
{
    private const int Metre = WaterTestValley.UnitsPerMetre;
    private const int ChunkSide = 16;

    // Three by three chunks: the one in the middle has a neighbour on every side.
    private const int Side = 3 * ChunkSide;
    private const int Middle = 4;

    private static readonly WaterStepInput Calm = new();

    // CA-HID044-1: with a period of 4, a side is reached from the 4 columns (or rows) next to it.
    [Theory]
    [InlineData(8, 8, new[] { Middle })]
    [InlineData(3, 8, new[] { 3, Middle })]
    [InlineData(4, 8, new[] { Middle })]
    [InlineData(12, 8, new[] { Middle, 5 })]
    [InlineData(11, 8, new[] { Middle })]
    [InlineData(8, 3, new[] { 1, Middle })]
    [InlineData(8, 4, new[] { Middle })]
    [InlineData(8, 12, new[] { Middle, 7 })]
    [InlineData(8, 11, new[] { Middle })]
    public void OneWetCell_ActivatesTheSidesWithinTheReach(int x, int z, int[] expected)
    {
        Assert.Equal(expected, ActiveAfterARefresh(4, (ChunkSide + x, ChunkSide + z)));
    }

    // CA-HID044-2: a corner is reached when the columns plus the rows to it are within the reach.
    [Theory]
    [InlineData(1, 1, new[] { 0, 1, 3, Middle })]
    [InlineData(1, 2, new[] { 1, 3, Middle })]
    [InlineData(14, 14, new[] { Middle, 5, 7, 8 })]
    [InlineData(12, 13, new[] { Middle, 5, 7 })]
    [InlineData(13, 0, new[] { 1, 2, Middle, 5 })]
    [InlineData(13, 1, new[] { 1, Middle, 5 })]
    [InlineData(2, 15, new[] { 3, Middle, 6, 7 })]
    [InlineData(2, 14, new[] { 3, Middle, 7 })]
    public void OneWetCell_ActivatesACornerOnlyWithinTheReach(int x, int z, int[] expected)
    {
        Assert.Equal(expected, ActiveAfterARefresh(4, (ChunkSide + x, ChunkSide + z)));
    }

    [Fact]
    public void TwoCellsEachNearOneSide_DoNotActivateTheCornerBetweenThem()
    {
        var active = ActiveAfterARefresh(4, (ChunkSide, ChunkSide + 8), (ChunkSide + 8, ChunkSide));

        Assert.Equal([1, 3, Middle], active);
    }

    // CA-HID044-3: the neighbours beyond the map are left out.
    public static TheoryData<int, int, int[]> AtTheBorder => new()
    {
        { 0, 0, [0] },
        { Side - 1, Side - 1, [8] },
        { Side - 1, 0, [2] },
        { ChunkSide - 1, 0, [0, 1] },
    };

    [Theory]
    [MemberData(nameof(AtTheBorder))]
    public void OneWetCellAtTheBorder_ActivatesNoChunkBeyondTheMap(int x, int z, int[] expected)
    {
        Assert.Equal(expected, ActiveAfterARefresh(4, (x, z)));
    }

    // CA-HID044-4: the chunks of the inputs, and of the outlets at every refresh, keep their 3 × 3 block.
    [Fact]
    public void Deposit_KeepsTheBlockAroundItsChunk()
    {
        var input = new WaterStepInput
        {
            Deposits = [new WaterDeposit(new CellIndex(((ChunkSide + 8) * Side) + ChunkSide + 8), Metre / 100)],
        };

        Assert.Equal(Enumerable.Range(0, 9), ActiveAfter(1, input, 1));
    }

    [Fact]
    public void Outlet_KeepsTheBlockAroundItsChunkAtEveryRefresh()
    {
        var input = new WaterStepInput { Outlets = [new CellIndex(((ChunkSide + 8) * Side) + ChunkSide + 8)] };

        Assert.Equal(Enumerable.Range(0, 9), ActiveAfter(1, input, 2));
    }

    // CA-HID044-5: the reach is never shorter than two cells, for the diffusion of the flow.
    [Theory]
    [InlineData(1, 1, new[] { 3, Middle })]
    [InlineData(1, 2, new[] { Middle })]
    [InlineData(2, 1, new[] { 3, Middle })]
    [InlineData(2, 2, new[] { Middle })]
    [InlineData(3, 2, new[] { 3, Middle })]
    [InlineData(3, 3, new[] { Middle })]
    public void ShortPeriod_ReachesTwoCells(int period, int x, int[] expected)
    {
        Assert.Equal(expected, ActiveAfterARefresh(period, (ChunkSide + x, ChunkSide + 8)));
    }

    // CA-HID044-6 with P1, on a map of chunks of 16, up to a period as long as the side of a chunk.
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(ChunkSide)]
    [Trait("Category", "Slow")]
    public void DamBreak_IsTheSameAsComputingEveryChunk(int period)
    {
        const int side = 4 * ChunkSide;
        AssertSameAsComputingEveryChunk(
            side, (_, z) => (0.5 * (side - z)) + (z < side / 2 ? 3 : 0), (_, z) => z < 4 ? 2 : 0, period, 24,
            _ => Calm);
    }

    // CA-HID044-6 with P5: a slope that drains through its east column and leaves films.
    [Fact]
    [Trait("Category", "Slow")]
    public void DrainingSlope_IsTheSameAsComputingEveryChunk()
    {
        const int side = 4 * ChunkSide;
        var eastColumn = Enumerable.Range(0, side).Select(z => new CellIndex((z * side) + side - 1)).ToArray();
        AssertSameAsComputingEveryChunk(
            side, (x, _) => 0.04 * (side - x), (_, _) => 0.01, 4, 400, _ => new WaterStepInput { Outlets = eastColumn });
    }

    // CA-HID044-6: a front that crosses the corner of four chunks along the diagonal.
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(ChunkSide)]
    public void FrontAcrossACorner_IsTheSameAsComputingEveryChunk(int period)
    {
        const int side = 2 * ChunkSide;
        AssertSameAsComputingEveryChunk(
            side, (x, z) => 0.1 * ((2 * side) - x - z),
            (x, z) => x is >= 9 and < 13 && z is >= 9 and < 13 ? 0.5 : 0, period, 40, _ => Calm);
    }

    private static int[] ActiveAfterARefresh(int period, params (int X, int Z)[] wet)
    {
        using var run = new ChunkRun(Side, (_, _) => 1, (x, z) => wet.Contains((x, z)) ? 0.01 : 0, period, false);
        run.Step(Calm, 1);

        return run.ActiveChunks();
    }

    private static int[] ActiveAfter(int period, WaterStepInput input, int substeps)
    {
        using var run = new ChunkRun(Side, (_, _) => 1, (_, _) => 0, period, false);
        run.Step(input, substeps);

        return run.ActiveChunks();
    }

    private static void AssertSameAsComputingEveryChunk(
        int side, Func<int, int, double> bed, Func<int, int, double> depth, int period, int steps,
        Func<long, WaterStepInput> inputOf)
    {
        using var active = new ChunkRun(side, bed, depth, period, computeEveryChunk: false);
        using var every = new ChunkRun(side, bed, depth, period, computeEveryChunk: true);
        var stillSeen = false;
        for (var step = 1; step <= steps; step++)
        {
            var expected = every.Step(inputOf(step));
            var actual = active.Step(inputOf(step));
            AssertSameStep(step, every, expected, active, actual);
            stillSeen |= active.ActiveChunks().Length < active.ChunkCount;
        }

        Assert.True(stillSeen, "every chunk was always active: the case proves nothing");
    }

    private static void AssertSameStep(
        int step, ChunkRun expected, WaterChunkSummary expectedSummary, ChunkRun actual,
        WaterChunkSummary actualSummary)
    {
        var (water, flows, remainders) = expected.Snapshot();
        var (actualWater, actualFlows, actualRemainders) = actual.Snapshot();
        Assert.True(water.SequenceEqual(actualWater), $"water at step {step}");
        Assert.True(flows.SequenceEqual(actualFlows), $"flow at step {step}");
        Assert.True(remainders.SequenceEqual(actualRemainders), $"remainder at step {step}");
        Assert.Equal(expectedSummary.OutflowUnits, actualSummary.OutflowUnits);
        for (var chunk = 0; chunk < expectedSummary.ChunkCount; chunk++)
        {
            Assert.True(
                expectedSummary.At(new TerrainChunk(chunk)) == actualSummary.At(new TerrainChunk(chunk)),
                $"summary of chunk {chunk} at step {step}");
        }
    }

    /// <summary>A square map of chunks of 16 run by the twin, with the substeps from the planner.</summary>
    private sealed class ChunkRun : IDisposable
    {
        private readonly GridShape _shape;
        private readonly WaterSolverParameters _parameters;
        private readonly CpuWaterSolver _solver;
        private WaterChunkSummary _summary;
        private long _step;

        public ChunkRun(
            int side, Func<int, int, double> bedMetres, Func<int, int, double> depthMetres, int period,
            bool computeEveryChunk)
        {
            _shape = new GridShape(side, side, ChunkSide);
            _parameters = WaterTestValley.Parameters with { ActivationPeriodSubsteps = period };
            _solver = new CpuWaterSolver(
                _shape, WaterTestValley.Bed(_shape, bedMetres), _parameters, WaterTestValley.Runner)
            {
                ComputeEveryChunk = computeEveryChunk,
            };
            var start = new WaterState(_shape);
            var deepest = 0;
            for (var i = 0; i < _shape.CellCount; i++)
            {
                var cell = _shape.CellAt(new CellIndex(i));
                var units = (int)Math.Round(depthMetres(cell.X, cell.Z) * Metre);
                start.SetWater(new CellIndex(i), units);
                deepest = Math.Max(deepest, units);
            }

            _solver.Load(start);
            _summary = new WaterChunkSummary(0, [new ChunkWater((deepest + 3) / 4, deepest, 1, new Elevation(0))]);
        }

        public int ChunkCount => _shape.ChunkCount;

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

        public (int[] Water, long[] FlowBits, int[] Remainders) Snapshot()
        {
            var state = _solver.ExportState();
            var faces = Enumerable.Range(0, _shape.FaceCount).Select(face => new FaceIndex(face)).ToArray();

            return (
                Enumerable.Range(0, _shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell))).ToArray(),
                faces.Select(face => BitConverter.DoubleToInt64Bits(state.FlowAt(face))).ToArray(),
                faces.Select(state.RemainderAt).ToArray());
        }

        public void Dispose() => _solver.Dispose();
    }
}
