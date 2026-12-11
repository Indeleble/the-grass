using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The generation parameters of the map (parameter table of the map generation specification; ADR-0009 D14).
/// The design values are those of the specification; the technical shape values are a block apart.
/// </summary>
public sealed record MapGenerationData : IContentRecord
{
    public required RiverParameters River { get; init; }

    public required ValleyParameters Valley { get; init; }

    public required LandformParameters Landforms { get; init; }

    public required OutcropParameters Outcrops { get; init; }

    public required StartParameters Start { get; init; }

    public required StartVegetationParameters Vegetation { get; init; }

    public required TechnicalShapeParameters TechnicalShape { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        River.Write(writer);
        Valley.Write(writer);
        Landforms.Write(writer);
        Outcrops.Write(writer);
        Start.Write(writer);
        Vegetation.Write(writer);
        TechnicalShape.Write(writer);
    }
}

/// <summary>The size of the map, its relief and the river and channel that cross it.</summary>
public sealed record RiverParameters
{
    public required int MapSizeM { get; init; }

    public required double MaxHeightM { get; init; }

    public required double MaxChannelToCentreDistanceM { get; init; }

    public required double MinRiverToCornerDistanceM { get; init; }

    public required double RiverStraightEdgeLengthM { get; init; }

    public required double MaxSinuosity { get; init; }

    public required double MinChannelGradient { get; init; }

    public required double ChannelWidthM { get; init; }

    public required double ChannelDepthM { get; init; }

    public required double MaxCrossingBankSlopeDeg { get; init; }

    public required double MinCrossingReachM { get; init; }

    public required double WaterThreadReadingDistanceM { get; init; }

    internal void Write(ContentHashWriter writer)
    {
        writer.WriteInteger(MapSizeM);
        writer.WriteDouble(MaxHeightM);
        writer.WriteDouble(MaxChannelToCentreDistanceM);
        writer.WriteDouble(MinRiverToCornerDistanceM);
        writer.WriteDouble(RiverStraightEdgeLengthM);
        writer.WriteDouble(MaxSinuosity);
        writer.WriteDouble(MinChannelGradient);
        writer.WriteDouble(ChannelWidthM);
        writer.WriteDouble(ChannelDepthM);
        writer.WriteDouble(MaxCrossingBankSlopeDeg);
        writer.WriteDouble(MinCrossingReachM);
        writer.WriteDouble(WaterThreadReadingDistanceM);
    }
}

/// <summary>The bands of the valley: dry bed, floodplain, terraces and hillsides.</summary>
public sealed record ValleyParameters
{
    public required double DryBedWidthM { get; init; }

    public required double FloodplainWidthM { get; init; }

    public required double FloodplainHeightAboveChannelM { get; init; }

    public required double SandStripWidthM { get; init; }

    public required int TerraceLevels { get; init; }

    public required double TerraceStepHeightM { get; init; }

    public required double TerraceWidthM { get; init; }

    public required double MaxTerraceSlopeDeg { get; init; }

    public required double MinScarpSlopeDeg { get; init; }

    public required double MaxNaturalSlopeDeg { get; init; }

    public required double MinDrainageSlopeDeg { get; init; }

    public required double MinHillsideWidthM { get; init; }

    internal void Write(ContentHashWriter writer)
    {
        writer.WriteDouble(DryBedWidthM);
        writer.WriteDouble(FloodplainWidthM);
        writer.WriteDouble(FloodplainHeightAboveChannelM);
        writer.WriteDouble(SandStripWidthM);
        writer.WriteInteger(TerraceLevels);
        writer.WriteDouble(TerraceStepHeightM);
        writer.WriteDouble(TerraceWidthM);
        writer.WriteDouble(MaxTerraceSlopeDeg);
        writer.WriteDouble(MinScarpSlopeDeg);
        writer.WriteDouble(MaxNaturalSlopeDeg);
        writer.WriteDouble(MinDrainageSlopeDeg);
        writer.WriteDouble(MinHillsideWidthM);
    }
}

