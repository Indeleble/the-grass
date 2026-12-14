using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The cases of the core of a GPU step that need no tolerance (hydrology 029b): determinism, save and load, the
/// activation of the chunks and the films. Every comparison is bit for bit.
/// </summary>
internal static class ActivationCases
{
    private const int StepsOfTheDam = 24;
    private const int StepsOfTheSlope = 400;
    private const int StepsBeforeTheSave = 20;
    private const int StepsAfterTheSave = 20;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["hash-repeat"] = HashRepeat,
        ["hash-split-step"] = HashSplitStep,
        ["save-load-continue"] = SaveLoadContinue,
        ["activation-p1"] = ActivationP1,
        ["activation-p5"] = ActivationP5,
        ["activation-reach"] = ActivationReach,
        ["films-off"] = () => FilmsStayStill(CoreValley.TwinParameters),
        ["outlet-film"] = OutletFilm,
        ["activation-period"] = ActivationPeriod,
        ["mid-step"] = MidStep,
    };

    private static WaterStepInput Calm(long step) => new();

    private static WaterStepInput Draining(CoreValley valley) => new() { Outlets = CoreValley.EastColumn(valley.Shape) };

    // CA-HID029b-2: two runs of the same steps give the same state after every step.
    private static string? HashRepeat()
    {
        var valley = CoreValley.DamBreak();
        using var first = valley.NewGpu();
        using var second = valley.NewGpu();

        return SameSteps(valley, first, second, StepsOfTheDam, Calm, (gpu, substeps) => gpu.Advance(substeps));
    }

    // CA-HID029b-2: a step run one substep at a time gives the same state as run whole.
    private static string? HashSplitStep()
    {
        var valley = CoreValley.DamBreak();
        using var whole = valley.NewGpu();
        using var split = valley.NewGpu();
        int OneByOne(GpuWaterSolver gpu, int substeps)
        {
            var left = substeps;
            while (left > 0)
            {
                var now = gpu.Advance(1);
                if (now != left - 1)
                {
                    throw new InvalidOperationException($"Advance(1) left {now} substeps; {left - 1} were expected.");
                }

                left = now;
            }

            return left;
        }

        return SameSteps(valley, whole, split, StepsOfTheDam, Calm, (gpu, substeps) =>
            gpu == whole ? gpu.Advance(substeps) : OneByOne(gpu, substeps));
    }

    // CA-HID029b-3 and 6: saved half way, loaded in a new solver and continued, it is the run that never stopped;
    // what the GPU exports loads in the twin and comes back the same.
    private static string? SaveLoadContinue()
    {
        var valley = CoreValley.DamBreak();
        using var whole = valley.NewGpu();
        using var first = valley.NewGpu();
        whole.Load(valley.Start);
        first.Load(valley.Start);
        var substeps = valley.SubstepsAfter(valley.Start);
        for (var step = 1; step <= StepsBeforeTheSave; step++)
        {
            foreach (var gpu in new[] { whole, first })
            {
                gpu.BeginStep(step, new WaterStepInput(), substeps);
                gpu.Advance(substeps);
            }

            substeps = valley.SubstepsAfter(whole.ExportState());
        }

        var saved = first.ExportState();
        using var twin = valley.NewCpu();
        twin.Load(saved);
        var crossed = HarnessCases.Difference(saved, twin.ExportState(), "exported by the GPU mid-run, loaded on the twin");
        if (crossed is not null)
        {
            return crossed;
        }

        using var resumed = valley.NewGpu();
        resumed.Load(saved);

        return SameSteps(valley, whole, resumed, StepsAfterTheSave, Calm, (gpu, n) => gpu.Advance(n), loaded: true,
            firstStep: StepsBeforeTheSave + 1);
    }

    // CA-HID029b-9 and CA-HID044-6 with P1: computing every chunk and computing the active ones give the same
    // state, up to a period as long as the side of a chunk.
    private static string? ActivationP1() =>
        EveryChunkAgainstActive(CoreValley.DamBreak(), StepsOfTheDam, Calm, 1)
        ?? EveryChunkAgainstActive(CoreValley.DamBreak(), StepsOfTheDam, Calm, 4)
        ?? EveryChunkAgainstActive(CoreValley.DamBreak(), StepsOfTheDam, Calm, CoreValley.ChunkSide);

    // CA-HID029b-9 with P5: a slope that drains and leaves films.
    private static string? ActivationP5()
    {
        var valley = CoreValley.DrainingSlope();

        return EveryChunkAgainstActive(valley, StepsOfTheSlope, _ => Draining(valley), 4);
    }

    // CA-HID044-8: one wet cell in each place of a chunk with neighbours on every side, and two cells each near
    // one side, make the GPU choose the chunks the twin chooses, with periods of 1 and 4.
    private static string? ActivationReach()
    {
        foreach (var period in new[] { 1, 4 })
        {
            var valley = CoreValley.Of((_, _) => 1, (_, _) => 0,
                CoreValley.TwinParameters with { ActivationPeriodSubsteps = period });
            using var cpu = valley.NewCpu();
            using var gpu = valley.NewGpu();
            const int side = CoreValley.ChunkSide;
            CellIndex InTheMiddle(int x, int z) => valley.Cell(side + x, side + z);
            var wetSets = Enumerable.Range(0, side * side)
                .Select(place => new[] { InTheMiddle(place % side, place / side) })
                .Append([InTheMiddle(0, side / 2), InTheMiddle(side / 2, 0)]);
            foreach (var wet in wetSets)
            {
                var failure = SameChunks(valley, cpu, gpu, wet, $"period {period}, wet {string.Join(" and ", wet)}");
                if (failure is not null)
                {
                    return failure;
                }
            }
        }

        return null;
    }

    private static string? SameChunks(
        CoreValley valley, CpuWaterSolver cpu, GpuWaterSolver gpu, CellIndex[] wet, string label)
    {
        var start = new WaterState(valley.Shape);
        foreach (var cell in wet)
        {
            start.SetWater(cell, CoreValley.UnitsPerMetre / 100);
        }

        foreach (IWaterSolver solver in new IWaterSolver[] { cpu, gpu })
        {
            solver.Load(start);
            solver.BeginStep(1, new WaterStepInput(), 1);
            solver.Advance(1);
        }

        var (expected, actual) = (cpu.ActiveChunkList(), gpu.ActiveChunkList());

        return expected.SequenceEqual(actual) ? null
            : $"{label}: the GPU chose {string.Join(",", actual)}; the twin {string.Join(",", expected)}";
    }

    // CA-HID029b-10: a chunk with films only is not computed; it keeps its water, and its flows and remainders
    // go to zero in both copies (a second step of one substep reads the other copy). The twin does the same.
    internal static string? FilmsStayStill(WaterSolverParameters parameters)
    {
        var valley = CoreValley.Of((_, _) => 1, (_, _) => 0, parameters);
        var start = FilmsWithOldFlows(valley);
        using var gpu = valley.NewGpu();
        using var cpu = valley.NewCpu();
        gpu.Load(start);
        cpu.Load(start);
        for (var step = 1; step <= 2; step++)
        {
            gpu.BeginStep(step, new WaterStepInput(), 1);
            gpu.Advance(1);
            cpu.BeginStep(step, new WaterStepInput(), 1);
            cpu.Advance(1);
            var exported = gpu.ExportState();
            var failure = HarnessCases.Difference(cpu.ExportState(), exported, $"films, step {step}")
                ?? (CoreValley.Water(exported).SequenceEqual(CoreValley.Water(start)) ? null
                    : $"step {step}: the films moved")
                ?? (CoreValley.FacesOf(exported, Enumerable.Range(0, valley.Shape.CellCount))
                    .All(face => face == (0u, 0)) ? null : $"step {step}: a still face kept its flow or remainder")
                ?? (gpu.ActiveChunkList().Length == 0 ? null : $"step {step}: a chunk of films is active");
            if (failure is not null)
            {
                return failure;
            }
        }

        return null;
    }

    // CA-HID029b-8 (CA-HID040-7): a film on an outlet, in a chunk that would be still without it, leaves once; the
    // outflow and the state are those of the twin, and with an odd number of substeps the other copy is dry too.
    private static string? OutletFilm()
    {
        var valley = CoreValley.Of((_, _) => 1, (_, _) => 0, CoreValley.TwinParameters with { ActivationPeriodSubsteps = 2 });
        var outlet = valley.Cell(5, 5);
        var start = new WaterState(valley.Shape);
        start.SetWater(outlet, valley.FilmUnits - 1);
        using var cpu = valley.NewCpu();
        cpu.Load(start);
        foreach (var every in new[] { false, true })
        {
            using var gpu = valley.NewGpu(every);
            gpu.Load(start);
            var failure = OutletFilmStep(cpu, gpu, valley, 1, new WaterStepInput { Outlets = [outlet] }, 5, every)
                ?? OutletFilmStep(cpu, gpu, valley, 2, new WaterStepInput(), 3, every);
            if (failure is not null)
            {
                return failure;
            }

            cpu.Load(start);
        }

        return null;
    }

    private static string? OutletFilmStep(
        CpuWaterSolver cpu, GpuWaterSolver gpu, CoreValley valley, long step, WaterStepInput input, int substeps,
        bool every)
    {
        cpu.BeginStep(step, input, substeps);
        cpu.Advance(substeps);
        var expected = cpu.WaitSummary(step).OutflowUnits;
        gpu.BeginStep(step, input, substeps);
        gpu.Advance(substeps);
        var outflow = gpu.ReadOutflow();
        var label = every ? "every chunk" : "active chunks";

        return outflow != expected ? $"{label}, step {step}: {outflow} units left; the twin {expected}"
            : HarnessCases.Difference(cpu.ExportState(), gpu.ExportState(), $"{label}, step {step}");
    }

    // Rule 6 of the activation: a period longer than the side of a chunk is rejected as by the twin.
    private static string? ActivationPeriod()
    {
        var valley = CoreValley.Of((_, _) => 1, (_, _) => 0,
            CoreValley.TwinParameters with { ActivationPeriodSubsteps = CoreValley.ChunkSide + 1 });
        var cpu = Rejection(() => valley.NewCpu().Dispose());
        var gpu = Rejection(() => valley.NewGpu().Dispose());

        return cpu == typeof(ArgumentException) && gpu == cpu ? null
            : $"a period beyond the chunk: the GPU throws {gpu?.Name ?? "nothing"}, the twin {cpu?.Name ?? "nothing"}";
    }

    // As the twin: a step cannot begin, nor the state be exported, while substeps are pending.
    private static string? MidStep()
    {
        var valley = CoreValley.DamBreak();
        using var cpu = valley.NewCpu();
        using var gpu = valley.NewGpu();
        foreach (IWaterSolver solver in new IWaterSolver[] { cpu, gpu })
        {
            solver.Load(valley.Start);
            solver.BeginStep(1, new WaterStepInput(), 3);
            solver.Advance(1);
        }

        var begin = (Rejection(() => cpu.BeginStep(2, new WaterStepInput(), 1)),
            Rejection(() => gpu.BeginStep(2, new WaterStepInput(), 1)));
        var export = (Rejection(() => cpu.ExportState()), Rejection(() => gpu.ExportState()));

        return begin.Item1 != typeof(InvalidOperationException) || begin.Item2 != begin.Item1
                ? $"a step begun mid-step: the GPU throws {begin.Item2?.Name ?? "nothing"}"
            : export.Item1 != typeof(InvalidOperationException) || export.Item2 != export.Item1
                ? $"an export mid-step: the GPU throws {export.Item2?.Name ?? "nothing"}"
            : null;
    }

    private static string? EveryChunkAgainstActive(
        CoreValley valley, int steps, Func<long, WaterStepInput> inputOf, int period)
    {
        valley = valley with { Parameters = valley.Parameters with { ActivationPeriodSubsteps = period } };
        using var every = valley.NewGpu(computeEveryChunk: true);
        using var active = valley.NewGpu();
        var stillSeen = false;
        var failure = SameSteps(valley, every, active, steps, inputOf, (gpu, substeps) =>
        {
            var left = gpu.Advance(substeps);
            stillSeen |= gpu == active && gpu.ActiveChunkList().Length < valley.Shape.ChunkCount;
            return left;
        });

        return failure ?? (stillSeen ? null : $"period {period}: every chunk was always active: the case proves nothing");
    }

    // The same steps on two GPU solvers; after each, the states and the outflows have to be the same.
    private static string? SameSteps(
        CoreValley valley, GpuWaterSolver expected, GpuWaterSolver actual, int steps,
        Func<long, WaterStepInput> inputOf, Func<GpuWaterSolver, int, int> advance, bool loaded = false,
        int firstStep = 1)
    {
        if (!loaded)
        {
            expected.Load(valley.Start);
            actual.Load(valley.Start);
        }

        var substeps = valley.SubstepsAfter(expected.ExportState());
        for (var step = firstStep; step < firstStep + steps; step++)
        {
            foreach (var gpu in new[] { expected, actual })
            {
                gpu.BeginStep(step, inputOf(step), substeps);
                advance(gpu, substeps);
            }

            var state = expected.ExportState();
            var failure = HarnessCases.Difference(state, actual.ExportState(), $"step {step}")
                ?? (expected.ReadOutflow() == actual.ReadOutflow() ? null : $"step {step}: the outflows differ");
            if (failure is not null)
            {
                return failure;
            }

            substeps = valley.SubstepsAfter(state);
        }

        return null;
    }

    // Films on the chunk of the north-west corner, with flows and remainders left from a step that moved water.
    private static WaterState FilmsWithOldFlows(CoreValley valley)
    {
        var water = new int[valley.Shape.CellCount];
        var flows = new uint[valley.Shape.FaceCount];
        var remainders = new int[valley.Shape.FaceCount];
        for (var z = 0; z < CoreValley.ChunkSide; z++)
        {
            for (var x = 0; x < CoreValley.ChunkSide; x++)
            {
                var cell = valley.Cell(x, z).Value;
                water[cell] = valley.FilmUnits - ((x + z) % 2);
                flows[cell * 2] = BitConverter.SingleToUInt32Bits(0.001f * (x + 1));
                remainders[(cell * 2) + 1] = (z + 1) * 1_000;
            }
        }

        var state = new WaterState(valley.Shape);
        state.LoadFrom(water, flows, remainders);

        return state;
    }

    private static Type? Rejection(Action run)
    {
        try
        {
            run();
            return null;
        }
        catch (Exception failure) when (failure is ArgumentException or InvalidOperationException)
        {
            return failure.GetType();
        }
    }
}
