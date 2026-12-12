using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;

namespace TheGrass.Content;

/// <summary>How the parameters of hydrology are loaded from data/.</summary>
public static class HydrologyBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "hydrology";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "water/hydrology/hydrology.jsonc";

    /// <summary>The file, with its restrictions, which its schema cannot write. They read world time.</summary>
    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed)
            .CheckedBy(new HydrologyValidator());

    private static HydrologyParameters Typed(SourceEntry file, ICollection<ContentError> errors)
    {
        var fields = new Fields(file, errors);
        return new HydrologyParameters
        {
            Inflow = Inflow(fields),
            Flood = Flood(fields),
            Surface = Surface(fields),
            Aquifer = Aquifer(fields),
            Settlement = Settlement(fields),
            Moisture = Moisture(fields),
        };
    }

    private static HydrologyInflowParameters Inflow(Fields fields) => new()
    {
        SpringM3PerS = fields.Rate("spring_inflow_m3_per_s"),
        SummerM3PerS = fields.Rate("summer_inflow_m3_per_s"),
        AutumnM3PerS = fields.Rate("autumn_inflow_m3_per_s"),
        WinterM3PerS = fields.Rate("winter_inflow_m3_per_s"),
        DryYearFactor = fields.Factor("dry_year_factor"),
        WetYearFactor = fields.Factor("wet_year_factor"),
    };

    private static HydrologyFloodParameters Flood(Fields fields) => new()
    {
        PeakInflowFactor = fields.Factor("flood_peak_inflow_factor"),
        PeakDays = fields.GameDays("flood_peak_days"),
        MarginM = fields.Real("flood_margin_m"),
        HysteresisM = fields.Real("flood_hysteresis_m"),
        BankToleranceM = fields.Real("bank_tolerance_m"),
        MudStripDays = fields.GameDays("mud_strip_days"),
    };

    private static HydrologySurfaceParameters Surface(Fields fields) => new()
    {
        VisibleMinDepthM = fields.Real("visible_min_depth_m"),
        DryMaxMoisturePct = fields.Real("dry_max_moisture_pct"),
        MinCutLengthM = fields.Real("min_cut_length_m"),
        BankRadiusM = fields.Real("bank_radius_m"),
        MaxTranspirationFraction = fields.Factor("max_transpiration_frac"),
        LateralMoistureReachM = fields.Real("lateral_moisture_reach_m"),
    };

    private static HydrologyAquiferParameters Aquifer(Fields fields) => new()
    {
        ZoneLengthM = fields.Real("aquifer_zone_length_m"),
        CapacityM3PerHa = fields.Real("aquifer_capacity_m3_per_ha"),
        DischargePerDay = fields.Rate("aquifer_discharge_per_day"),
        InitialLevelFraction = fields.Factor("initial_aquifer_level_frac"),
    };

    private static HydrologySettlementParameters Settlement(Fields fields) => new()
    {
        ManningN = fields.Factor("settlement_manning_n"),
        InitialSoilMoisturePct = fields.Real("initial_soil_moisture_pct"),
        ThresholdFractionPerDay = fields.RatePerGameDay("settlement_threshold_frac_per_day"),
        MinThresholdM3PerDay = fields.RatePerGameDay("settlement_min_threshold_m3_per_day"),
        StableDays = fields.GameDays("stable_settlement_days"),
        MaxDays = fields.GameDays("max_settlement_days"),
    };

    private static HydrologyMoistureParameters Moisture(Fields fields) => new()
    {
        SubstepsPerNaturalDay = fields.Whole("moisture_substeps_per_natural_day"),
        LeadSteps = fields.Whole("moisture_lead_steps"),
    };

    /// <summary>The fields of the file, all at its root, read as what their schema marks them.</summary>
    private sealed class Fields(SourceEntry file, ICollection<ContentError> errors)
    {
        // The schema has fixed type and range; an integer may still be written as '4.0', which only decimal reads.
        public int Whole(string name) => (int)file.Value[name]!.GetValue<decimal>();

        public int GameDays(string name)
        {
            if (!file.Quantities.TryGameDays(At(name), out var days, out var error))
            {
                errors.Add(error);
            }

            return (int)days;
        }

        public double Real(string name)
        {
            if (!file.Quantities.TryReal(At(name), out var real, out var error))
            {
                errors.Add(error);
            }

            return real;
        }

        public Ratio Factor(string name)
        {
            if (!file.Quantities.TryFactor(At(name), out var factor, out var error))
            {
                errors.Add(error);
            }

            return factor;
        }

        public Ratio Rate(string name)
        {
            if (!file.Quantities.TryRate(At(name), out var rate, out var error))
            {
                errors.Add(error);
            }

            return rate;
        }

        public Ratio RatePerGameDay(string name)
        {
            if (!file.Quantities.TryRatePerGameDay(At(name), out var rate, out var error))
            {
                errors.Add(error);
            }

            return rate;
        }

        private static string At(string name) => JsonPointerText.Child(string.Empty, name);
    }
}
