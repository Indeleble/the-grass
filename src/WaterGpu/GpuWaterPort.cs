#pragma warning disable CA1822, CS9113 // Stubs of the red phase.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The GPU water as the host gives it to a game, through the port of the twin (hydrology 029e). Without a GPU that
/// can compute it, the game computes the water with the solver its ports had, the twin, and says why (D71, D80).
/// </summary>
public sealed class GpuWaterPort(GpuRenderThread thread, bool splitsSteps = false) : IDisposable
{
    private readonly List<IWaterSolver> _made = [];

    // Kept once released: their reads in flight are still owed callbacks.
    private readonly List<GpuWaterSolver> _gpus = [];
    private readonly object _gate = new();

    // Made once, so that a refresh on the render thread allocates nothing per frame.
    private Func<bool>? _refresh;

    /// <summary>Why the water of the game is computed on the processor; null while it is on the GPU.</summary>
    public string? Warning { get; private set; }

    /// <summary>
    /// The GPU solver for a new game (D91): without a GPU that can compute the water, the twin a game has by
    /// default.
    /// </summary>
    public WaterSolverFactory Solver => Into(new SessionPorts()).WaterSolver;

    /// <summary>The calls the engine still owes to the GPU water: reads in flight and work queued on the render
    /// thread.</summary>
    public int OwedCalls
    {
        get
        {
            lock (_gate)
            {
                return thread.Owed + _gpus.Sum(gpu => gpu.ReadsOwed);
            }
        }
    }

    /// <summary>The texture of the water surface of the game (render 024); null without GPU water or once released.
    /// </summary>
    public WaterSurfaceTexture? Surface => Latest()?.Surface?.Texture;

    /// <summary>Paints the water into its surface on the render thread, if it changed since the last call; once per
    /// frame.</summary>
    /// <returns>Whether it painted.</returns>
    /// <exception cref="OperationCanceledException">Called off the render thread once it was closed.</exception>
    public bool RefreshSurface() => thread.Run(_refresh ??= RefreshLatest);

    /// <summary>For the harness only: the cost of a substep, instead of the measured one.</summary>
    internal double? SubstepCostMs { get; set; }

    /// <summary>Runs the substeps of the queued steps that fit in the budget of a frame.</summary>
    /// <returns>The substeps run.</returns>
    public int Pump(double budgetMs) => 0;

    /// <summary>One frame of the pump over a solver, with a known cost of a substep.</summary>
    internal static int PumpFrame(RenderThreadWaterSolver solver, double budgetMs, double substepCostMs) => 0;

    /// <summary>
    /// Lets frames go by, on the main thread, until the engine has made every call it owes (TD-514): one made after
    /// the engine has shut .NET down ends the process with an access violation. Call it after releasing the water.
    /// </summary>
    /// <returns>False if some call was still owed after <paramref name="maxFrames"/> frames.</returns>
    public bool SettleOwedCalls(int maxFrames)
    {
        // The sync runs the work queued on the render thread; the draw brings the reads of the device.
        for (var frame = 0; frame < maxFrames && OwedCalls > 0; frame++)
        {
            RenderingServer.ForceSync();
            RenderingServer.ForceDraw(swapBuffers: false);
        }

        return OwedCalls == 0;
    }

    /// <returns>The ports with the GPU solver; the one they had is what a game falls back on.</returns>
    public SessionPorts Into(SessionPorts ports)
    {
        ArgumentNullException.ThrowIfNull(ports);
        var fallback = ports.WaterSolver;

        return ports with { WaterSolver = (shape, bed, parameters) => Make(shape, bed, parameters, fallback) };
    }

    /// <summary>Releases, on the render thread, the GPU solvers it made. Call it before closing the thread.
    /// </summary>
    public void Dispose()
    {
        lock (_gate)
        {
            foreach (var solver in _made)
            {
                solver.Dispose();
            }

            _made.Clear();
        }
    }

    // On the render thread: the solver is released there too, so it cannot go while it paints.
    private bool RefreshLatest() => Latest()?.Surface?.Refresh() ?? false;

    // A game has one water at a time: that of the last game made, until it is released.
    private GpuWaterSolver? Latest()
    {
        lock (_gate)
        {
            return _gpus.Count > 0 ? _gpus[^1] : null;
        }
    }

    private IWaterSolver Make(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters, WaterSolverFactory fallback)
    {
        try
        {
            var gpu = thread.Run(() => new GpuWaterSolver(shape, bed, parameters));
            var solver = new RenderThreadWaterSolver(thread, gpu, splitsSteps);
            lock (_gate)
            {
                _made.Add(solver);
                _gpus.Add(gpu);
            }

            return solver;
        }
        catch (NotSupportedException noCompute)
        {
            Warning = noCompute.Message;
            return fallback(shape, bed, parameters);
        }
    }
}
