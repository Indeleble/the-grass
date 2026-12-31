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

    /// <summary>Depth of water below which the works go on; with the hysteresis on top, the one that stops them.</summary>
    /// <remarks>Not the depth water is seen at, which hydrology owns.</remarks>
    public required double UnderwaterMinDepthM { get; init; }

    public required double UnderwaterHysteresisM { get; init; }

    /// <summary>Work to remove one plant. Roads, mining and gathering share it.</summary>
    public required Duration PlantRemoval { get; init; }

    /// <summary>Deepest stack of fills the column of a chunk publishes.</summary>
    public required int ColumnFillsDepthMax { get; init; }

    /// <summary>Chunks of margin around a plan that the tool region covers.</summary>
    public required int ToolRegionMarginChunks { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteDouble(SegmentSizeM);
        writer.WriteDouble(TopLayerThicknessM);
        Write(writer, ExcavationWorkPerM3H);
        Write(writer, FillWorkPerM3H);
        Write(writer, OutcropRockWorkFactor);
        Write(writer, MassiveRockWorkFactor);
        Write(writer, RockWorkIncreasePerM);
        writer.WriteInteger(WallMaterials.Count);
        foreach (var wall in WallMaterials)
        {
            Write(writer, wall);
        }

        writer.WriteDouble(MaxBatterWidthM);
        writer.WriteInteger(StockpileCapacity.CubicCentimetres);
        writer.WriteInteger(StockpilePreparation.Milliseconds);
        writer.WriteDouble(UnderwaterMinDepthM);
        writer.WriteDouble(UnderwaterHysteresisM);
        writer.WriteInteger(PlantRemoval.Milliseconds);
        writer.WriteInteger(ColumnFillsDepthMax);
        writer.WriteInteger(ToolRegionMarginChunks);
    }

    private static void Write(ContentHashWriter writer, WallMaterialParameters wall)
    {
        writer.WriteText(wall.ResourceId);
        Write(writer, wall.WorkPerM2H);
        Write(writer, wall.DemolitionWorkPerM2H);
        writer.WriteDouble(wall.MaxWallHeightM);
        Write(writer, wall.MaterialPerM2M3);
    }

    private static void Write(ContentHashWriter writer, Ratio ratio)
    {
        writer.WriteInteger(ratio.Numerator);
        writer.WriteInteger(ratio.Denominator);
    }
}
