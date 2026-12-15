using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The surface of the water as the render reads it (render 024): a texture with the level and the depth of every
/// cell, painted from the buffers of the solver on the render thread. The texture is read back here only, to check
/// it.
/// </summary>
internal static class SurfaceCases
{
    // CA-H024-1: the level within 1 mm and the depth within 0.1 mm.
    private const double LevelToleranceMetres = 0.001;
    private const double DepthToleranceMetres = 0.0001;
    private const int ChannelsPerTexel = 2;
    private const int Steps = 3;

    // CA-H024-6: the own cap of the painting within the 4 ms of the water.
    private const double MaxPaintMilliseconds = 1;
    private const int MeasuredFrames = 120;
    private const double NanosecondsPerMillisecond = 1e6;
    private const double BytesPerMegabyte = 1 << 20;
    private const string PaintBegins = "water_surface_begin";
    private const string PaintEnds = "water_surface_end";

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["surface-values"] = SurfaceValues,
        ["surface-mid-step"] = SurfaceMidStep,
        ["surface-read-only"] = SurfaceReadOnly,
        ["surface-idle"] = SurfaceIdle,
        ["surface-released"] = SurfaceReleased,
        ["surface-no-compute"] = SurfaceNoCompute,
    };

    public static IReadOnlyDictionary<string, Func<string?>> Threaded { get; } = new Dictionary<string, Func<string?>>
    {
        ["surface-thread"] = SurfaceThread,
        ["measure-surface"] = MeasureSurface,
    };

    // CA-H024-1: a loaded state and the state after a step, cell by cell.
    private static string? SurfaceValues()
    {
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var bed = BedUnits(valley.Bed);
        if (gpu.Surface is not { } surface)
        {
            return "the solver has no surface";
        }

        if (surface.Texture.WidthCells != valley.Shape.WidthCells
            || surface.Texture.HeightCells != valley.Shape.HeightCells)
        {
            return $"a texture of {surface.Texture.WidthCells} x {surface.Texture.HeightCells} cells";
        }

        var loaded = Painted(surface, bed, CoreValley.Water(gpu.ExportState()), "loaded");
        gpu.BeginStep(1, new WaterStepInput(), valley.SubstepsAfter(valley.Start));
        gpu.Advance(int.MaxValue);

        return loaded ?? Painted(surface, bed, CoreValley.Water(gpu.ExportState()), "after a step");
    }

    // CA-H024-2: after an odd and an even number of substeps, half way through a step whose bed was edited, at its
    // end and after a Load.
    private static string? SurfaceMidStep()
    {
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var bed = BedUnits(valley.Bed);
        var surface = gpu.Surface!;
        surface.Refresh();

        var dry = valley.Cell(5, 20);
        var raised = new Elevation(valley.Bed[dry.Value].Units + 5_000);
        bed[dry.Value] = (int)(raised.Units * WaterKernelCoefficients.UnitsPerElevationUnit);
        var substeps = Math.Max(3, valley.SubstepsAfter(valley.Start));
        gpu.BeginStep(1, new WaterStepInput { ElevationEdits = [new BedElevationEdit(dry, raised)] }, substeps);
        gpu.Advance(1);
        var odd = Painted(surface, bed, gpu.ReadWater(), "after one substep of an edited bed");
        gpu.Advance(1);
        var even = Painted(surface, bed, gpu.ReadWater(), "after two substeps");
        gpu.Advance(int.MaxValue);
        var ended = Painted(surface, bed, CoreValley.Water(gpu.ExportState()), "at the end of the step");

        var other = new WaterState(valley.Shape);
        other.SetWater(valley.Cell(10, 10), CoreValley.UnitsPerMetre);
        gpu.Load(other);

        return odd ?? even ?? ended ?? Painted(surface, bed, CoreValley.Water(other), "after a Load");
    }

    // CA-H024-3: painting between every two substeps changes neither the state nor the summaries, bit for bit.
    private static string? SurfaceReadOnly()
    {
        var valley = CoreValley.DamBreak();
        using var plain = valley.NewGpu();
        using var painted = valley.NewGpu();
        plain.Load(valley.Start);
        painted.Load(valley.Start);
        var substeps = valley.SubstepsAfter(valley.Start);
        for (var step = 1; step <= Steps; step++)
        {
            plain.BeginStep(step, new WaterStepInput(), substeps);
            plain.Advance(int.MaxValue);
            painted.BeginStep(step, new WaterStepInput(), substeps);
            painted.Surface!.Refresh();
            while (painted.Advance(1) > 0)
            {
                painted.Surface!.Refresh();
            }

            if (Differs(plain.WaitSummary(step), painted.WaitSummary(step)) is { } summary)
            {
                return $"step {step}: {summary}";
            }
        }

        return painted.Surface!.Dispatches < Steps * substeps ? $"only {painted.Surface.Dispatches} refreshes painted"
            : !SameState(plain.ExportState(), painted.ExportState()) ? "the exported states differ"
            : null;
    }

    // CA-H024-4: nothing changed, nothing dispatched; several steps, one dispatch.
    private static string? SurfaceIdle()
    {
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var surface = gpu.Surface!;
        var first = surface.Refresh();
        var paused = surface.Dispatches;
        var again = surface.Refresh();
        var substeps = valley.SubstepsAfter(valley.Start);
        for (var step = 1; step <= Steps; step++)
        {
            gpu.BeginStep(step, new WaterStepInput(), substeps);
            gpu.Advance(int.MaxValue);
        }

        var afterSteps = surface.Refresh();

        return !first ? "the first refresh of a loaded state did not paint"
            : again || surface.Dispatches - paused > 1 ? "a refresh without changes dispatched"
            : !afterSteps || surface.Dispatches != paused + 1
                ? $"{Steps} steps in a frame gave {surface.Dispatches - paused} dispatches"
            : null;
    }

    // CA-H024-7: a game discarded and the water released free their textures and leave no call owed.
    private static string? SurfaceReleased()
    {
        var valley = CoreValley.DamBreak();
        var thread = new GpuRenderThread();
        var port = new GpuWaterPort(thread);
        var discarded = port.Into(new SessionPorts()).WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
        discarded.Load(valley.Start);
        port.RefreshSurface();
        var first = port.Surface?.Texture;
        discarded.Dispose();
        var afterDiscard = port.Surface;

        var kept = port.Into(new SessionPorts()).WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
        kept.Load(valley.Start);
        port.RefreshSurface();
        var second = port.Surface?.Texture;
        thread.Close();
        port.Dispose();
        var refreshed = port.RefreshSurface();
        var settled = port.SettleOwedCalls(30);

        return first is not { } discardedTexture || second is not { } keptTexture ? "a game had no surface"
            : Left(afterDiscard, discardedTexture) ? "the discarded game left its surface"
            : discardedTexture == keptTexture ? "the new game kept the texture of the one discarded"
            : Left(port.Surface, keptTexture) ? "the released water left its surface"
            : refreshed ? "the released water painted"
            : !settled ? $"{port.OwedCalls} calls still owed"
            : null;
    }

    private static bool Left(WaterSurfaceTexture? offered, Rid texture) =>
        offered is not null || RenderingServer.GetRenderingDevice().TextureIsValid(texture);

    // CA-H024-8 (D80): run with '--rendering-method gl_compatibility'. The twin computes the water: no surface.
    private static string? SurfaceNoCompute()
    {
        if (RenderingServer.GetRenderingDevice() is not null)
        {
            return "this renderer has compute: run the case with --rendering-method gl_compatibility";
        }

        var valley = CoreValley.DamBreak();
        using var port = new GpuWaterPort(new GpuRenderThread());
        var ports = port.Into(new SessionPorts { WaterSolver = (_, _, _) => valley.NewCpu() });
        using var solver = ports.WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
        solver.Load(valley.Start);

        return port.Surface is not null ? "a surface without compute"
            : port.RefreshSurface() ? "a refresh without compute painted"
            : null;
    }

    // CA-H024-5: from the simulation thread, every call of a refresh runs on the render thread, and none reads.
    private static string? SurfaceThread()
    {
        var thread = new GpuRenderThread();
        var calls = new ConcurrentQueue<bool>();
        thread.Observer = () => calls.Enqueue(RenderingServer.IsOnRenderThread());
        var valley = CoreValley.DamBreak();
        using var port = new GpuWaterPort(thread);
        var solver = port.Into(new SessionPorts()).WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
        solver.Load(valley.Start);
        solver.BeginStep(1, new WaterStepInput(), valley.SubstepsAfter(valley.Start));
        solver.Advance(int.MaxValue);
        var owed = port.OwedCalls;
        calls.Clear();
        var painted = port.RefreshSurface();
        var again = port.RefreshSurface();

        return !painted ? "the refresh did not paint"
            : again ? "a refresh without changes painted"
            : calls.Count != 2 ? $"{calls.Count} calls went through the render thread, expected 2"
            : calls.Any(onRenderThread => !onRenderThread) ? "a call ran off the render thread"
            : port.OwedCalls > owed ? "the refresh asked for a read"
            : null;
    }

    // CA-H024-6: ms of GPU of a refresh on the reservoir of 4 km of 029c, one per frame, and the memory of the
    // texture.
    private static string? MeasureSurface()
    {
        var shape = new GridShape(ReadbackCases.MapSideCells, ReadbackCases.MapSideCells, ReadbackCases.MapChunkSide);
        var (bed, start) = ReadbackCases.Reservoir(shape);
        var thread = new GpuRenderThread();
        var gpu = thread.Run(() => new GpuWaterSolver(shape, bed, CoreValley.TwinParameters));
        var times = new List<double>();
        ulong lastFrame = 0;
        try
        {
            thread.Run(() => gpu.Load(start));
            for (var frame = 0; frame < MeasuredFrames; frame++)
            {
                thread.Run(() =>
                {
                    lastFrame = CollectPaintTimes(times, lastFrame);
                    PaintTimed(gpu.Surface!);
                });
            }
        }
        finally
        {
            thread.Run(gpu.Dispose);
        }

        var sorted = times.Order().ToArray();
        double Percentile(int percent) => sorted.Length == 0 ? double.NaN : sorted[(sorted.Length - 1) * percent / 100];
        var median = Percentile(50);
        var megabytes = (double)shape.CellCount * ChannelsPerTexel * sizeof(float) / BytesPerMegabyte;
        GD.Print($"measure: refresh of the surface, {shape.WidthCells} x {shape.HeightCells} cells: median "
            + $"{median:F3} ms of GPU, p95 {Percentile(95):F3} ms, max {Percentile(100):F3} ms, "
            + $"{sorted.Length} frames; texture {megabytes:F1} MiB");

        return sorted.Length == 0 ? "no time of the GPU was captured"
            : median > MaxPaintMilliseconds ? $"a median of {median:F3} ms is over {MaxPaintMilliseconds} ms"
            : null;
    }

    private static void PaintTimed(GpuWaterSurface surface)
    {
        var device = RenderingServer.GetRenderingDevice();
        surface.MarkChanged();
        device.CaptureTimestamp(PaintBegins);
        surface.Refresh();
        device.CaptureTimestamp(PaintEnds);
    }

    // The timestamps of a frame come back some frames later: each frame is taken once.
    private static ulong CollectPaintTimes(List<double> times, ulong lastFrame)
    {
        var device = RenderingServer.GetRenderingDevice();
        var frame = device.GetCapturedTimestampsFrame();
        if (frame == lastFrame)
        {
            return lastFrame;
        }

        ulong? begin = null;
        for (uint i = 0; i < device.GetCapturedTimestampsCount(); i++)
        {
            var name = device.GetCapturedTimestampName(i);
            var time = device.GetCapturedTimestampGpuTime(i);
            if (name == PaintBegins)
            {
                begin = time;
            }
            else if (name == PaintEnds && begin is { } started)
            {
                times.Add((time - started) / NanosecondsPerMillisecond);
                begin = null;
            }
        }

        return frame;
    }

    private static string? Painted(GpuWaterSurface surface, int[] bed, int[] water, string when)
    {
        surface.Refresh();
        var texels = Texels(surface.Texture.Texture);
        if (texels.Length != water.Length * ChannelsPerTexel)
        {
            return $"{when}: {texels.Length} floats for {water.Length} cells";
        }

        for (var cell = 0; cell < water.Length; cell++)
        {
            var level = ((long)bed[cell] + water[cell]) / (double)CoreValley.UnitsPerMetre;
            var depth = water[cell] / (double)CoreValley.UnitsPerMetre;
            var (paintedLevel, paintedDepth) = (texels[cell * ChannelsPerTexel], texels[(cell * ChannelsPerTexel) + 1]);
            if (Math.Abs(paintedLevel - level) > LevelToleranceMetres
                || Math.Abs(paintedDepth - depth) > DepthToleranceMetres)
            {
                return $"{when}: cell {cell} painted level {paintedLevel} m and depth {paintedDepth} m, expected "
                    + $"{level} m and {depth} m";
            }
        }

        return null;
    }

    private static float[] Texels(Rid texture)
    {
        var bytes = RenderingServer.GetRenderingDevice().TextureGetData(texture, 0);
        var texels = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, texels, 0, Buffer.ByteLength(texels));

        return texels;
    }

    private static int[] BedUnits(Elevation[] bed) =>
        bed.Select(elevation => (int)(elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit)).ToArray();

    private static string? Differs(WaterChunkSummary expected, WaterChunkSummary actual)
    {
        if (expected.ChunkCount != actual.ChunkCount)
        {
            return "the summaries have different chunks";
        }

        var differing = Enumerable.Range(0, expected.ChunkCount)
            .Select(index => new TerrainChunk(index))
            .Where(chunk => expected.At(chunk) != actual.At(chunk))
            .Select(chunk => chunk.Value)
            .ToArray();

        return differing.Length > 0 ? $"the summaries differ at chunks {string.Join(", ", differing)}"
            : expected.OutflowUnits != actual.OutflowUnits ? "the outflows differ"
            : null;
    }

    private static bool SameState(WaterState expected, WaterState actual)
    {
        var (a, b) = (Words(expected), Words(actual));

        return a.Water.SequenceEqual(b.Water) && a.Flows.SequenceEqual(b.Flows)
            && a.Remainders.SequenceEqual(b.Remainders);
    }

    private static (int[] Water, uint[] Flows, int[] Remainders) Words(WaterState state)
    {
        var water = new int[state.Shape.CellCount];
        var flows = new uint[state.Shape.FaceCount];
        var remainders = new int[state.Shape.FaceCount];
        state.CopyTo(water, flows, remainders);

        return (water, flows, remainders);
    }
}
