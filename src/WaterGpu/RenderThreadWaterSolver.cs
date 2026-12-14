using System;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu;

/// <summary>The GPU solver as a game holds it: every call runs on the render thread (hydrology 029e, M1).</summary>
internal sealed class RenderThreadWaterSolver : IWaterSolver
{
    public RenderThreadWaterSolver(GpuRenderThread thread, GpuWaterSolver gpu)
    {
        Thread = thread;
        Gpu = gpu;
    }

    private GpuRenderThread Thread { get; }

    private GpuWaterSolver Gpu { get; }

    public void Load(WaterState state) => throw new NotImplementedException();

    public void BeginStep(long worldStep, WaterStepInput input, int substeps) =>
        throw new NotImplementedException();

    public int Advance(int maxSubsteps) => throw new NotImplementedException();

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
        throw new NotImplementedException();

    public WaterChunkSummary WaitSummary(long worldStep) => throw new NotImplementedException();

    public void RequestSheet(long worldStep) => throw new NotImplementedException();

    public bool TryTakeSheet(out WaterSheet sheet) => throw new NotImplementedException();

    public WaterSheet WaitSheet(long worldStep) => throw new NotImplementedException();

    public WaterState ExportState() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
