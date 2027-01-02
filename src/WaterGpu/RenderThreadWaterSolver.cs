#pragma warning disable CA1822, CS9113 // Stubs of the red phase.
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu;

/// <summary>
/// The GPU solver as a game holds it: every call runs on the render thread and the simulation thread waits for it
/// (hydrology 029e, M1). Each call allocates its closure: a step makes a handful, against substeps of the GPU.
/// </summary>
internal sealed class RenderThreadWaterSolver(GpuRenderThread thread, IWaterSolver gpu, bool splitsSteps) : IWaterSolver
{
    /// <summary>Whether a step is still queued for the pump.</summary>
    public bool HasWork => false;

    /// <summary>Runs at most <paramref name="maxSubsteps"/> of the oldest step; on the render thread.</summary>
    public int RunHead(int maxSubsteps) => 0;

    public void Load(WaterState state) => thread.Run(() => gpu.Load(state));

    public void BeginStep(long worldStep, WaterStepInput input, int substeps) =>
        thread.Run(() => gpu.BeginStep(worldStep, input, substeps));

    public int Advance(int maxSubsteps) => thread.Run(() => gpu.Advance(maxSubsteps));

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
    {
        var (taken, read) = thread.Run(() => (gpu.TryTakeSummary(worldStep, out var arrived), arrived));
        summary = read;

        return taken;
    }

    public WaterChunkSummary WaitSummary(long worldStep) => thread.Run(() => gpu.WaitSummary(worldStep));

    public void RequestSheet(long worldStep) => thread.Run(() => gpu.RequestSheet(worldStep));

    public bool TryTakeSheet(out WaterSheet sheet)
    {
        var (taken, read) = thread.Run(() => (gpu.TryTakeSheet(out var arrived), arrived));
        sheet = read;

        return taken;
    }

    public WaterSheet WaitSheet(long worldStep) => thread.Run(() => gpu.WaitSheet(worldStep));

    public WaterState ExportState() => thread.Run(gpu.ExportState);

    public void Dispose() => thread.Run(gpu.Dispose);
}
