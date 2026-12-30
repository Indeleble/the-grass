using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// How many substeps a world step takes (agua-nucleo §4; ADR-0020 D4). It depends only on the summary of the step
/// R steps back, on the parameters and on the table of channel faces of the step, never on the clock or on when a
/// readback arrived (ADR-0001 D5).
/// </summary>
public static class WaterSubstepPlanner
{
    private const double MetresPerTenthOfMillimetre = 0.0001;

    private const double MetresPerMillimetre = 0.001;

    private const double MetresPerCentimetre = 0.01;

    /// <param name="laggedSummary">The summary of R steps back.</param>
    /// <param name="parameters">The solver parameters.</param>
    /// <param name="shortestChannelFaceCm">The length of the shortest face with channel; 0 without channels.</param>
    /// <param name="newDitch">The depths that the faces of ditch still missing from the summary can reach (ADR-0020,
    /// note of 2026-12-30); all 0 without any.</param>
    public static int Plan(
        WaterChunkSummary laggedSummary, WaterSolverParameters parameters, int shortestChannelFaceCm = 0,
        NewDitchDepth newDitch = default)
    {
        ArgumentNullException.ThrowIfNull(laggedSummary);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(shortestChannelFaceCm);

        var alpha = SurfaceFlux.ToDouble(parameters.CflAlpha);
        var overCells = Substeps(
            parameters.StepSeconds,
            alpha * SurfaceFlux.ToDouble(parameters.CflSurfaceFactor),
            GridResolve.CellSizeMm * MetresPerMillimetre,
            Deepest(laggedSummary, chunk => chunk.MaxDepthTenthsOfMillimetre));

        // With its own factor, not that of the surface: the margin for the speed of the water, which the wave speed
        // leaves out (obras hidráulicas 010, decision of 2026-12-29).
        var alongChannels = shortestChannelFaceCm == 0
            ? 0
            : Substeps(
                parameters.StepSeconds,
                alpha * SurfaceFlux.ToDouble(parameters.CflChannelFactor),
                shortestChannelFaceCm * MetresPerCentimetre,
                Math.Max(
                    Deepest(laggedSummary, chunk => chunk.MaxChannelDepthTenthsOfMillimetre),
                    Of(newDitch, laggedSummary)));

        return Math.Max(Math.Max(overCells, alongChannels), parameters.MinSubsteps);
    }

    // A new face can let water into a ditch dug before, and the hollow of a mouth is counted by the summary as part of
    // the ditch, with the water it holds: no more than the deepest water on the map, so that an open end over a
    // dry ravine does not count its whole drop.
    private static double Of(NewDitchDepth newDitch, WaterChunkSummary summary) =>
        Math.Max(
            newDitch.DepthUnits * MetresPerTenthOfMillimetre,
            Math.Min(
                newDitch.HollowUnits * MetresPerTenthOfMillimetre,
                Deepest(summary, chunk => chunk.MaxDepthTenthsOfMillimetre)));

    // A wave must not cross more than the given share of a face in a substep; 0 with no water.
    private static int Substeps(int stepSeconds, double courant, double faceMetres, double depthMetres)
    {
        if (depthMetres <= 0)
        {
            return 0;
        }

        var substepSeconds = courant * faceMetres / DetMath.Sqrt(SurfaceFlux.Gravity * depthMetres);

        return checked((int)DetMath.ToInt64Checked(Math.Ceiling(stepSeconds / substepSeconds)));
    }

    private static double Deepest(WaterChunkSummary summary, Func<ChunkWater, int> depth)
    {
        var deepest = 0;
        for (var i = 0; i < summary.ChunkCount; i++)
        {
            deepest = Math.Max(deepest, depth(summary.At(new TerrainChunk(i))));
        }

        return deepest * MetresPerTenthOfMillimetre;
    }
}
