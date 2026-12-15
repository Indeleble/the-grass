using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The terrain as map generation hands it to the grid: one value per cell, by rows (ADR-0008 D1 and D3).
/// The grid copies every array.
/// </summary>
public sealed record InitialTerrain
{
    public required GridShape Shape { get; init; }

    /// <summary>The text IDs the substrate layers point into.</summary>
    public required IReadOnlyList<string> SubstrateIds { get; init; }

    /// <summary>In units of <see cref="Elevation"/>.</summary>
    public required ReadOnlyMemory<int> Surface { get; init; }

    /// <summary>The fixed reference of F3: derived by generation, so it is never saved.</summary>
    public required ReadOnlyMemory<int> ReferenceSurface { get; init; }

    public required ReadOnlyMemory<byte> TopLayerSubstrate { get; init; }

    public required ReadOnlyMemory<byte> BottomSubstrate { get; init; }

    /// <summary>The top of the bottom layer, in units of <see cref="Elevation"/>.</summary>
    public required ReadOnlyMemory<int> BottomTop { get; init; }

    /// <summary>The bits of <see cref="CellOccupancy"/>.</summary>
    public required ReadOnlyMemory<byte> Occupancy { get; init; }

    /// <summary>The strata the map starts with over the original material, such as the rock of the outcrops.
    /// Cells come in any order; the rows of one cell, from bottom to top.</summary>
    public IReadOnlyList<FillStratumRow> FillStrata { get; init; } = [];

    /// <summary>The cells of the edge where the river comes in, by cell index. Derived by generation, never saved:
    /// it is the water that reads them, not the grid.</summary>
    public IReadOnlyList<CellIndex> RiverInlets { get; init; } = [];

    /// <summary>The cells of the edge where the river leaves, by cell index; on the same terms.</summary>
    public IReadOnlyList<CellIndex> RiverOutlets { get; init; } = [];

    /// <summary>The outcrops in the order of generation. Not read by the grid: terraforming takes them at the
    /// start of the game, and they are never saved.</summary>
    public IReadOnlyList<InitialOutcrop> Outcrops { get; init; } = [];

    /// <summary>The static water map, on the same terms.</summary>
    public InitialStaticWater StaticWater { get; init; } = new();
}