/// <summary>Abandoned meanders, the pond and the side wadis.</summary>
public sealed record LandformParameters
{
    public required int AbandonedMeanders { get; init; }

    public required double MeanderDepthM { get; init; }

    public required double MeanderRadiusM { get; init; }

    public required double MeanderWidthM { get; init; }

    public required double PondDepthM { get; init; }

    public required int SideWadis { get; init; }

    public required double MaxWadiWidthM { get; init; }

    public required double WadiDepthM { get; init; }

    public required double MinWadiGradient { get; init; }

    public required double MinWadiToStartFlatDistanceM { get; init; }

    internal void Write(ContentHashWriter writer)
    {
        writer.WriteInteger(AbandonedMeanders);
        writer.WriteDouble(MeanderDepthM);
        writer.WriteDouble(MeanderRadiusM);
        writer.WriteDouble(MeanderWidthM);
        writer.WriteDouble(PondDepthM);
        writer.WriteInteger(SideWadis);
        writer.WriteDouble(MaxWadiWidthM);
        writer.WriteDouble(WadiDepthM);
        writer.WriteDouble(MinWadiGradient);
        writer.WriteDouble(MinWadiToStartFlatDistanceM);
    }
}

/// <summary>The stone outcrops; their volumes are conserved amounts.</summary>
public sealed record OutcropParameters
{
    public required double MaxOutcropToStartDistanceM { get; init; }

    public required Volume MinOutcropVolume { get; init; }

    public required Volume MaxOutcropVolume { get; init; }

    public required Volume MinStartOutcropVolume { get; init; }

    public required double OutcropsPerKm2 { get; init; }

    internal void Write(ContentHashWriter writer)
    {
        writer.WriteDouble(MaxOutcropToStartDistanceM);
        writer.WriteInteger(MinOutcropVolume.CubicCentimetres);
        writer.WriteInteger(MaxOutcropVolume.CubicCentimetres);
        writer.WriteInteger(MinStartOutcropVolume.CubicCentimetres);
        writer.WriteDouble(OutcropsPerKm2);
    }
}

/// <summary>The starting point and its flat ground.</summary>
public sealed record StartParameters
{
    public required double MaxPondToStartDistanceM { get; init; }

    public required double MaxStartSlopeDeg { get; init; }

    public required double StartFlatRadiusM { get; init; }

    public required double MaxStartToCentreDistanceM { get; init; }

    public required double MinStartTerraceHeightM { get; init; }

    public required double FinishingBlendWidthM { get; init; }

    internal void Write(ContentHashWriter writer)
    {
        writer.WriteDouble(MaxPondToStartDistanceM);
        writer.WriteDouble(MaxStartSlopeDeg);
        writer.WriteDouble(StartFlatRadiusM);
        writer.WriteDouble(MaxStartToCentreDistanceM);
        writer.WriteDouble(MinStartTerraceHeightM);
        writer.WriteDouble(FinishingBlendWidthM);
    }
}

/// <summary>The plants the map starts with. Counts are world counts; volumes are natural.</summary>
public sealed record StartVegetationParameters
{
    public required Volume MinStartTimber { get; init; }

    public required Volume MinStartFirewood { get; init; }

    public required int MaxStartPlants { get; init; }

    public required double MaxStartPlantDensityPerHa { get; init; }

    public required int MinNopalPatchPlants { get; init; }

    public required int MaxNopalPatchPlants { get; init; }

    public required double NopalPatchRadiusM { get; init; }

    public required double MaxNopalPatchDensityPerHa { get; init; }

    public required double StartVegetationRadiusM { get; init; }

    public required double ScatteredXerophytesPerHa { get; init; }

    public required double RiparianWidthM { get; init; }

    public required double RiparianDensityPerHa { get; init; }

