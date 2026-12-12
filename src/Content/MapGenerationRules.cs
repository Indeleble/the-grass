using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Content;

/// <summary>The limits of the road network that the map and the routes are checked against.</summary>
public sealed record RoadLimitParameters(double MaxWalkableSlopeDeg, double MinNodeSpacingM) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteDouble(MaxWalkableSlopeDeg);
        writer.WriteDouble(MinNodeSpacingM);
    }
}

/// <summary>How the limits of the road network are loaded from data/.</summary>
public static class RoadLimitsBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "road_limits";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/limits.jsonc";

    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, _) => Typed(root.Value));

    private static RoadLimitParameters Typed(JsonObject values) => new(
        Real(values, "max_walkable_slope_deg"),
        Real(values, "min_node_spacing_m"));

    private static double Real(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();
}

/// <summary>
/// The restrictions between generation parameters and what they lean on (generation F4 and ADR-0009 D14).
/// Data that breaks one does not start the game: generating never has to fail or retry.
/// </summary>
public sealed class MapGenerationRules : ICrossValidator
{
    // The dirt road is the only type that crosses a bed, so its slope bounds that of the banks.
    private const string DirtRoad = "dirt_road";
    private const string MaxSlopeKey = "max_slope_deg";
    private const string DirtRoadMaxSlope = DirtRoad + "." + MaxSlopeKey;

    public string Id => "map_generation.restrictions";

    public IReadOnlyList<string> Reads =>
        [MapGenerationBinding.Name, SubstrateBinding.Name, RoadLimitsBinding.Name, RoadTypeBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var values = new Values(
            tables[MapGenerationBinding.Name], tables[RoadLimitsBinding.Name], tables[RoadTypeBinding.Name]);
        return Valley(values)
            .Concat(Slopes(values, tables[SubstrateBinding.Name]))
            .Concat(Reach(values))
            .Concat(Channel(values))
            .Where(error => error is not null)
            .Select(error => error!);
    }

    // Everything fits in the relief and in the map.
    private static IEnumerable<ContentError?> Valley(Values v)
    {
        var drop = (v["min_channel_gradient"] * v["max_sinuosity"] * DetMath.Sqrt(2) * v["map_size_m"])
            + v["floodplain_height_above_channel_m"]
            + (v["terrace_levels"] * v["terrace_step_height_m"])
            + (v["terrace_width_m"] * Tan(v["min_drainage_slope_deg"]));
        string[] dropKeys =
        [
            "min_channel_gradient", "max_sinuosity", "map_size_m", "floodplain_height_above_channel_m",
            "terrace_levels", "terrace_step_height_m", "terrace_width_m", "min_drainage_slope_deg",
        ];

        yield return v.AtLeast(
            "V2", "terrace_width_m", 2 * (v["start_flat_radius_m"] + v["finishing_blend_width_m"]),
            "start_flat_radius_m", "finishing_blend_width_m");
        yield return v.AtMost(
            "V3", "min_start_terrace_height_m",
            v["floodplain_height_above_channel_m"] + v["terrace_step_height_m"],
            "floodplain_height_above_channel_m", "terrace_step_height_m");
        yield return v.AtLeast("V4", "max_height_m", drop, dropKeys);
        yield return v.AtMost(
            "V5", "min_hillside_width_m",
            (v["map_size_m"] / 2) - v["max_channel_to_centre_distance_m"] - HalfDryBedAndFloodplain(v)
                - (v["terrace_levels"] * (ScarpWidth(v) + v["terrace_width_m"])),
            "map_size_m", "max_channel_to_centre_distance_m", "dry_bed_width_m", "floodplain_width_m",
            "terrace_levels", "terrace_step_height_m", "min_scarp_slope_deg", "terrace_width_m");
        yield return v.AtLeast(
            "V13", "min_river_to_corner_distance_m", HalfDryBedAndFloodplain(v),
            "dry_bed_width_m", "floodplain_width_m");
        yield return v.AtLeast(
            "V18", "max_height_m",
            Math.Max(v["pond_depth_m"], v["meander_depth_m"] - v["floodplain_height_above_channel_m"]) + drop,
            [.. dropKeys, "pond_depth_m", "meander_depth_m"]);
        yield return v.Below(
            "V20", "terrace_width_m * tan(min_drainage_slope_deg)",
            v["terrace_width_m"] * Tan(v["min_drainage_slope_deg"]), "terrace_step_height_m",
            "terrace_width_m", "min_drainage_slope_deg");
        yield return v.AtLeast(
            "V25", "tec_min_curve_radius_m",
            HalfDryBedAndFloodplain(v) + (v["terrace_levels"] * (ScarpWidth(v) + v["terrace_width_m"])),
            "dry_bed_width_m", "floodplain_width_m", "terrace_levels", "terrace_step_height_m",
            "min_scarp_slope_deg", "terrace_width_m");
    }

