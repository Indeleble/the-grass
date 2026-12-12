using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

public sealed class CpuWaterSolver : IWaterSolver
{
    public CpuWaterSolver(GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters)
    {
    }

    public void Load(WaterState state) => throw new NotImplementedException();

    public void BeginStep(long worldStep, WaterStepInput input, int substeps) => throw new NotImplementedException();

    public int Advance(int maxSubsteps) => throw new NotImplementedException();

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) => throw new NotImplementedException();

    public WaterChunkSummary WaitSummary(long worldStep) => throw new NotImplementedException();

    public void RequestSheet(long worldStep) => throw new NotImplementedException();

    public bool TryTakeSheet(out WaterSheet sheet) => throw new NotImplementedException();

    public WaterState ExportState() => throw new NotImplementedException();

    public void Dispose()
    {
    }
}
