using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Random maps with random channels that come, go and shut while the water runs (obras hidráulicas 009; ADR-0020 D9):
/// neither the choice of chunks nor a save half way changes a bit, and no water is made or lost.
/// </summary>
public sealed class ChannelSweepTests
{
    private const int Side = 48;
    private const int Steps = 40;
    private const int Substeps = 20;
    private const int StepsBetweenSaves = 7;

    // Inputs keep their chunks active: without some steps alone, the choice of chunks would never be seen.
    private const int StepsBetweenInputs = 5;
    private const int Edits = 6;
    private const int WetSpots = 12;

    private static readonly GridShape Shape = new(Side, Side, 8);

    private static readonly CellIndex[] Outlets =
        [.. Enumerable.Range(Shape.CellCount - Side, Side).Select(cell => new CellIndex(cell))];

    // A film of 2 mm, so that chunks often go still with water left in their ditches. Less than one lies on every
    // cell at the start, which a new channel can let out.
    private const int FilmUnits = 80;

    private static readonly WaterSolverParameters Parameters = WaterTestValley.Parameters with
    {
        StepSeconds = 10,
        MinFlowDepthMetres = new(2, 1_000),
        ActivationPeriodSubsteps = 8,
    };

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void NeitherTheActiveChunksNorASave_ChangeTheState(int seed)
    {
        var random = new Random(seed);
        var bed = Bed(random);
        var state = Wet(random);
        var expectedTotal = Total(state);
        var table = new SortedDictionary<int, ChannelFace>();
        using var active = NewSolver(bed, state);
        using var every = NewSolver(bed, state, computeEveryChunk: true);
        var saved = NewSolver(bed, state);
        try
        {
            for (var step = 1; step <= Steps; step++)
            {
                var isLoad = step % StepsBetweenSaves == 0;
                if (isLoad)
                {
                    var half = saved.ExportState();
                    saved.Dispose();
                    saved = NewSolver(bed, half);
                }

                var input = NextInput(random, table, step);
                var outflow = Step(active, step, input);
                Step(every, step, input);
                Step(saved, step, isLoad ? input with { ChannelEdits = Whole(table) } : input);

                state = active.ExportState();
                ChannelTestSolver.AssertSameState(every.ExportState(), state);
                ChannelTestSolver.AssertSameState(state, saved.ExportState());
                expectedTotal += input.Deposits.Sum(deposit => (long)deposit.Units) - outflow;
                Assert.Equal(expectedTotal, Total(state));
                Assert.All(Enumerable.Range(0, Shape.CellCount), i => Assert.True(state.WaterAt(new(i)) >= 0));
            }
        }
        finally
        {
            saved.Dispose();
        }
    }

    // It falls towards the outlets, on the last row, with bumps of up to 10 cm.
    private static Elevation[] Bed(Random random) =>
        WaterTestValley.Bed(Shape, (_, z) => 12 - (z * 0.03) + (random.Next(1_000) * 0.0001));

    private static WaterState Wet(Random random)
    {
        var state = new WaterState(Shape);
        for (var i = 0; i < Shape.CellCount; i++)
        {
            state.SetWater(new CellIndex(i), random.Next(FilmUnits));
        }

        for (var i = 0; i < WetSpots; i++)
        {
            state.SetWater(new CellIndex(random.Next(Shape.CellCount)), random.Next(1, 4_000));
        }

        return state;
    }

    // One face in six at the start; later, a few that appear, change, shut or go, and a little water here and there.
    private static WaterStepInput NextInput(Random random, SortedDictionary<int, ChannelFace> table, int step)
    {
        if (step % StepsBetweenInputs != 1)
        {
            return new WaterStepInput { Outlets = Outlets };
        }

        var count = step == 1 ? Shape.FaceCount / 6 : Edits;
        var edits = new SortedDictionary<int, ChannelEdit>();
        for (var i = 0; i < count; i++)
        {
            var face = random.Next(Shape.FaceCount);
            if (table.ContainsKey(face) && random.Next(2) == 0)
            {
                table.Remove(face);
                edits[face] = ChannelEdit.Removal(new FaceIndex(face));
            }
            else
            {
                table[face] = RandomChannel(random);
                edits[face] = new ChannelEdit(new FaceIndex(face), table[face]);
            }
        }

        var deposits = Enumerable.Range(0, 4).Select(_ => random.Next(Shape.CellCount)).Distinct().Order()
            .Select(cell => new WaterDeposit(new CellIndex(cell), random.Next(1, 200)));

        return new WaterStepInput
        {
            ChannelEdits = [.. edits.Values],
            Deposits = [.. deposits],
            Outlets = Outlets,
        };
    }

    private static ChannelFace RandomChannel(Random random) => new(
        (ushort)(random.Next(2) == 0 ? 50 : 100),
        random.Next(1_000, 5_000),
        (ushort)random.Next(141, 284),
        (ushort)(random.Next(6) == 0 ? 0 : 1_000),
        random.Next(8) == 0);

    private static ChannelEdit[] Whole(SortedDictionary<int, ChannelFace> table) =>
        [.. table.Select(row => new ChannelEdit(new FaceIndex(row.Key), row.Value))];

    private static long Step(CpuWaterSolver solver, long step, WaterStepInput input)
    {
        solver.BeginStep(step, input, Substeps);
        solver.Advance(Substeps);

        return solver.WaitSummary(step).OutflowUnits;
    }

    private static CpuWaterSolver NewSolver(Elevation[] bed, WaterState state, bool computeEveryChunk = false)
    {
        var solver = new CpuWaterSolver(Shape, bed, Parameters, WaterTestValley.Runner)
        {
            ComputeEveryChunk = computeEveryChunk,
        };
        solver.Load(state);

        return solver;
    }

    private static long Total(WaterState state) =>
        Enumerable.Range(0, Shape.CellCount).Sum(i => (long)state.WaterAt(new CellIndex(i)));
}
