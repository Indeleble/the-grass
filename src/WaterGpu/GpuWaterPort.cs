using System;
using TheGrass.Simulation.Session;

namespace TheGrass.WaterGpu;

/// <summary>
/// The GPU water as the host gives it to a game, through the port of the twin (hydrology 029e). Without a GPU that
/// can compute it, the game computes the water with the twin and says why (D71, D80).
/// </summary>
public sealed class GpuWaterPort : IDisposable
{
    public GpuWaterPort(GpuRenderThread thread) => Thread = thread;

    /// <summary>Why the water of the game is computed on the processor; null while it is on the GPU.</summary>
    public string? Warning { get; private set; }

    private GpuRenderThread Thread { get; }

    /// <returns>The ports with the GPU solver; the one they had is what a game falls back on.</returns>
    public SessionPorts Into(SessionPorts ports) => throw new NotImplementedException();

    /// <summary>Releases, on the render thread, the GPU solvers it made.</summary>
    public void Dispose() => throw new NotImplementedException();
}
