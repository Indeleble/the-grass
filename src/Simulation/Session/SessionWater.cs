using System;
using System.Collections.Generic;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>Makes the solver of the water on the bed of the terrain (ADR-0001 "Interfaces"; ADR-0029 D7).</summary>
/// <param name="shape">The grid of the terrain.</param>
/// <param name="bed">The effective bed of every cell when the game is mounted.</param>
/// <param name="parameters">Those of data/ and the clock.</param>
public delegate IWaterSolver WaterSolverFactory(
    GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters);

/// <summary>The water of a game, as the root mounts it (story montaje-018).</summary>
internal static class SessionWater
{
    /// <summary>The CPU twin, the solver of a game unless the host gives another.</summary>
    public static IWaterSolver CpuSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
        throw new NotImplementedException();
}
