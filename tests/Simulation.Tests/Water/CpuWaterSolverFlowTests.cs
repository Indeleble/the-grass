using System;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public class CpuWaterSolverFlowTests
{
    private const int Metre = WaterTestValley.UnitsPerMetre;

    // What a film thinner than the minimum flow depth (4 units) and the truncation to whole units may leave
    // behind in a cell.
    private const int FilmPerCell = 16;

    // CA-01b: every cell within 3 mm of the mean level. The fraction of a unit that each face carries over keeps a
    // slow wave that θ does not damp; over 100 000 steps it reached 107 units (2.7 mm) on this sheet.
    private const int LevelTolerance = 120;

    // Two hours of game time to settle, then long enough to have seen the highest crest of that wave.
    private const int SettlingSteps = 120;
    private const int LevelHorizonSteps = 2_000;

    // One face, one substep of 1 s: q = g × h × Δt × (−S) = 9.81 × 1 m × 1 s × 0.05 = 0.4905 m²/s,
    // over a face of 2 m: 0.981 m³ = 9810 units.
    [Fact]
    public void OneSubstep_MovesWhatTheFaceEquationGives()
    {
        var after = OneSecond(Metre, Metre * 9 / 10);

        Assert.InRange(Metre - after.WaterAt(new CellIndex(0)), 9_809, 9_810);
        Assert.Equal(Metre * 19 / 10, after.WaterAt(new CellIndex(0)) + after.WaterAt(new CellIndex(1)));
        Assert.Equal((double)(float)0.4905, after.FlowAt(new FaceIndex(0)), 1e-6);
    }

    [Fact]
    public void Face_NeverTakesMoreThanAQuarterOfTheDonorWater()
    {
        var after = OneSecond(Metre, 0);

        Assert.Equal(Metre * 3 / 4, after.WaterAt(new CellIndex(0)));
        Assert.Equal(Metre / 4, after.WaterAt(new CellIndex(1)));
    }

    // CA-01a: poured half-way down a ramp, water only goes down and ends in the lowest cell.
    [Fact]
    public void Ramp_TakesAllTheWaterToTheLowestCellAndNoneUphill()
    {
        using var valley = new WaterTestValley(16, 1, (x, _) => (15 - x) * 0.2, (x, _) => x == 7 ? 0.1 : 0);

        for (var step = 0; step < 60; step++)
        {
            valley.Run(1);
            Assert.All(valley.Water().Take(7), units => Assert.Equal(0, units));
        }

        Assert.InRange(valley.WaterAt(15, 0), valley.InitialTotal - (9 * FilmPerCell), valley.InitialTotal);
    }

    // CA-01b
    [Trait("Category", "Slow")]
    [Fact]
    public void UnevenSheetOnFlatGround_EndsLevel()
    {
        using var valley = new WaterTestValley(8, 8, (_, _) => 0, (x, z) => 0.2 + (((x * 5) + (z * 3)) % 7 * 0.05));

        valley.Run(SettlingSteps);

        for (var step = SettlingSteps; step <= LevelHorizonSteps; step++)
        {
            var water = valley.Water();
            var mean = water.Average();
            Assert.InRange(water.Max(units => Math.Abs(units - mean)), 0, LevelTolerance);
            valley.Run(1);
        }

        Assert.Equal(valley.InitialTotal, valley.Total);
    }

    // CA-08a: the low lip is 0.5 m, the high one 1 m and the basin starts 0.8 m deep.
    [Fact]
    public void FullBasin_SpillsOverTheLowestLipAndKeepsItsCapacity()
    {
        using var valley = Basin(leftLip: 0.5, rightLip: 1.0);

        valley.Run(200);

        var water = valley.Water();
        var kept = water.Skip(5).Take(3).Sum(units => (long)units);
        Assert.InRange(kept, 3L * Metre / 2, (3L * Metre / 2) + (3 * Metre / 100));
        Assert.All(water.Skip(9), units => Assert.Equal(0, units));
        Assert.True(water.Take(4).Sum(units => (long)units) > 0);
    }

    // CA-08b: equal lips on symmetric ground spill as exact mirror images.
    [Fact]
    public void BasinWithTwoEqualLips_SpillsAsAnExactMirror()
    {
        using var valley = Basin(leftLip: 0.5, rightLip: 0.5);

        for (var step = 0; step < 30; step++)
        {
            valley.Run(1);
            var water = valley.Water();
            Assert.Equal(water.Reverse(), water);
        }

        Assert.True(valley.Water().Take(4).Sum() > 0);
        Assert.Equal(valley.InitialTotal, valley.Total);
    }

    // No direction is favoured: swapping x and z swaps the result, cell by cell.
    [Fact]
    public void TransposedMap_GivesTheTransposedWater()
    {
        static double BedAt(int x, int z) => (x + (2 * z)) % 5 * 0.1;
        static double DepthAt(int x, int z) => x == 2 && z == 1 ? 1.5 : 0;
        using var valley = new WaterTestValley(8, 6, BedAt, DepthAt);
        using var transposed = new WaterTestValley(6, 8, (x, z) => BedAt(z, x), (x, z) => DepthAt(z, x));

        for (var step = 0; step < 30; step++)
        {
            valley.Run(1);
            transposed.Run(1);
            for (var z = 0; z < 6; z++)
            {
                for (var x = 0; x < 8; x++)
                {
                    Assert.Equal(valley.WaterAt(x, z), transposed.WaterAt(z, x));
                }
            }
        }
    }

    // CA-16a: a slope down to each border in turn.
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 1)]
    public void Borders_LetNoWaterOut(int downX, int downZ)
    {
        using var valley = new WaterTestValley(8, 8, (x, z) => 2 - (0.1 * ((x * downX) + (z * downZ))), (_, _) => 0.05);

        valley.Run(60);

        Assert.Equal(valley.InitialTotal, valley.Total);
    }

    // CA-19e: a step of 2 m.
    [Fact]
    public void Water_FallsDownAStepAndIsNotHeldAbove()
    {
        using var valley = new WaterTestValley(8, 1, (x, _) => x < 4 ? 2 : 0, (x, _) => x < 4 ? 0.2 : 0);

        valley.Run(120);

        Assert.InRange(valley.Water().Take(4).Sum(), 0, 4 * FilmPerCell);
        Assert.Equal(valley.InitialTotal, valley.Total);
    }

    // CA-19f: a wall of 1 m.
    [Theory]
    [InlineData(0.5, false)]
    [InlineData(1.2, true)]
    public void Wall_IsOnlyPassedOverItsTop(double depth, bool overflows)
    {
        using var valley = new WaterTestValley(9, 1, (x, _) => x == 4 ? 1 : 0, (x, _) => x < 4 ? depth : 0);

        valley.Run(60);

        Assert.Equal(overflows, valley.Water().Skip(5).Sum() > 0);
        Assert.Equal(valley.InitialTotal, valley.Total);
    }

    // With one substep a step is far beyond the stable one, as when the sheet has grown since the lagged
    // summary: the donor cap still conserves the water and keeps every cell at zero or above.
    [Fact]
    public void TooFewSubsteps_StillConserveEveryUnit()
    {
        var shape = new GridShape(8, 8, 1);
        using var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (x, z) => (x + z) % 3 * 0.3), WaterTestValley.Parameters,
            WaterTestValley.Runner);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(0), 5 * Metre);
        solver.Load(state);

        for (var step = 1; step <= 100; step++)
        {
            solver.BeginStep(step, new WaterStepInput(), 1);
            solver.Advance(1);
            var after = solver.ExportState();
            var water = Enumerable.Range(0, shape.CellCount).Select(i => after.WaterAt(new CellIndex(i))).ToArray();
            Assert.Equal(5L * Metre, water.Sum(units => (long)units));
            Assert.All(water, units => Assert.True(units >= 0));
        }
    }

    [Fact]
    public void StepRunInParts_GivesTheSameResultAsWhole()
    {
        using var whole = Loaded();
        using var parts = Loaded();

        whole.BeginStep(1, new WaterStepInput(), 40);
        parts.BeginStep(1, new WaterStepInput(), 40);

        Assert.Equal(0, whole.Advance(1000));
        Assert.Equal(33, parts.Advance(7));
        Assert.False(parts.TryTakeSummary(1, out _));
        Assert.Throws<InvalidOperationException>(() => parts.ExportState());
        Assert.Equal(0, parts.Advance(33));
        AssertSameState(whole.ExportState(), parts.ExportState());
    }

    // Everything the next substep reads is in the exported state (ADR-0001 D16).
    [Fact]
    public void LoadedState_ContinuesAsTheOriginal()
    {
        using var original = Loaded();
        using var resumed = Loaded();

        RunStep(original, 1);
        resumed.Load(original.ExportState());
        RunStep(original, 2);
        RunStep(resumed, 2);

        AssertSameState(original.ExportState(), resumed.ExportState());
    }

    [Fact]
    public void Summary_DescribesEveryChunkAfterTheStep()
    {
        var shape = new GridShape(4, 2, 2);
        using var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (_, _) => 3), WaterTestValley.Parameters, WaterTestValley.Runner);
        var state = new WaterState(shape);
        foreach (var cell in new[] { 0, 1, 4, 5 })
        {
            state.SetWater(new CellIndex(cell), 401);
        }

        solver.Load(state);
        solver.BeginStep(9, new WaterStepInput(), 1);
        solver.Advance(1);
        solver.RequestSheet(9);

        Assert.True(solver.TryTakeSummary(9, out var summary));
        Assert.Equal(9, summary.Step);
        Assert.Equal(2, summary.ChunkCount);
        Assert.Equal(1_604, summary.At(new TerrainChunk(0)).VolumeUnits + summary.At(new TerrainChunk(1)).VolumeUnits);
        Assert.True(summary.At(new TerrainChunk(0)).WetCells > 0);
        Assert.True(solver.TryTakeSheet(out var sheet));
        Assert.Equal(9, sheet.Step);
        Assert.Equal(1_604, sheet.Water.ToArray().Sum());
    }

    // Historia 029f, CA-HID029f-4: the wait the publication falls back on at p + R.
    [Fact]
    public void WaitSheet_HandsOverTheSheetOfTheStepAskedFor_OnlyOnce()
    {
        var shape = new GridShape(4, 2, 2);
        using var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (_, _) => 3), WaterTestValley.Parameters, WaterTestValley.Runner);
        solver.Load(new WaterState(shape));
        solver.BeginStep(9, new WaterStepInput(), 2);
        solver.RequestSheet(9);
        solver.Advance(1);

        Assert.Throws<InvalidOperationException>(() => solver.WaitSheet(9));

        solver.Advance(1);

        Assert.Throws<InvalidOperationException>(() => solver.WaitSheet(8));
        Assert.Equal(9, solver.WaitSheet(9).Step);
        Assert.Throws<InvalidOperationException>(() => solver.WaitSheet(9));
    }

    [Fact]
    public void InputsOfLaterStories_AreNotSilentlyIgnored()
    {
        using var solver = Loaded();
        // The valley has one climate region, the region 0.
        var input = new WaterStepInput { Rain = [new RegionalRain(1, 1)] };

        Assert.Throws<NotSupportedException>(() => solver.BeginStep(1, input, 1));
    }

    private static WaterState OneSecond(int left, int right)
    {
        var shape = new GridShape(2, 1, 1);
        var parameters = WaterTestValley.Parameters with { StepSeconds = 1 };
        using var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (_, _) => 0), parameters, WaterTestValley.Runner);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(0), left);
        state.SetWater(new CellIndex(1), right);

        solver.Load(state);
        RunStep(solver, 1, substeps: 1);

        return solver.ExportState();
    }

    private static CpuWaterSolver Loaded()
    {
        var shape = new GridShape(8, 8, 4);
        var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (x, z) => (x + (2 * z)) % 5 * 0.1), WaterTestValley.Parameters,
            WaterTestValley.Runner);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(27), 3 * Metre);
        solver.Load(state);

        return solver;
    }

    private static void RunStep(CpuWaterSolver solver, long step, int substeps = 40)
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

    // Four cells of drain, the left lip, a basin of three cells, the right lip and four more cells of drain.
    private static WaterTestValley Basin(double leftLip, double rightLip) => new(
        13,
        1,
        (x, _) => x == 4 ? leftLip : x == 8 ? rightLip : x is > 4 and < 8 ? 0 : -2,
        (x, _) => x is > 4 and < 8 ? 0.8 : 0);
}
