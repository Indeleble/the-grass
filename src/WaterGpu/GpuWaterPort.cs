using System;
using System.Collections.Generic;
using System.Globalization;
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
/// <param name="splitsSteps">Whether the substeps of a step are spread over frames (hydrology 046b): whoever asks for
/// it has to call <see cref="Pump"/> once per frame, or no step would ever run.</param>
public sealed class GpuWaterPort(GpuRenderThread thread, bool splitsSteps = false) : IDisposable
{
    private readonly List<IWaterSolver> _made = [];

    // Kept once released: their reads in flight are still owed callbacks.
    private readonly List<GpuWaterSolver> _gpus = [];
    private readonly object _gate = new();

    // Made once, so that a refresh on the render thread allocates nothing per frame.
    private Func<bool>? _refresh;
    private Func<int>? _pump;

    private readonly SubstepCost _cost = new();
    private double _budgetMs;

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

    /// <summary>
    /// Runs the substeps of the queued steps that fit in the budget of a frame, by their cost as the GPU measured it
    /// in earlier ones, and at least one if there is any; once per frame (hydrology 046b). The budget and the cost
    /// decide only in which frame a substep runs.
    /// </summary>
    /// <returns>The substeps run.</returns>
    /// <exception cref="OperationCanceledException">Called off the render thread once it was closed.</exception>
    public int Pump(double budgetMs)
    {
        _budgetMs = budgetMs;

        return thread.Run(_pump ??= PumpLatest);
    }

    /// <summary>One frame of the pump over a solver, with a known cost of a substep.</summary>
    internal static int PumpFrame(RenderThreadWaterSolver solver, double budgetMs, double substepCostMs)
    {
        var ran = 0;
        var leftMs = budgetMs;
        while (solver.HasWork)
        {
            var fits = leftMs / substepCostMs;
            var most = fits >= 1 ? (int)Math.Min(fits, int.MaxValue) : 0;
            if (most == 0 && ran > 0)
            {
                break;
            }

            var done = solver.RunHead(Math.Max(most, 1));
            if (done == 0)
            {
                break;
            }

            ran += done;
            leftMs -= done * substepCostMs;
        }

        return ran;
    }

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

    // On the render thread.
    private int PumpLatest()
    {
        if (LatestSolver() is not { } solver)
        {
            return 0;
        }

        if (SubstepCostMs is { } injected)
        {
            return PumpFrame(solver, _budgetMs, injected);
        }

        var device = RenderingServer.GetRenderingDevice();
        var substepMs = _cost.Of(solver, device);
        if (!solver.HasWork)
        {
            return 0;
        }

        SubstepCost.Begin(device);
        var ran = PumpFrame(solver, _budgetMs, substepMs);
        SubstepCost.End(device, ran);

        return ran;
    }

    // That of the last game made with GPU water, until it is released.
    private RenderThreadWaterSolver? LatestSolver()
    {
        lock (_gate)
        {
            return _made.Count > 0 ? _made[^1] as RenderThreadWaterSolver : null;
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

    // The cost of a substep, measured by the GPU around what a frame pumps: the sources of a step and its summary
    // are in it, so it errs on the dear side. The marks of a frame come back some frames later.
    private sealed class SubstepCost
    {
        private const string BeginMark = "the_grass.water.pump.begin";
        private const string EndMark = "the_grass.water.pump.end:";
        private const double NanosecondsPerMillisecond = 1_000_000;

        // Technical value: how much of a cheaper sample is taken. A dearer one is taken whole.
        private const double ShareOfACheaperSample = 0.25;

        private RenderThreadWaterSolver? _solver;
        private ulong _frame;

        // Unknown until the first sample: a substep a frame.
        private double _ms = double.PositiveInfinity;

        public static void Begin(RenderingDevice device) => device.CaptureTimestamp(BeginMark);

        public static void End(RenderingDevice device, int substeps) =>
            device.CaptureTimestamp(EndMark + substeps.ToString(CultureInfo.InvariantCulture));

        /// <summary>The milliseconds a substep of this solver takes.</summary>
        public double Of(RenderThreadWaterSolver solver, RenderingDevice device)
        {
            if (!ReferenceEquals(solver, _solver))
            {
                (_solver, _ms) = (solver, double.PositiveInfinity);
            }

            var frame = device.GetCapturedTimestampsFrame();
            if (frame != _frame)
            {
                _frame = frame;
                Read(device);
            }

            return _ms;
        }

        private void Read(RenderingDevice device)
        {
            ulong? begun = null;
            for (uint i = 0; i < device.GetCapturedTimestampsCount(); i++)
            {
                var name = device.GetCapturedTimestampName(i);
                if (name == BeginMark)
                {
                    begun = device.GetCapturedTimestampGpuTime(i);
                }
                else if (begun is { } begin && name.StartsWith(EndMark, StringComparison.Ordinal))
                {
                    var substeps = int.Parse(name.AsSpan(EndMark.Length), CultureInfo.InvariantCulture);
                    Take((device.GetCapturedTimestampGpuTime(i) - begin) / NanosecondsPerMillisecond, substeps);
                    begun = null;
                }
            }
        }

        private void Take(double ms, int substeps)
        {
            if (substeps == 0 || ms <= 0)
            {
                return;
            }

            var sample = ms / substeps;
            _ms = sample >= _ms || double.IsPositiveInfinity(_ms)
                ? sample
                : _ms + ((sample - _ms) * ShareOfACheaperSample);
        }
    }
}
