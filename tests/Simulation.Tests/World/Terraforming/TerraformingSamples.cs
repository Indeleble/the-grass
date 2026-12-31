using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The values the examples of the specification are written with.
internal static class TerraformingSamples
{
    public static TerraformingParameters Parameters { get; } = new()
    {
        SegmentSizeM = 4,
        TopLayerThicknessM = 1,
        ExcavationWorkPerM3H = new Ratio(2, 1),
        FillWorkPerM3H = new Ratio(1, 1),
        OutcropRockWorkFactor = new Ratio(6, 1),
        MassiveRockWorkFactor = new Ratio(12, 1),
        RockWorkIncreasePerM = new Ratio(1, 10),
        WallMaterials =
        [
            new WallMaterialParameters("stone", new Ratio(4, 1), new Ratio(2, 1), 3, new Ratio(1, 2)),
            new WallMaterialParameters("wood", new Ratio(2, 1), new Ratio(1, 1), 1.5, new Ratio(1, 10)),
        ],
        MaxBatterWidthM = 50,
        StockpileCapacity = new Volume(2_000_000_000),
        StockpilePreparation = new Duration(28_800_000),
        UnderwaterMinDepthM = 0.05,
        UnderwaterHysteresisM = 0.02,
        PlantRemoval = new Duration(3_600_000),
        // The values of the base game (data/world/terraforming/terraforming.jsonc).
        ColumnFillsDepthMax = 8,
        ToolRegionMarginChunks = 1,
    };

    public static WallMaterialParameters Wall(string id) =>
        Parameters.WallMaterials.Single(wall => wall.ResourceId == id);
}

/// <summary>The grid as stockpiles see it on a load: it only notes which cells they close again.</summary>
internal sealed class RecordedClosures : ILoadedWalkingClosures
{
    public List<CellIndex> Closed { get; } = [];

    public void CloseToWalkingOnLoad(ReadOnlySpan<CellIndex> cells) => Closed.AddRange(cells);
}
