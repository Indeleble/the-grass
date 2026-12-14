using System;
using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// What the soil core reads of one cell (ADR-0013 D9), in units f of 0.1 L / 65,536 (D3). The capacities are
/// per natural day.
/// </summary>
public readonly record struct SoilCellLayers(
    uint MaxWater, uint FieldWater, uint InfiltrationPerDay, uint PercolationPerDay, uint LateralPerDay)
{
    /// <summary>The moisture at field capacity, as a fraction of the retention in Q16.</summary>
    public int FieldMoistureQ16 => throw new NotImplementedException();
}

/// <summary>The layers of every cell, derived from its column of strata (hydrology rule 7, F2 and F3).</summary>
public sealed class SoilLayers
{
    /// <param name="terrain">The grid the columns are read from.</param>
    /// <param name="substrates">The catalogue in the order of the substrate bytes of the terrain.</param>
    /// <param name="activeLayerThicknessM">"espesor_capa_m" of terraforming.</param>
    public SoilLayers(ITerrainReader terrain, IReadOnlyList<Substrate> substrates, double activeLayerThicknessM) =>
        throw new NotImplementedException();

    public SoilCellLayers At(CellIndex cell) => throw new NotImplementedException();

    /// <summary>Derives again the chunks whose columns have changed since they were last derived.</summary>
    /// <returns>Those chunks, ascending.</returns>
    public IReadOnlyList<TerrainChunk> Refresh() => throw new NotImplementedException();
}