    // Every natural slope holds as earth and can be walked, and flat ground still drains.
    private static IEnumerable<ContentError?> Slopes(Values v, ContentFile substrates)
    {
        yield return v.AtMost("V6", "min_scarp_slope_deg", v["max_natural_slope_deg"], "max_natural_slope_deg");
        foreach (var error in Batters(v, substrates))
        {
            yield return error;
        }

        yield return v.AtMost(
            "V7", "max_natural_slope_deg", v["max_walkable_slope_deg"], "max_walkable_slope_deg");
        yield return v.AtMost("V8", "min_drainage_slope_deg", v["max_start_slope_deg"], "max_start_slope_deg");
        yield return v.AtMost("V8", "min_drainage_slope_deg", v["max_terrace_slope_deg"], "max_terrace_slope_deg");
        yield return v.AtMost(
            "V12", "max_crossing_bank_slope_deg", v[DirtRoadMaxSlope], DirtRoadMaxSlope);
    }

    // V6, upper side, and the safe range of the angle, which depends on the type of the substrate.
    private static IEnumerable<ContentError?> Batters(Values v, ContentFile substrates)
    {
        // Terraforming, "Parameters": only rock stands as a wall. A universal constant, not balance.
        const double SteepestSoilDeg = 89;
        var natural = v["max_natural_slope_deg"];
        foreach (var entry in substrates.Document.Root![SubstrateBinding.Name]!.AsArray())
        {
            if (entry!["type"]!.GetValue<string>() != "soil")
            {
                continue;
            }

            var id = entry["id"]!.GetValue<string>();
            var angle = (double)entry["max_batter_angle_deg"]!.GetValue<decimal>();
            var soil = $"max_batter_angle_deg of '{id}' = {Text(angle)}";
            if (Values.Rounded(natural) >= Values.Rounded(angle))
            {
                yield return v.Error(
                    "V6", "max_natural_slope_deg", $"must be below the batter angle of every soil; {soil}");
            }

            if (angle > SteepestSoilDeg)
            {
                yield return v.Error(
                    "V6", "max_natural_slope_deg",
                    $"is held by no soil steeper than {Text(SteepestSoilDeg)} degrees; {soil}");
            }
        }
    }

    // What the start needs is within reach of it.
    private static IEnumerable<ContentError?> Reach(Values v)
    {
        var bedScarpWidth = (v["floodplain_height_above_channel_m"] + v["terrace_step_height_m"]
            - v["channel_depth_m"]) / Tan(v["min_scarp_slope_deg"]);
        var startOffset = (v["dry_bed_width_m"] / 2) + bedScarpWidth
            + v["start_flat_radius_m"] + v["finishing_blend_width_m"];
        string[] bedScarpKeys =
        [
            "floodplain_height_above_channel_m", "terrace_step_height_m", "channel_depth_m", "min_scarp_slope_deg",
        ];

        yield return v.AtLeast(
            "V1", "max_start_to_centre_distance_m", v["max_channel_to_centre_distance_m"] + startOffset,
            [
                "max_channel_to_centre_distance_m", "dry_bed_width_m", "start_flat_radius_m",
                "finishing_blend_width_m", .. bedScarpKeys,
            ]);
        yield return v.AtLeast(
            "V9", "max_pond_to_start_distance_m",
            bedScarpWidth + v["terrace_width_m"] - v["start_flat_radius_m"] - v["finishing_blend_width_m"],
            ["terrace_width_m", "start_flat_radius_m", "finishing_blend_width_m", .. bedScarpKeys]);
        yield return v.AtLeast(
            "V10", "max_outcrop_to_start_distance_m",
            v["terrace_levels"] * (v["terrace_width_m"] + ScarpWidth(v)),
            "terrace_levels", "terrace_width_m", "terrace_step_height_m", "min_scarp_slope_deg");
        yield return v.AtMost(
            "V17", "min_outcrop_volume_m3", v["min_start_outcrop_volume_m3"], "min_start_outcrop_volume_m3");
        yield return v.AtLeast(
            "V17", "max_outcrop_volume_m3", v["min_start_outcrop_volume_m3"], "min_start_outcrop_volume_m3");
    }

