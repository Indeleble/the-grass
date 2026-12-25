using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Vegetation;

/// <summary>How the spontaneous grass lives (vegetation F1 to F3, F8 and F9). Days are natural days.</summary>
public sealed record HerbParameters
{
    /// <summary>The least soil factor, so that a cell without soil slows the grass and does not stop it.</summary>
    public required double MinSoilFactor { get; init; }

    public required double MinMoisturePct { get; init; }

    public required double MaxMoisturePct { get; init; }

    /// <summary>Width of the ramp at each side of the moisture range.</summary>
    public required double MoistureMarginPct { get; init; }

    public required double MoistureMemoryDays { get; init; }

    public required double MinFertility { get; init; }

    public required double OptimalFertility { get; init; }

    public required double ShadeTolerance { get; init; }

    public required double CropCoefficient { get; init; }

    public required double GrowthPerDay { get; init; }

    public required double WitheringPerDay { get; init; }

    public required double BiomassKgPerM2 { get; init; }
}

/// <summary>The fixed fertility of a soil substrate, while there is no soil system.</summary>
public sealed record SubstrateFertility(string SubstrateId, double Fertility);

/// <summary>
/// The moisture of the soil by the distance to the nearest water, while there is no infiltration (vegetation F1,
/// «Provisional para el MVP»). Kept apart so that it can be taken out whole.
/// </summary>
public sealed record ProvisionalMoistureParameters
{
    public required double NearWaterPct { get; init; }

    /// <summary>Up to this distance the moisture is that of the water's edge.</summary>
    public required double FullDistanceM { get; init; }

    /// <summary>From this distance on the ground is dry.</summary>
    public required double ReachM { get; init; }

    public required double DryGroundPct { get; init; }
}

/// <summary>The parameters of vegetation.</summary>
public sealed record VegetationParameters : IContentRecord
{
    public required HerbParameters Herb { get; init; }

    public required ProvisionalMoistureParameters ProvisionalMoisture { get; init; }

    /// <summary>One per soil substrate, in the order of the file.</summary>
    public required ImmutableArray<SubstrateFertility> Fertility { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        Write(writer, Herb);
        Write(writer, ProvisionalMoisture);
        writer.WriteInteger(Fertility.Length);
        foreach (var entry in Fertility)
        {
            writer.WriteText(entry.SubstrateId);
            writer.WriteDouble(entry.Fertility);
        }
    }

    private static void Write(ContentHashWriter writer, HerbParameters herb)
    {
        writer.WriteDouble(herb.MinSoilFactor);
        writer.WriteDouble(herb.MinMoisturePct);
        writer.WriteDouble(herb.MaxMoisturePct);
        writer.WriteDouble(herb.MoistureMarginPct);
        writer.WriteDouble(herb.MoistureMemoryDays);
        writer.WriteDouble(herb.MinFertility);
        writer.WriteDouble(herb.OptimalFertility);
        writer.WriteDouble(herb.ShadeTolerance);
        writer.WriteDouble(herb.CropCoefficient);
        writer.WriteDouble(herb.GrowthPerDay);
        writer.WriteDouble(herb.WitheringPerDay);
        writer.WriteDouble(herb.BiomassKgPerM2);
    }

    private static void Write(ContentHashWriter writer, ProvisionalMoistureParameters moisture)
    {
        writer.WriteDouble(moisture.NearWaterPct);
        writer.WriteDouble(moisture.FullDistanceM);
        writer.WriteDouble(moisture.ReachM);
        writer.WriteDouble(moisture.DryGroundPct);
    }
}
