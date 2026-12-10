using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Whether a substrate is soil or rock. Its name never says it: a mod may add any of the two.</summary>
public enum SubstrateType
{
    Soil,
    Rock,
}

/// <summary>
/// One substrate of the catalogue: its type (rule 6 of the map generation specification) and the hydraulic
/// properties that the soil and the water read.
/// </summary>
public sealed record Substrate : IContentRecord
{
    public required SubstrateType Type { get; init; }

    public required Ratio InfiltrationMmPerDay { get; init; }

    public required Ratio RetentionMmPerM { get; init; }

    public required Ratio PercolationMmPerDay { get; init; }

    public required Ratio LateralMmPerDay { get; init; }

    public required Ratio FieldCapacityPct { get; init; }

    public bool IsRock => throw new NotImplementedException();

    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}
