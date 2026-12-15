using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The GPU water as the host gives it to a game, through the port of the twin (hydrology 029e). Without a GPU that
/// can compute it, the game computes the water with the solver its ports had, the twin, and says why (D71, D80).
/// </summary>
public sealed class GpuWaterPort(GpuRenderThread thread) : IDisposable
{
    private readonly List<IWaterSolver> _made = [];
    private readonly object _gate = new();

    /// <summary>Why the water of the game is computed on the processor; null while it is on the GPU.</summary>
    public string? Warning { get; private set; }

    /// <summary>
    /// The GPU solver for a new game (D91): without a GPU that can compute the water, the twin a game has by
    /// default.
    /// </summary>
    public WaterSolverFactory Solver => Into(new SessionPorts()).WaterSolver;

    /// <summary>The calls the engine still owes to the GPU water: reads in flight and work queued on the render
    /// thread.</summary>
    public int OwedCalls => throw new NotImplementedException();

    /// <summary>Lets frames go by, on the main thread, until the engine has made every call it owes.</summary>
    /// <returns>False if some call was still owed after <paramref name="maxFrames"/> frames.</returns>
    public bool SettleOwedCalls(int maxFrames) => throw new NotImplementedException();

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

    private IWaterSolver Make(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters, WaterSolverFactory fallback)
    {
        try
        {
            var solver = new RenderThreadWaterSolver(thread, thread.Run(() => new GpuWaterSolver(shape, bed, parameters)));
            lock (_gate)
            {
                _made.Add(solver);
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
