using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The cells an order takes up, its area and the batters outside it, and the parts that cannot be
/// built (terraforming, rule 8). Every list is in ascending order of cell.</summary>
/// <param name="Cells">The area of the order and the cells its batters change.</param>
/// <param name="Unlanded">Cells on the edge of the area whose batter does not meet the ground within the
/// maximum width.</param>
/// <param name="TooSteep">Cells of the area under a new surface steeper than its ground holds.</param>
public sealed record Footprint(
    IReadOnlyList<CellIndex> Cells, IReadOnlyList<CellIndex> Unlanded, IReadOnlyList<CellIndex> TooSteep)
{
    public bool IsBuildable => Unlanded.Count == 0 && TooSteep.Count == 0;
}
