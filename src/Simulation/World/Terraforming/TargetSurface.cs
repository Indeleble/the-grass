using System;
using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A cell of the drawn area and the level the order asks for.</summary>
public readonly record struct TargetCell(CellIndex Cell, Elevation Target);

/// <summary>The levels an order leaves, over its area and its batters.</summary>
/// <param name="Cells">The area and the batter cells, in ascending order of cell.</param>
public sealed record TargetSurface(IReadOnlyList<PlannedCell> Cells, Footprint Footprint)
{
    /// <param name="substrates">The catalogue, in the order the substrate numbers of the grid point into.
    /// </param>
    /// <param name="area">The cells of the drawn area, each once, in any order.</param>
    public static TargetSurface Of(
        ITerrainReader terrain,
        IReadOnlyList<Substrate> substrates,
        double maxBatterWidthM,
        ReadOnlySpan<TargetCell> area) => throw new NotImplementedException();
}
