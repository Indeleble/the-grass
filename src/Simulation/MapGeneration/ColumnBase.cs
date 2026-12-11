using System.Collections.Generic;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>What the columns of strata are made with, which map generation does not own.</summary>
/// <param name="SubstrateIds">The whole catalogue of substrates; the columns point into it.</param>
/// <param name="TopLayerThicknessM">"espesor_capa_m" of terraforming: vertical, the same over the whole map.</param>
public sealed record StrataParameters(IReadOnlyList<string> SubstrateIds, double TopLayerThicknessM);

/// <summary>
/// The base of the column of every cell (ADR-0008 D3): three arrays by rows, the substrate of the layer, that of
/// the bottom and the top of the bottom, over the reference surface they were laid under. A cell of rock has no
/// layer: its bottom reaches the reference. The rock of an outcrop over its base is not part of it.
/// </summary>
/// <param name="SubstrateIds">The text IDs the substrate arrays point into.</param>
/// <param name="Reference">The surface of the cell, or the base of the rock under an outcrop (units of 0.1 mm).</param>
internal sealed record ColumnBase(
    IReadOnlyList<string> SubstrateIds, byte[] TopLayer, byte[] Bottom, int[] BottomTop, int[] Reference);
