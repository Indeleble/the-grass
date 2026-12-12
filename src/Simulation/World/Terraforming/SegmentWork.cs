using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What there is to do in one segment (the terms of F3).</summary>
public sealed record SegmentQuantities
{
    public Volume SoilCut { get; init; }

    /// <summary>The sum of <see cref="RockWork.Of"/> over the rock the segment cuts.</summary>
    public ExactWork RockCut { get; init; }

    public Volume Fill { get; init; }

    public IReadOnlyList<WallFace> WallsBuilt { get; init; } = [];

    public IReadOnlyList<WallFace> WallsDemolished { get; init; } = [];

    public int PlantCount { get; init; }
}

/// <summary>The work of a segment (terraforming, F3). Carrying the earth is not part of it.</summary>
public static class SegmentWork
{
    // Hours per square metre times square centimetres gives milliseconds by 3 600 000 / 10 000.
    private const int MsPerHourCm2 = 360;

    /// <param name="plantRemovalWork">The work of removing one plant, a parameter that gathering owns.</param>
    public static Duration Of(
        TerraformingParameters parameters, SegmentQuantities quantities, Duration plantRemovalWork)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(quantities);

        var total = quantities.RockCut
            + Earth(quantities.SoilCut, parameters.ExcavationWorkPerM3H)
            + Earth(quantities.Fill, parameters.FillWorkPerM3H);
        total = quantities.WallsBuilt.Aggregate(
            total, (sum, face) => sum + Face(face, Material(parameters, face).WorkPerM2H));
        total = quantities.WallsDemolished.Aggregate(
            total, (sum, face) => sum + Face(face, Material(parameters, face).DemolitionWorkPerM2H));
        total += new ExactWork((Int128)quantities.PlantCount * plantRemovalWork.Milliseconds, 1);

        return total.ToDuration();
    }

    private static ExactWork Earth(Volume volume, Ratio hoursPerM3) => new(
        (Int128)volume.CubicCentimetres * hoursPerM3.Numerator * RockWork.MsPerHourCm3Numerator,
        (Int128)hoursPerM3.Denominator * RockWork.MsPerHourCm3Denominator);

    private static ExactWork Face(WallFace face, Ratio hoursPerM2) =>
        new((Int128)face.AreaCm2 * hoursPerM2.Numerator * MsPerHourCm2, hoursPerM2.Denominator);

    private static WallMaterialParameters Material(TerraformingParameters parameters, WallFace face) =>
        parameters.WallMaterials.First(wall => wall.ResourceId == face.ResourceId);
}
