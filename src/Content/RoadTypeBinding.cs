using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One type of road the player can lay (roads rules 2 and 13).</summary>
public sealed record RoadType : IContentRecord
{
    public required Ratio SurfaceFactor { get; init; }

    public required double MaxSlopeDeg { get; init; }

    public required double MinCurveRadiusM { get; init; }

    public required double MinWidthM { get; init; }

    public required double MaxWidthM { get; init; }

    public required double BuildHoursPerM2 { get; init; }

    public required Ratio InfiltrationFactor { get; init; }

    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

/// <summary>How the catalogue of road types is loaded from data/.</summary>
public static class RoadTypeBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "road_types";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/types.jsonc";

    public static TableBinding Table => throw new NotImplementedException();
}