    // The channel and the wadis exist as cells and stay inside their beds.
    private static IEnumerable<ContentError?> Channel(Values v)
    {
        const double CellM = GridResolve.CellSizeMm / 1000.0;

        // Measured in the water spike (user's decision, 2026-12-01): a rule of the grid, not balance.
        yield return v.AtLeast("V14", "channel_width_m", 1.5 * CellM);
        yield return v.AtLeast("V14", "max_wadi_width_m", 2 * CellM);
        yield return v.AtLeast(
            "V19", "channel_width_m", 2 * v["channel_depth_m"] / Tan(v["max_natural_slope_deg"]),
            "channel_depth_m", "max_natural_slope_deg");

        // [PREGUNTA: aplicada la recomendada — an amplitude of exactly 0 is accepted, as every equality of F4]
        yield return v.AtMost(
            "V26", "tec_channel_margin_m",
            (v["dry_bed_width_m"] / 2) - (v["channel_width_m"] / 2) - v["min_node_spacing_m"],
            "dry_bed_width_m", "channel_width_m", "min_node_spacing_m");
        yield return v.AtMost(
            "V27", "tec_noise_mask_ramp_m", v["finishing_blend_width_m"], "finishing_blend_width_m");
    }

    private static double HalfDryBedAndFloodplain(Values v) => (v["dry_bed_width_m"] / 2) + v["floodplain_width_m"];

    // The widest scarp between two terraces.
    private static double ScarpWidth(Values v) => v["terrace_step_height_m"] / Tan(v["min_scarp_slope_deg"]);

    private static double Tan(double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }

    private static string Text(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>The numbers of the files by name, and the errors that cite them.</summary>
    private sealed class Values(ContentFile map, ContentFile roads, ContentFile roadTypes)
    {
        // The finest step a real parameter is compared at, so that a derived bound can be met exactly.
        private const int ComparedDecimals = 4;

        private static readonly string[] Blocks = ["technical_shape"];

        public double this[string name] => (double)Find(name).Node.GetValue<decimal>();

        public static double Rounded(double value) => Math.Round(value, ComparedDecimals);

        public ContentError? AtLeast(string rule, string key, double bound, params string[] others) =>
            Rounded(this[key]) >= Rounded(bound)
                ? null
                : Error(rule, key, $"must be at least {Text(bound)}{Cited(others)}");

        public ContentError? AtMost(string rule, string key, double bound, params string[] others) =>
            Rounded(this[key]) <= Rounded(bound)
                ? null
                : Error(rule, key, $"must be at most {Text(bound)}{Cited(others)}");

        /// <summary>A strict bound on a derived quantity: equality is rejected.</summary>
        public ContentError? Below(string rule, string quantity, double value, string key, params string[] others) =>
            Rounded(value) < Rounded(this[key])
                ? null
                : Error(rule, key, $"must be above {quantity} = {Text(value)}{Cited(others)}");

        // The error is placed on the key if the map has it, and on the map file as a whole if it does not.
        public ContentError Error(string rule, string key, string statement)
        {
            var (_, pointer) = Find(key);
            var report = new FileReport(map.File, map.Document);
            return report.At(pointer, $"{rule}: {key} = {Text(this[key])} {statement}");
        }

        private string Cited(string[] names) =>
            names.Length == 0
                ? string.Empty
                : "; " + string.Join(", ", names.Select(name => $"{name} = {Text(this[name])}"));

        // Only read, never the key an error is placed on: it has no pointer in the map file.
        private JsonNode DirtRoadSlope() => roadTypes.Document.Root![RoadTypeBinding.Name]!.AsArray()
            .Single(entry => entry![EntryListValidator.Id]!.GetValue<string>() == DirtRoad)![MaxSlopeKey]!;

        private (JsonNode Node, string Pointer) Find(string name)
        {
            if (name == DirtRoadMaxSlope)
            {
                return (DirtRoadSlope(), string.Empty);
            }

            foreach (var file in new[] { map, roads })
            {
                var root = file.Document.Root!.AsObject();
                if (root[name] is { } node)
                {
                    return (node, JsonPointerText.Child(string.Empty, name));
                }

                foreach (var block in Blocks)
                {
                    if (root[block]?[name] is { } nested)
                    {
                        return (nested, JsonPointerText.Child(JsonPointerText.Child(string.Empty, block), name));
                    }
                }
            }

            throw new ArgumentException($"No data file has '{name}'.", nameof(name));
        }
    }
}
