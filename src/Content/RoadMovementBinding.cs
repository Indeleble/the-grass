using System.Collections.Generic;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Roads;

namespace TheGrass.Content;

/// <summary>How the movement parameters of roads are loaded from data/.</summary>
public static class RoadMovementBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "road_movement";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/movement.jsonc";

    /// <summary>The file, with its conditions, which its schema cannot write.</summary>
    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed)
            .CheckedBy(new RoadMovementValidator());

    private static RoadMovementParameters Typed(SourceEntry file, ICollection<ContentError> errors)
    {
        var root = new Section(file, string.Empty, file.Value, errors);
        return new RoadMovementParameters
        {
            Mud = Mud(root.Child("mud")),
            Wading = Wading(root.Child("wading")),
            Paths = Paths(root.Child("paths")),
            Footbridge = Footbridge(root.Child("footbridge")),
            WaterHysteresisM = root.Real("water_hysteresis_m"),
            MaxVegetationSlowdown = root.Factor("max_vegetation_slowdown"),
            MaxTerrainAdjustmentM = root.Real("max_terrain_adjustment_m"),
            SmoothingLengthM = root.Real("smoothing_length_m"),
            RescueMaxRadiusM = root.Real("rescue_max_radius_m"),
            SiteWaterCadenceSteps = root.Count("site_water_cadence_steps"),
        };
    }

    private static RoadMudParameters Mud(Section mud) => new()
    {
        MudExcessMm = mud.Real("mud_excess_mm"),
        MudDryingDaysWorld = mud.GameDays("mud_drying_days_world"),
        MudFactor = mud.Factor("mud_factor"),
    };

    private static RoadWadingParameters Wading(Section wading) => new()
    {
        MaxWadeableDepthM = wading.Real("max_wadeable_depth_m"),
        WadingFactor = wading.Factor("wading_factor"),
    };

    private static RoadPathParameters Paths(Section paths) => new()
    {
        SurfaceFactor = paths.Factor("path_surface_factor"),
        InfiltrationFactor = paths.Factor("path_infiltration_factor"),
        UseDecayPerDay = paths.RatePerGameDay("use_decay_per_day"),
        CreationUse = paths.Real("path_creation_use"),
        ErasureUse = paths.Real("path_erasure_use"),
    };

    private static FootbridgeParameters Footbridge(Section footbridge) => new()
    {
        MaxPierHeightM = footbridge.Real("max_pier_height_m"),
        MinClearanceHeightM = footbridge.Real("min_clearance_height_m"),
        MaxPierSpacingM = footbridge.Real("max_pier_spacing_m"),
        DeckWoodM3PerM = footbridge.Real("deck_wood_m3_per_m"),
        PierWoodM3PerM2 = footbridge.Real("pier_wood_m3_per_m2"),
        DeckBuildHoursPerM = footbridge.Real("deck_build_hours_per_m"),
        PierBuildHoursPerM2 = footbridge.Real("pier_build_hours_per_m2"),
        DismantleWorkFraction = footbridge.Factor("dismantle_work_fraction"),
    };

    /// <summary>One object of the file, which knows where it is to name its fields to the converter.</summary>
    private sealed record Section(
        SourceEntry File, string Pointer, JsonObject Values, ICollection<ContentError> Errors)
    {
        public Section Child(string name) => this with { Pointer = At(name), Values = Values[name]!.AsObject() };

        // The schema has made sure that it is within a small range.
        public int GameDays(string name)
        {
            if (!File.Quantities.TryGameDays(At(name), out var days, out var error))
            {
                Errors.Add(error);
            }

            return (int)days;
        }

        // A plain count of steps: the schema has made sure that it is an integer within a small range.
        public int Count(string name) => (int)Values[name]!;

        public double Real(string name)
        {
            if (!File.Quantities.TryReal(At(name), out var real, out var error))
            {
                Errors.Add(error);
            }

            return real;
        }

        public Ratio Factor(string name)
        {
            if (!File.Quantities.TryFactor(At(name), out var factor, out var error))
            {
                Errors.Add(error);
            }

            return factor;
        }

        public Ratio RatePerGameDay(string name)
        {
            if (!File.Quantities.TryRatePerGameDay(At(name), out var rate, out var error))
            {
                Errors.Add(error);
            }

            return rate;
        }

        private string At(string name) => JsonPointerText.Child(Pointer, name);
    }
}
