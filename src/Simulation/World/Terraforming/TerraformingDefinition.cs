using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a retaining wall of one material costs and holds (terraforming, F3 and F5).</summary>
/// <param name="ResourceId">The resource the wall is built of.</param>
/// <param name="WorkPerM2H">Hours of work per square metre of face.</param>
/// <param name="DemolitionWorkPerM2H">Hours of work to demolish a square metre of face.</param>
/// <param name="MaxWallHeightM">Tallest wall the material holds.</param>
/// <param name="MaterialPerM2M3">Cubic metres of material per square metre of face.</param>
public sealed record WallMaterialParameters(
    string ResourceId, Ratio WorkPerM2H, Ratio DemolitionWorkPerM2H, double MaxWallHeightM, Ratio MaterialPerM2M3);

/// <summary>The parameters of terraforming ("Parameters" of its specification).</summary>
/// <remarks>The batter angles are not here: each substrate has its own.</remarks>
public sealed record TerraformingParameters : IContentRecord
{
    /// <summary>Side of a segment, a whole number of terrain cells.</summary>
    public required double SegmentSizeM { get; init; }

    public required double TopLayerThicknessM { get; init; }

    public required Ratio ExcavationWorkPerM3H { get; init; }

    public required Ratio FillWorkPerM3H { get; init; }

    public required Ratio OutcropRockWorkFactor { get; init; }

    public required Ratio MassiveRockWorkFactor { get; init; }

    public required Ratio RockWorkIncreasePerM { get; init; }

    /// <summary>In ordinal order of their resource ids.</summary>
    public required IReadOnlyList<WallMaterialParameters> WallMaterials { get; init; }

    public required double MaxBatterWidthM { get; init; }

    public required Volume StockpileCapacity { get; init; }

    public required Duration StockpilePreparation { get; init; }

    public required double UnderwaterHysteresisM { get; init; }

    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}
