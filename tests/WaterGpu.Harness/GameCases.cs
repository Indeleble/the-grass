using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The GPU solver as a game holds it (hydrology 029e): made through the port of the twin and called from a thread
/// that is not the render thread, as the simulation thread calls it. The harness runs these cases on a worker while
/// the frames go by.
/// </summary>
internal static class GameCases
{
    private const int Steps = 6;
    private const int MeasuredSteps = 2;

    public static IReadOnlyDictionary<string, Func<string?>> Threaded { get; } = new Dictionary<string, Func<string?>>
    {
        ["render-thread"] = RenderThread,
        ["game-ports"] = GamePorts,
        ["invalid-in-game"] = InvalidInGame,
        ["no-compute-game"] = NoComputeGame,
        ["measure-step"] = MeasureStep,
    };

    // CA-HID029e-2 (M1): every call of a step, the making and the release included, runs on the render thread.
    private static string? RenderThread()
    {
        var thread = new GpuRenderThread();
        var calls = new ConcurrentQueue<(int Thread, bool OnRenderThread)>();
        thread.Observer = () => calls.Enqueue((System.Environment.CurrentManagedThreadId,
            RenderingServer.IsOnRenderThread()));
        var valley = CoreValley.DamBreak();
        using (var port = new GpuWaterPort(thread))
        {
            var solver = Solver(port, valley);
            solver.Load(valley.Start);
            solver.RequestSheet(1);
            solver.BeginStep(1, new WaterStepInput(), valley.SubstepsAfter(valley.Start));
            solver.Advance(int.MaxValue);
            solver.WaitSummary(1);
            solver.TryTakeSummary(1, out _);
            solver.WaitSheet(1);
            solver.TryTakeSheet(out _);
            solver.ExportState();
        }

        const int Expected = 11;
        var caller = System.Environment.CurrentManagedThreadId;
        return calls.Count != Expected ? $"{calls.Count} calls went through the render thread, expected {Expected}"
            : calls.Any(call => !call.OnRenderThread || call.Thread == caller)
                ? "a call ran off the render thread"
                : null;
    }

    // CA-HID029e-1: the port of the game makes the GPU solver; every other port stays as it was.
    private static string? GamePorts()
    {
        var thread = new GpuRenderThread();
        using var port = new GpuWaterPort(thread);
        var ports = new SessionPorts();
        var gpuPorts = port.Into(ports);
        var valley = CoreValley.DamBreak();
        using var solver = gpuPorts.WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
        solver.Load(valley.Start);
        solver.BeginStep(1, new WaterStepInput(), valley.SubstepsAfter(valley.Start));
        solver.Advance(int.MaxValue);

        return solver is not RenderThreadWaterSolver ? $"the port made a {solver.GetType().Name}"
            : port.Warning is not null ? $"a warning with compute: {port.Warning}"
            : gpuPorts with { WaterSolver = ports.WaterSolver } != ports ? "another port changed"
            : solver.WaitSummary(1).Step != 1 ? "the summary is of another step"
            : null;
    }

    // CA-HID029e-3 (D42): an invalid state reaches the simulation thread as the exception of the solver, and a Load
    // brings the solver back.
    private static string? InvalidInGame()
    {
        var thread = new GpuRenderThread();
        using var port = new GpuWaterPort(thread);
        var valley = CoreValley.DamBreak();
        var solver = Solver(port, valley);
        solver.Load(valley.Start);
        solver.BeginStep(1, new WaterStepInput { Deposits = [new WaterDeposit(valley.Cell(2, 2), int.MaxValue)] }, 1);
        solver.Advance(1);
        try
        {
            solver.WaitSummary(1);
            return "an invalid step gave a summary";
        }
        catch (InvalidOperationException failure)
        {
            GD.Print($"diagnostic: {failure.Message}");
        }

        solver.Load(valley.Start);
        solver.BeginStep(2, new WaterStepInput(), 1);
        solver.Advance(1);

        return solver.WaitSummary(2).Step == 2 ? null : "the loaded solver did not step";
    }

    // CA-HID029e-4 (D71, D80): run with '--rendering-method gl_compatibility'. The game gets the twin and the reason.
    private static string? NoComputeGame()
    {
        if (RenderingServer.GetRenderingDevice() is not null)
        {
            return "this renderer has compute: run the case with --rendering-method gl_compatibility";
        }

        var thread = new GpuRenderThread();
        using var port = new GpuWaterPort(thread);
        var valley = CoreValley.DamBreak();
        IWaterSolver? fallback = null;
        var ports = port.Into(new SessionPorts
        {
            WaterSolver = (shape, bed, parameters) => fallback = valley.NewCpu(),
        });
        using var solver = ports.WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
        GD.Print($"warning: {port.Warning}");

        return !ReferenceEquals(solver, fallback) ? "the game did not fall back on the solver it had"
            : port.Warning?.Contains("compute", StringComparison.Ordinal) != true
                ? "the warning does not say that compute is missing"
                : null;
    }

    // CA-HID029e-5: ms per step through the render thread, on the valley of the cases and on the reservoir of 4 km
    // of 029c, and how many render-thread calls and frames a step takes.
    private static string? MeasureStep()
    {
        var valley = CoreValley.DamBreak();
        Measure("dam break, 32 x 32 cells", valley.Shape, valley.Bed, valley.Start, Steps);
        var shape = new GridShape(ReadbackCases.MapSideCells, ReadbackCases.MapSideCells, ReadbackCases.MapChunkSide);
        var (bed, start) = ReadbackCases.Reservoir(shape);
        Measure("reservoir of 30 m, 4 km", shape, bed, start, MeasuredSteps);

        return null;
    }

    private static void Measure(string what, GridShape shape, Elevation[] bed, WaterState start, int steps)
    {
        var thread = new GpuRenderThread();
        var calls = 0;
        thread.Observer = () => calls++;
        using var port = new GpuWaterPort(thread);
        using var solver = port.Into(new SessionPorts()).WaterSolver(shape, bed, CoreValley.TwinParameters);
        solver.Load(start);
        var substeps = new CoreValley(shape, bed, start, CoreValley.TwinParameters).SubstepsAfter(start);
        calls = 0;
        var frames = Engine.GetFramesDrawn();
        var clock = Stopwatch.StartNew();
        for (var step = 1; step <= steps; step++)
        {
            solver.BeginStep(step, new WaterStepInput(), substeps);
            solver.Advance(substeps);
            solver.WaitSummary(step);
        }

        GD.Print($"measure: {what}, {substeps} substeps, through the render thread: "
            + $"{clock.Elapsed.TotalMilliseconds / steps:F1} ms per step, {(double)calls / steps:F1} calls and "
            + $"{(double)(Engine.GetFramesDrawn() - frames) / steps:F1} frames per step");
    }

    private static IWaterSolver Solver(GpuWaterPort port, CoreValley valley) =>
        port.Into(new SessionPorts()).WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
}
