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

    /// <summary>The steepest bank it holds without a wall (terraforming, rule 8).</summary>
    public required double MaxBatterAngleDeg { get; init; }

    public bool IsRock => Type == SubstrateType.Rock;

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger((int)Type);
        Write(writer, InfiltrationMmPerDay);
        Write(writer, RetentionMmPerM);
        Write(writer, PercolationMmPerDay);
        Write(writer, LateralMmPerDay);
        Write(writer, FieldCapacityPct);
        writer.WriteDouble(MaxBatterAngleDeg);
    }

    private static void Write(ContentHashWriter writer, Ratio ratio)
    {
        writer.WriteInteger(ratio.Numerator);
        writer.WriteInteger(ratio.Denominator);
    }
}
