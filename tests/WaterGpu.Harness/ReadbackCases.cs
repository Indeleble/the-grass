using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The reads of the GPU solver (hydrology 029c): the summary of each step, what its sources served, the sheet,
/// the reads that arrive late, the state that turns invalid, and the measures. The summary is compared with the
/// public summarizer of the twin over the exported state of the same step, never with the dynamics of the twin.
/// </summary>
internal static class ReadbackCases
{
    private const int Steps = 12;
    private const int StepsOfTheSlope = 160;
    private const int ReadDelaySteps = 8;
    private const int FramesForARead = 30;
    private const int MeasuredSteps = 2;
    internal const int MapSideCells = 2_000;
    internal const int MapChunkSide = 16;
    private const double ReservoirMetres = 30;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["summary-equals-twin"] = SummaryEqualsTwin,
        ["summary-served"] = SummaryServed,
        ["summary-films"] = SummaryFilms,
        ["sheet"] = Sheet,
        ["sheet-reads"] = SheetReads,
        ["late-readback"] = LateReadback,
        ["invalid-nan"] = () => Invalid(NotFinite, "not finite", stepFirst: false),
        ["invalid-negative"] = () => Invalid(Negative, "negative", stepFirst: true),
        ["invalid-overflow"] = InvalidOverflow,
        ["invalid-surface"] = () => Invalid(BeyondInt32, "bed plus water", stepFirst: false),
        ["measure-films"] = () => Measure("films after a storm", FilmsEverywhere),
        ["measure-reservoir"] = () => Measure("reservoir of 30 m", Reservoir),
        ["measure-export"] = MeasureExport,
        ["save-gpu-load-cpu"] = SaveGpuLoadCpu,
    };

    // CA-HID029c-1: every chunk of the summary, field by field, is the twin's summary of the exported state; the
    // even steps arrive by TryTakeSummary as frames go by, the odd ones by WaitSummary. A bed edited in a step
    // counts in that step.
    private static string? SummaryEqualsTwin()
    {
        var valley = CoreValley.DamBreak();
        var bed = BedUnits(valley.Bed);
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        for (var step = 1; step <= Steps; step++)
        {
            var edit = new BedElevationEdit(valley.Cell(step, 20), new Elevation(step * 1_000));
            bed[edit.Cell.Value] = edit.Bed.Units * WaterKernelCoefficients.UnitsPerElevationUnit;
            Run(gpu, step, new WaterStepInput { ElevationEdits = [edit] }, valley.SubstepsAfter(valley.Start));
            var summary = step % 2 == 0 ? Arrived(gpu, step) : gpu.WaitSummary(step);
            if (summary is null)
            {
                return $"the summary of step {step} did not arrive in {FramesForARead} frames";
            }

            var difference = SummaryDifference(summary, WaterChunkSummarizer.Summarize(gpu.ExportState(), bed), step);
            if (difference is not null)
            {
                return difference;
            }
        }

        return null;
    }

    // CA-HID029c-2: what the sources served, the river that came in and what left, as the blocking reads of 029d
    // and 029b give them.
    private static string? SummaryServed()
    {
        var valley = CoreValley.DrainingSlope();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        for (var step = 1; step <= Steps; step++)
        {
            var input = new WaterStepInput
            {
                Withdrawals = [new WaterWithdrawal(valley.Cell(3, 3), 0, 1, 150 * step)],
                Transfers = [new WaterTransfer(valley.Cell(5, 5), valley.Cell(20, 20), 0, 1, 90 * step)],
                RiverInflows = [new WaterDeposit(valley.Cell(0, 10), 7_000)],
                Outlets = CoreValley.EastColumn(valley.Shape),
            };
            Run(gpu, step, input, 4);
            var summary = gpu.WaitSummary(step);
            var served = gpu.ReadServed();
            var outflow = gpu.ReadOutflow();
            if (!summary.ServedWithdrawals.SequenceEqual(served.Withdrawals)
                || !summary.ServedTransfers.SequenceEqual(served.Transfers))
            {
                return $"step {step}: served {string.Join(",", summary.ServedWithdrawals)} / "
                    + $"{string.Join(",", summary.ServedTransfers)}, read {string.Join(",", served.Withdrawals)} / "
                    + $"{string.Join(",", served.Transfers)}";
            }

            if (summary.RiverInflowUnits != 7_000 || summary.OutflowUnits != outflow)
            {
                return $"step {step}: river {summary.RiverInflowUnits} (7000), outflow {summary.OutflowUnits} ({outflow})";
            }
        }

        return null;
    }

    // CA-HID029c-3: a chunk left out with films reads as the twin keeps it.
    private static string? SummaryFilms()
    {
        var valley = CoreValley.DrainingSlope();
        var bed = BedUnits(valley.Bed);
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var input = new WaterStepInput { Outlets = CoreValley.EastColumn(valley.Shape) };
        var leftOutWithFilms = false;
        for (var step = 1; step <= StepsOfTheSlope; step++)
        {
            Run(gpu, step, input, 4);
            var summary = gpu.WaitSummary(step);
            var difference = SummaryDifference(summary, WaterChunkSummarizer.Summarize(gpu.ExportState(), bed), step);
            if (difference is not null)
            {
                return difference;
            }

            var active = gpu.ActiveChunkList();
            leftOutWithFilms |= Enumerable.Range(0, summary.ChunkCount)
                .Any(chunk => !active.Contains(chunk) && summary.At(new TerrainChunk(chunk)).WetCells > 0);
        }

        return leftOutWithFilms ? null : "no chunk was left out with films: the case proves nothing";
    }

    // CA-HID029c-4: the sheet asked for before its step and after it, by TryTakeSheet and by WaitSheet; one not
    // asked for is refused.
    private static string? Sheet()
    {
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var substeps = valley.SubstepsAfter(valley.Start);

        gpu.RequestSheet(1);
        Run(gpu, 1, new WaterStepInput(), substeps);
        var before = SheetDifference(gpu.WaitSheet(1), gpu.ExportState(), 1);

        Run(gpu, 2, new WaterStepInput(), substeps);
        gpu.RequestSheet(2);
        WaterSheet? arrived = null;
        Pump(() => gpu.TryTakeSheet(out arrived));
        var after = arrived is null
            ? $"the sheet of step 2 did not arrive in {FramesForARead} frames"
            : SheetDifference(arrived, gpu.ExportState(), 2);

        Run(gpu, 3, new WaterStepInput(), substeps);
        var notAsked = Throws<InvalidOperationException>(() => gpu.WaitSheet(3))
            ? null
            : "a sheet that was not asked for was handed over";

        return before ?? after ?? notAsked;
    }

    // CA-H052: the sheet on its own, over the buffers of a state: the step that has ended is handed over at once, the
    // one still running only when it ends, and none after starting over.
    private static string? SheetReads()
    {
        var valley = CoreValley.DamBreak();
        var shape = valley.Shape;
        var device = RenderingServer.GetRenderingDevice();
        using var buffers = new GpuWaterBuffers(device, shape, new int[shape.CellCount]);
        var water = CoreValley.Water(valley.Start);
        buffers.Upload(water, new uint[shape.FaceCount], new int[shape.FaceCount]);
        using var sheets = new GpuWaterSheetReads(device, buffers, shape.CellCount);

        sheets.Request(1, finishedStep: 1);
        var ended = sheets.Wait(1);
        if (ended.Step != 1 || !ended.Water.Span.SequenceEqual(water))
        {
            return "the sheet of the ended step is not the water of its buffer";
        }

        sheets.Request(2, finishedStep: 1);
        if (sheets.TryTake(out _) || !Throws<InvalidOperationException>(() => sheets.Wait(2)))
        {
            return "the sheet of a step still running was handed over";
        }

        sheets.StepFinished(2);
        WaterSheet? arrived = null;
        Pump(() => sheets.TryTake(out arrived));
        if (arrived is not { Step: 2 })
        {
            return "the sheet of step 2 did not arrive when it ended";
        }

        sheets.Request(3, finishedStep: 3);
        sheets.Request(4, finishedStep: null);
        if (!Throws<InvalidOperationException>(() => sheets.Wait(4)))
        {
            return "a sheet asked for half way through a step was handed over";
        }

        sheets.Clear();
        sheets.StepFinished(4);

        return !sheets.TryTake(out _)
            && Throws<InvalidOperationException>(() => sheets.Wait(3))
            && Throws<InvalidOperationException>(() => sheets.Wait(4))
                ? null
                : "a sheet or a request survived starting over";
    }

    // CA-HID029c-5 [PREGUNTA: aplicada la recomendada: the hash is the simulation's (029f); here, reads taken
    // R steps late give the same summaries, sheet and state as reads taken at once].
    private static string? LateReadback()
    {
        var valley = CoreValley.DamBreak();
        using var prompt = valley.NewGpu();
        using var late = valley.NewGpu();
        prompt.Load(valley.Start);
        late.Load(valley.Start);
        var substeps = valley.SubstepsAfter(valley.Start);
        var promptSummaries = new List<WaterChunkSummary>();
        var lateSummaries = new List<WaterChunkSummary>();
        prompt.RequestSheet(1);
        late.RequestSheet(1);
        var promptSheet = default(WaterSheet);
        for (var step = 1; step <= Steps; step++)
        {
            Run(prompt, step, new WaterStepInput(), substeps);
            Run(late, step, new WaterStepInput(), substeps);
            promptSummaries.Add(prompt.WaitSummary(step));
            promptSheet ??= prompt.WaitSheet(1);
            if (step > ReadDelaySteps)
            {
                lateSummaries.Add(late.WaitSummary(step - ReadDelaySteps));
            }
        }

        var lateSheet = late.WaitSheet(1);
        for (var step = Steps - ReadDelaySteps + 1; step <= Steps; step++)
        {
            lateSummaries.Add(late.WaitSummary(step));
        }

        var summaries = Enumerable.Range(0, Steps)
            .Select(i => SummaryDifference(lateSummaries[i], Chunks(promptSummaries[i]), i + 1))
            .FirstOrDefault(difference => difference is not null);

        return summaries
            ?? (promptSheet!.Water.Span.SequenceEqual(lateSheet.Water.Span) ? null : "the late sheet differs")
            ?? HarnessCases.Difference(prompt.ExportState(), late.ExportState(), "read late");
    }

    // CA-HID029c-6: a NaN or a negative water loaded straight into the buffer makes the summary of the step
    // invalid, and the solver with it until a valid Load. [PREGUNTA: aplicada la recomendada: the core caps every
    // flow with min and max, which drop a NaN, so a loaded NaN never reaches the end of a step; its case summarizes
    // the loaded state without a step.]
    private static string? Invalid(Action<int[], uint[]> spoil, string count, bool stepFirst)
    {
        var valley = CoreValley.DamBreak();
        var water = new int[valley.Shape.CellCount];
        var flowBits = new uint[valley.Shape.FaceCount];
        var remainders = new int[valley.Shape.FaceCount];
        valley.Start.CopyTo(water, flowBits, remainders);
        spoil(water, flowBits);
        using var gpu = valley.NewGpu();
        gpu.LoadUnchecked(water, flowBits, remainders);
        if (stepFirst)
        {
            Run(gpu, 1, new WaterStepInput(), 1);
        }
        else
        {
            gpu.SummarizeLoaded(1);
        }

        return InvalidUntilLoad(gpu, valley, 1, count);
    }

    // CA-HID029c-6: the overflow that the sources of 029d flag.
    private static string? InvalidOverflow()
    {
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        Run(gpu, 1, new WaterStepInput { Deposits = [new WaterDeposit(valley.Cell(2, 2), int.MaxValue)] }, 1);

        return InvalidUntilLoad(gpu, valley, 1, "overflow");
    }

    // CA-HID029c-7: ms per step on a map of 4 km, summary included.
    private static string? Measure(string what, Func<GridShape, (Elevation[] Bed, WaterState Start)> map)
    {
        var shape = new GridShape(MapSideCells, MapSideCells, MapChunkSide);
        var (bed, start) = map(shape);
        using var gpu = new GpuWaterSolver(shape, bed, CoreValley.TwinParameters);
        gpu.Load(start);
        var substeps = new CoreValley(shape, bed, start, CoreValley.TwinParameters).SubstepsAfter(start);
        var clock = Stopwatch.StartNew();
        for (var step = 1; step <= MeasuredSteps; step++)
        {
            Run(gpu, step, new WaterStepInput(), substeps);
            gpu.WaitSummary(step);
        }

        GD.Print($"measure: {what}, {MapSideCells} x {MapSideCells} cells, {substeps} substeps: "
            + $"{clock.Elapsed.TotalMilliseconds / MeasuredSteps:F1} ms per step");

        return null;
    }

    // CA-HID029c-7: the real stop of a save, ADR-0012 criterion 7.
    private static string? MeasureExport()
    {
        var shape = new GridShape(MapSideCells, MapSideCells, MapChunkSide);
        var (bed, start) = FilmsEverywhere(shape);
        using var gpu = new GpuWaterSolver(shape, bed, CoreValley.TwinParameters);
        gpu.Load(start);
        var clock = Stopwatch.StartNew();
        var exported = gpu.ExportState();
        GD.Print($"measure: ExportState of {MapSideCells} x {MapSideCells} cells: "
            + $"{clock.Elapsed.TotalMilliseconds:F1} ms");

        return HarnessCases.Difference(start, exported, "exported at 4 km");
    }

    // CA-HID029c-8: saved on the GPU after the steps have left remainders, loaded on the twin, the same.
    private static string? SaveGpuLoadCpu()
    {
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        for (var step = 1; step <= Steps; step++)
        {
            Run(gpu, step, new WaterStepInput(), valley.SubstepsAfter(valley.Start));
            gpu.WaitSummary(step);
        }

        var saved = gpu.ExportState();
        if (CoreValley.Remainders(saved).All(remainder => remainder == 0))
        {
            return "no face kept a remainder: the case proves nothing";
        }

        using var cpu = valley.NewCpu();
        cpu.Load(saved);

        return HarnessCases.Difference(saved, cpu.ExportState(), "saved on the GPU, loaded on the twin");
    }

    internal static string? InvalidUntilLoad(GpuWaterSolver gpu, CoreValley valley, long step, string count)
    {
        string? message = null;
        try
        {
            gpu.WaitSummary(step);
            return "an invalid step gave a summary";
        }
        catch (InvalidOperationException failure)
        {
            message = failure.Message;
        }

        GD.Print($"diagnostic: {message}");
        if (!message.Contains(count, StringComparison.Ordinal) || !message.Contains($"step {step}", StringComparison.Ordinal))
        {
            return $"the diagnostic does not name the {count} count and step {step}: {message}";
        }

        var refused = Throws<InvalidOperationException>(() => gpu.ExportState())
            && Throws<InvalidOperationException>(() => gpu.BeginStep(step + 1, new WaterStepInput(), 1))
            && Throws<InvalidOperationException>(() => gpu.WaitSummary(step));
        if (!refused)
        {
            return "the invalid solver went on";
        }

        gpu.Load(valley.Start);
        Run(gpu, step + 1, new WaterStepInput(), 1);
        gpu.WaitSummary(step + 1);

        return null;
    }

    // A face of a wet cell, and a cell of a dry corner.
    private static void NotFinite(int[] water, uint[] flowBits) =>
        flowBits[2 * 33] = BitConverter.SingleToUInt32Bits(float.NaN);

    private static void Negative(int[] water, uint[] flowBits) => water[900] = -5;

    // The second debt of 029b: the first cell has a bed of metres, so its bed in water units plus this water
    // passes int32.
    private static void BeyondInt32(int[] water, uint[] flowBits) => water[0] = int.MaxValue - 1;

    private static (Elevation[] Bed, WaterState Start) FilmsEverywhere(GridShape shape)
    {
        var bed = new Elevation[shape.CellCount];
        var start = new WaterState(shape);
        var film = new WaterKernelCoefficients(CoreValley.TwinParameters, 1).FilmUnits;
        for (var cell = 0; cell < shape.CellCount; cell++)
        {
            bed[cell] = new Elevation((cell % shape.WidthCells) * 7 % 400);
            start.SetWater(new CellIndex(cell), film);
        }

        return (bed, start);
    }

    internal static (Elevation[] Bed, WaterState Start) Reservoir(GridShape shape)
    {
        var bed = new Elevation[shape.CellCount];
        var start = new WaterState(shape);
        var depth = (int)(ReservoirMetres * CoreValley.UnitsPerMetre);
        for (var cell = 0; cell < shape.CellCount; cell++)
        {
            bed[cell] = new Elevation(0);
            start.SetWater(new CellIndex(cell), depth);
        }

        return (bed, start);
    }

    private static void Run(GpuWaterSolver gpu, long step, WaterStepInput input, int substeps)
    {
        gpu.BeginStep(step, input, substeps);
        gpu.Advance(substeps);
    }

    // The frames go by until the read arrives: the callback of an asynchronous read comes with them.
    private static WaterChunkSummary? Arrived(GpuWaterSolver gpu, long step)
    {
        WaterChunkSummary? summary = null;
        Pump(() => gpu.TryTakeSummary(step, out summary));

        return summary;
    }

    private static void Pump(Func<bool> arrived)
    {
        for (var frame = 0; frame < FramesForARead && !arrived(); frame++)
        {
            RenderingServer.ForceDraw();
        }
    }

    private static long[] BedUnits(Elevation[] bed) =>
        bed.Select(elevation => elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit).ToArray();

    private static string? SummaryDifference(WaterChunkSummary summary, IReadOnlyList<ChunkWater> expected, long step)
    {
        if (summary.Step != step)
        {
            return $"the summary of step {step} says step {summary.Step}";
        }

        for (var chunk = 0; chunk < expected.Count; chunk++)
        {
            var read = summary.At(new TerrainChunk(chunk));
            if (read != expected[chunk])
            {
                return $"step {step}, chunk {chunk}: {read}, the twin {expected[chunk]}";
            }
        }

        return null;
    }

    private static ChunkWater[] Chunks(WaterChunkSummary summary) =>
        Enumerable.Range(0, summary.ChunkCount).Select(chunk => summary.At(new TerrainChunk(chunk))).ToArray();

    private static string? SheetDifference(WaterSheet sheet, WaterState state, long step) =>
        sheet.Step != step ? $"the sheet of step {step} says step {sheet.Step}"
        : sheet.Water.Span.SequenceEqual(CoreValley.Water(state)) ? null
        : $"the sheet of step {step} is not the water of the state";

    internal static bool Throws<T>(Action run)
        where T : Exception
    {
        try
        {
            run();
            return false;
        }
        catch (T)
        {
            return true;
        }
    }
}
