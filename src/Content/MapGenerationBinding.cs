using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Content;

/// <summary>How the generation parameters of the map are loaded from data/.</summary>
public static class MapGenerationBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "map_generation";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "world/map_generation/map_generation.jsonc";

    private const string TechnicalBlock = "technical_shape";

    /// <summary>The file, with the restrictions between its parameters, which its schema cannot write.</summary>
    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, errors) => Typed(new Reader(root, errors)))
            .CheckedBy(new MapGenerationRules(), new StarterPlantRules());

    private static MapGenerationData Typed(Reader values) => new()
    {
        River = River(values),
        Valley = Valley(values),
        Landforms = Landforms(values),
        Outcrops = Outcrops(values),
        Start = Start(values),
        Vegetation = Vegetation(values),
        TechnicalShape = TechnicalShape(values.Within(TechnicalBlock)),
    };

    private static RiverParameters River(Reader values) => new()
    {
        MapSizeM = values.Whole("map_size_m"),
        MaxHeightM = values.Real("max_height_m"),
        MaxChannelToCentreDistanceM = values.Real("max_channel_to_centre_distance_m"),
        MinRiverToCornerDistanceM = values.Real("min_river_to_corner_distance_m"),
        RiverStraightEdgeLengthM = values.Real("river_straight_edge_length_m"),
        MaxSinuosity = values.Real("max_sinuosity"),
        MinChannelGradient = values.Real("min_channel_gradient"),
        ChannelWidthM = values.Real("channel_width_m"),
        ChannelDepthM = values.Real("channel_depth_m"),
        MaxCrossingBankSlopeDeg = values.Real("max_crossing_bank_slope_deg"),
        MinCrossingReachM = values.Real("min_crossing_reach_m"),
        WaterThreadReadingDistanceM = values.Real("water_thread_reading_distance_m"),
    };

    private static ValleyParameters Valley(Reader values) => new()
    {
        DryBedWidthM = values.Real("dry_bed_width_m"),
        FloodplainWidthM = values.Real("floodplain_width_m"),
        FloodplainHeightAboveChannelM = values.Real("floodplain_height_above_channel_m"),
        SandStripWidthM = values.Real("sand_strip_width_m"),
        TerraceLevels = values.Whole("terrace_levels"),
        TerraceStepHeightM = values.Real("terrace_step_height_m"),
        TerraceWidthM = values.Real("terrace_width_m"),
        MaxTerraceSlopeDeg = values.Real("max_terrace_slope_deg"),
        MinScarpSlopeDeg = values.Real("min_scarp_slope_deg"),
        MaxNaturalSlopeDeg = values.Real("max_natural_slope_deg"),
        MinDrainageSlopeDeg = values.Real("min_drainage_slope_deg"),
        MinHillsideWidthM = values.Real("min_hillside_width_m"),
    };

    private static LandformParameters Landforms(Reader values) => new()
    {
        AbandonedMeanders = values.Whole("abandoned_meanders"),
        MeanderDepthM = values.Real("meander_depth_m"),
        MeanderRadiusM = values.Real("meander_radius_m"),
        MeanderWidthM = values.Real("meander_width_m"),
        PondDepthM = values.Real("pond_depth_m"),
        SideWadis = values.Whole("side_wadis"),
        MaxWadiWidthM = values.Real("max_wadi_width_m"),
        WadiDepthM = values.Real("wadi_depth_m"),
        MinWadiGradient = values.Real("min_wadi_gradient"),
        MinWadiToStartFlatDistanceM = values.Real("min_wadi_to_start_flat_distance_m"),
    };

    private static OutcropParameters Outcrops(Reader values) => new()
    {
        MaxOutcropToStartDistanceM = values.Real("max_outcrop_to_start_distance_m"),
        MinOutcropVolume = values.Volume("min_outcrop_volume_m3"),
        MaxOutcropVolume = values.Volume("max_outcrop_volume_m3"),
        MinStartOutcropVolume = values.Volume("min_start_outcrop_volume_m3"),
        OutcropsPerKm2 = values.Real("outcrops_per_km2"),
    };

    private static StartParameters Start(Reader values) => new()
    {
        MaxPondToStartDistanceM = values.Real("max_pond_to_start_distance_m"),
        MaxStartSlopeDeg = values.Real("max_start_slope_deg"),
        StartFlatRadiusM = values.Real("start_flat_radius_m"),
        MaxStartToCentreDistanceM = values.Real("max_start_to_centre_distance_m"),
        MinStartTerraceHeightM = values.Real("min_start_terrace_height_m"),
        FinishingBlendWidthM = values.Real("finishing_blend_width_m"),
    };

    private static StartVegetationParameters Vegetation(Reader values) => new()
    {
        MinStartTimber = values.Volume("min_start_timber_m3"),
        MinStartFirewood = values.Volume("min_start_firewood_m3"),
        MaxStartPlants = values.Whole("max_start_plants_world"),
        MaxStartPlantDensityPerHa = values.Real("max_start_plant_density_per_ha"),
        MinNopalPatchPlants = values.Whole("min_nopal_patch_plants_world"),
        MaxNopalPatchPlants = values.Whole("max_nopal_patch_plants_world"),
        NopalPatchRadiusM = values.Real("nopal_patch_radius_m"),
        MaxNopalPatchDensityPerHa = values.Real("max_nopal_patch_density_per_ha"),
        StartVegetationRadiusM = values.Real("start_vegetation_radius_m"),
        ScatteredXerophytesPerHa = values.Real("scattered_xerophytes_per_ha"),
        RiparianWidthM = values.Real("riparian_width_m"),
        RiparianDensityPerHa = values.Real("riparian_density_per_ha"),
    };

    private static TechnicalShapeParameters TechnicalShape(Reader values) => new()
    {
        MinCurveRadiusM = values.Real("tec_min_curve_radius_m"),
        MinChannelWavelengthM = values.Real("tec_min_channel_wavelength_m"),
        MaxChannelWavelengthM = values.Real("tec_max_channel_wavelength_m"),
        MinChannelOmegaRad = values.Real("tec_min_channel_omega_rad"),
        MaxChannelOmegaRad = values.Real("tec_max_channel_omega_rad"),
        ChannelMarginM = values.Real("tec_channel_margin_m"),
        ChannelStraightApexLengthM = values.Real("tec_channel_straight_apex_length_m"),
        MaxStartCurveRadiusM = values.Real("tec_max_start_curve_radius_m"),
        FloodplainTransitionM = values.Real("tec_floodplain_transition_m"),
        MeanderApertureDeg = values.Real("tec_meander_aperture_deg"),
        PondApertureDeg = values.Real("tec_pond_aperture_deg"),
        PondApexDistanceM = values.Real("tec_pond_apex_distance_m"),
        PondCentreAxisDistanceM = values.Real("tec_pond_centre_axis_distance_m"),
        TargetScarpSlopeDeg = values.Real("tec_target_scarp_slope_deg"),
        NoiseMaskRampM = values.Real("tec_noise_mask_ramp_m"),
        MeanderApexClearanceM = values.Real("tec_meander_apex_clearance_m"),
        NoiseCoarsestSpacingM = values.Real("tec_noise_coarsest_spacing_m"),
        NoiseOctaves = values.Whole("tec_noise_octaves"),
        NoiseFineSpacingM = values.Real("tec_noise_fine_spacing_m"),
        NoiseCoarseSpread = values.Real("tec_noise_coarse_spread"),
        NoiseFloodplainHeightM = values.Real("tec_noise_floodplain_height_m"),
        NoiseHillsideFootHeightM = values.Real("tec_noise_hillside_foot_height_m"),
        NoisePlateauHeightM = values.Real("tec_noise_plateau_height_m"),
        NoiseFineHeightM = values.Real("tec_noise_fine_height_m"),
    };

    // One object of the file, already valid for its schema: only a number too fine for its unit is left to find.
    private sealed class Reader(SourceEntry entry, ICollection<ContentError> errors)
    {
        public Reader Within(string block) =>
            new(entry with { Value = entry.Value[block]!.AsObject(), EntryPointer = PointerTo(block) }, errors);

        // An integer may be written as '4000.0', which only decimal reads.
        public int Whole(string name) => (int)entry.Value[name]!.GetValue<decimal>();

        public double Real(string name) =>
            entry.Quantities.TryReal(PointerTo(name), out var real, out var error) ? real : Reported(error, 0.0);

        public Volume Volume(string name) =>
            entry.Quantities.TryVolume(PointerTo(name), out var volume, out var error)
                ? volume
                : Reported(error, default(Volume));

        private string PointerTo(string name) => JsonPointerText.Child(entry.EntryPointer, name);

        private T Reported<T>(ContentError error, T discarded)
        {
            errors.Add(error);
            return discarded;
        }
    }
}