    internal void Write(ContentHashWriter writer)
    {
        writer.WriteInteger(MinStartTimber.CubicCentimetres);
        writer.WriteInteger(MinStartFirewood.CubicCentimetres);
        writer.WriteInteger(MaxStartPlants);
        writer.WriteDouble(MaxStartPlantDensityPerHa);
        writer.WriteInteger(MinNopalPatchPlants);
        writer.WriteInteger(MaxNopalPatchPlants);
        writer.WriteDouble(NopalPatchRadiusM);
        writer.WriteDouble(MaxNopalPatchDensityPerHa);
        writer.WriteDouble(StartVegetationRadiusM);
        writer.WriteDouble(ScatteredXerophytesPerHa);
        writer.WriteDouble(RiparianWidthM);
        writer.WriteDouble(RiparianDensityPerHa);
    }
}

/// <summary>
/// The "tec_" values of ADR-0009 D2 and D4. They change the valley: changing any of them raises the
/// version of the generator (D14).
/// </summary>
public sealed record TechnicalShapeParameters
{
    public required double MinCurveRadiusM { get; init; }

    public required double MinChannelWavelengthM { get; init; }

    public required double MaxChannelWavelengthM { get; init; }

    public required double MinChannelOmegaRad { get; init; }

    public required double MaxChannelOmegaRad { get; init; }

    public required double ChannelMarginM { get; init; }

    public required double ChannelStraightApexLengthM { get; init; }

    public required double MaxStartCurveRadiusM { get; init; }

    public required double FloodplainTransitionM { get; init; }

    public required double MeanderApertureDeg { get; init; }

    public required double PondApertureDeg { get; init; }

    public required double PondApexDistanceM { get; init; }

    public required double PondCentreAxisDistanceM { get; init; }

    public required double TargetScarpSlopeDeg { get; init; }

    public required double NoiseMaskRampM { get; init; }

    public required double MeanderApexClearanceM { get; init; }

    public required double NoiseCoarsestSpacingM { get; init; }

    public required int NoiseOctaves { get; init; }

    public required double NoiseFineSpacingM { get; init; }

    public required double NoiseCoarseSpread { get; init; }

    public required double NoiseFloodplainHeightM { get; init; }

    public required double NoiseHillsideFootHeightM { get; init; }

    public required double NoisePlateauHeightM { get; init; }

    public required double NoiseFineHeightM { get; init; }

    internal void Write(ContentHashWriter writer)
    {
        writer.WriteDouble(MinCurveRadiusM);
        writer.WriteDouble(MinChannelWavelengthM);
        writer.WriteDouble(MaxChannelWavelengthM);
        writer.WriteDouble(MinChannelOmegaRad);
        writer.WriteDouble(MaxChannelOmegaRad);
        writer.WriteDouble(ChannelMarginM);
        writer.WriteDouble(ChannelStraightApexLengthM);
        writer.WriteDouble(MaxStartCurveRadiusM);
        writer.WriteDouble(FloodplainTransitionM);
        writer.WriteDouble(MeanderApertureDeg);
        writer.WriteDouble(PondApertureDeg);
        writer.WriteDouble(PondApexDistanceM);
        writer.WriteDouble(PondCentreAxisDistanceM);
        writer.WriteDouble(TargetScarpSlopeDeg);
        writer.WriteDouble(NoiseMaskRampM);
        writer.WriteDouble(MeanderApexClearanceM);
        writer.WriteDouble(NoiseCoarsestSpacingM);
        writer.WriteInteger(NoiseOctaves);
        writer.WriteDouble(NoiseFineSpacingM);
        writer.WriteDouble(NoiseCoarseSpread);
        writer.WriteDouble(NoiseFloodplainHeightM);
        writer.WriteDouble(NoiseHillsideFootHeightM);
        writer.WriteDouble(NoisePlateauHeightM);
        writer.WriteDouble(NoiseFineHeightM);
    }
}
