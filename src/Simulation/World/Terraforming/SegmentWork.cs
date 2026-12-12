using System;
using System.Collections.Generic;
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
    /// <param name="plantRemovalWork">The work of removing one plant, a parameter that gathering owns.</param>
    public static Duration Of(
        TerraformingParameters parameters, SegmentQuantities quantities, Duration plantRemovalWork) =>
        throw new NotImplementedException();
}
