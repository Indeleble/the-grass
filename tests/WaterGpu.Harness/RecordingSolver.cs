using System.Collections.Generic;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu.Harness;

/// <summary>A solver that notes what the simulation asks of it: the state it loads and the substeps of each step.
/// </summary>
internal sealed class RecordingSolver(IWaterSolver solver) : IWaterSolver
{
    public WaterState? Loaded { get; private set; }

    public List<int> Substeps { get; } = [];

    public void Load(WaterState state)
    {
        Loaded = state;
        solver.Load(state);
    }

    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        Substeps.Add(substeps);
        solver.BeginStep(worldStep, input, substeps);
    }

    public int Advance(int maxSubsteps) => solver.Advance(maxSubsteps);

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
        solver.TryTakeSummary(worldStep, out summary);

    public WaterChunkSummary WaitSummary(long worldStep) => solver.WaitSummary(worldStep);

    public void RequestSheet(long worldStep) => solver.RequestSheet(worldStep);

    public bool TryTakeSheet(out WaterSheet sheet) => solver.TryTakeSheet(out sheet);

    public WaterSheet WaitSheet(long worldStep) => solver.WaitSheet(worldStep);

    public WaterState ExportState() => solver.ExportState();

    public void Dispose() => solver.Dispose();
}
