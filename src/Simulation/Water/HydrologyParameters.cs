using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Water;

/// <summary>The water that enters the valley through the river (hydrology F1 and rule 3).</summary>
public sealed record HydrologyInflowParameters
{
    public required Ratio SpringM3PerS { get; init; }

    public required Ratio SummerM3PerS { get; init; }

    public required Ratio AutumnM3PerS { get; init; }

    public required Ratio WinterM3PerS { get; init; }

    public required Ratio DryYearFactor { get; init; }

    public required Ratio WetYearFactor { get; init; }
}

/// <summary>The spring flood and what counts as flooded (hydrology F6 and rule 14).</summary>
public sealed record HydrologyFloodParameters
{
    /// <summary>Extra inflow of the peak, in times the natural spring inflow of the year.</summary>
    public required Ratio PeakInflowFactor { get; init; }

    /// <summary>In game days, which the calendar factor does not scale.</summary>
    public required int PeakDays { get; init; }

    public required double MarginM { get; init; }

    public required double HysteresisM { get; init; }

    public required double BankToleranceM { get; init; }

    /// <summary>In game days, which the calendar factor does not scale.</summary>
    public required int MudStripDays { get; init; }
}

/// <summary>What is seen of water and moisture (hydrology rule 6 and states).</summary>
public sealed record HydrologySurfaceParameters
{
    public required double VisibleMinDepthM { get; init; }

    public required double DryMaxMoisturePct { get; init; }

    public required double MinCutLengthM { get; init; }

    public required double BankRadiusM { get; init; }

    public required Ratio MaxTranspirationFraction { get; init; }

    /// <summary>A calibration target of F7, not an input of it.</summary>
    public required double LateralMoistureReachM { get; init; }
}

/// <summary>The linear reservoir under each reach of the channel (hydrology F5 and rule 10).</summary>
public sealed record HydrologyAquiferParameters
{
    public required double ZoneLengthM { get; init; }

    public required double CapacityM3PerHa { get; init; }

    /// <summary>Per natural day.</summary>
    public required Ratio DischargePerDay { get; init; }

    public required Ratio InitialLevelFraction { get; init; }
}

/// <summary>The state the valley starts with and when it counts as settled (hydrology rule 16).</summary>
public sealed record HydrologySettlementParameters
{
    public required Ratio ManningN { get; init; }

    public required double InitialSoilMoisturePct { get; init; }

    /// <summary>Per game day, which the calendar factor does not scale.</summary>
    public required Ratio ThresholdFractionPerDay { get; init; }

    /// <summary>Per game day, which the calendar factor does not scale.</summary>
    public required Ratio MinThresholdM3PerDay { get; init; }

    /// <summary>In game days, which the calendar factor does not scale.</summary>
    public required int StableDays { get; init; }

    /// <summary>In game days, which the calendar factor does not scale.</summary>
    public required int MaxDays { get; init; }
}

/// <summary>When soil moisture is computed (ADR-0013 D2).</summary>
public sealed record HydrologyMoistureParameters
{
    public required int SubstepsPerNaturalDay { get; init; }

    public required int LeadSteps { get; init; }
}

/// <summary>
/// The parameters of hydrology. Those that depend on the substrate belong to the substrates, those of
/// vegetation to vegetation and those of the weather to climate.
/// </summary>
public sealed record HydrologyParameters : IContentRecord
{
    public required HydrologyInflowParameters Inflow { get; init; }

    public required HydrologyFloodParameters Flood { get; init; }

    public required HydrologySurfaceParameters Surface { get; init; }

    public required HydrologyAquiferParameters Aquifer { get; init; }

    public required HydrologySettlementParameters Settlement { get; init; }

    public required HydrologyMoistureParameters Moisture { get; init; }

    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}
