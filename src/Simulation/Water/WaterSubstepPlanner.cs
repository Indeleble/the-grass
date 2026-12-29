using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// How many substeps a world step takes (agua-nucleo §4). It depends only on the summary of the step R steps
/// back and on the parameters, never on the clock or on when a readback arrived (ADR-0001 D5).
/// </summary>
public static class WaterSubstepPlanner
{
    private const double MetresPerTenthOfMillimetre = 0.0001;

    private const double MetresPerMillimetre = 0.001;

    public static int Plan(
        WaterChunkSummary laggedSummary, WaterSolverParameters parameters, int shortestChannelFaceCm = 0)
    {
        ArgumentNullException.ThrowIfNull(laggedSummary);
        ArgumentNullException.ThrowIfNull(parameters);

        var deepest = DeepestSheetMetres(laggedSummary);
        if (deepest <= 0)
        {
            return parameters.MinSubsteps;
        }

        var courant = SurfaceFlux.ToDouble(parameters.CflAlpha) * SurfaceFlux.ToDouble(parameters.CflSurfaceFactor);
        var cellSide = GridResolve.CellSizeMm * MetresPerMillimetre;
        var substepSeconds = courant * cellSide / DetMath.Sqrt(SurfaceFlux.Gravity * deepest);
        var needed = DetMath.ToInt64Checked(Math.Ceiling(parameters.StepSeconds / substepSeconds));

        return Math.Max(checked((int)needed), parameters.MinSubsteps);
    }

    private static double DeepestSheetMetres(WaterChunkSummary summary)
    {
        var deepest = 0;
        for (var i = 0; i < summary.ChunkCount; i++)
        {
            deepest = Math.Max(deepest, summary.At(new TerrainChunk(i)).MaxDepthTenthsOfMillimetre);
        }

        return deepest * MetresPerTenthOfMillimetre;
    }
}
