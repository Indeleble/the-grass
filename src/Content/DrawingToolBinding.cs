using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Content;

/// <summary>The parameters of the snap and of the guides of the drawing tools, as the data says them.</summary>
public sealed record DrawingToolParameters(
    double SnapDistancePx,
    double MaxSnapDistanceM,
    double MaxLayoutMPerPx,
    double MinSelectionRadiusPx,
    double AngleStepDeg,
    double GuideDistanceStepM,
    double AutoAngleSnapDeg,
    double GuideVisibleLengthM,
    bool AutoPerpendicularEnabled,
    double HeightStepM,
    double MinStrokeWidthM,
    double MaxStrokeWidthM,
    double StrokeWidthStepM,
    double DefaultTrenchWidthM,
    double DefaultTrenchDepthM,
    double MaxTrenchDepthM,
    double MinAreaM2,
    double MinTerrainPointSpacingM,
    string DefaultWallMaterial,
    double DefaultFootbridgeEndHeightM,
    double DitchSlopeStepMPerM,
    double DitchWidthStepM,
    double DitchDepthStepM,
    double DitchIntakeStepM,
    double MaxDitchSlopeMPerM,
    PlanViewParameters PlanView,
    MagnetViewParameters MagnetView,
    TrenchViewParameters TrenchView)
{
    /// <summary><see cref="MinTerrainPointSpacingM"/> in millimetres, as a tool plan takes it.</summary>
    public int MinTerrainPointSpacingMm =>
        (int)Math.Round(MinTerrainPointSpacingM * MillimetresPerMetre, MidpointRounding.AwayFromZero);

    // A unit of measure.
    private const int MillimetresPerMetre = 1000;
}

/// <summary>How the parameters of the drawing tools are loaded from data/.</summary>
public static class DrawingToolBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "drawing";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/tools/drawing.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    private const string MaxSnapDistanceKey = "max_snap_distance_m";
    private const string MinNodeSpacingKey = "min_node_spacing_m";
    private const string MinWidthKey = "min_stroke_width_m";
    private const string MaxWidthKey = "max_stroke_width_m";
    private const string StepKey = "stroke_width_step_m";
    private const string DefaultWidthKey = "default_trench_width_m";
    private const string DefaultDepthKey = "default_trench_depth_m";
    private const string MaxDepthKey = "max_trench_depth_m";
    private const string HeightStepKey = "height_step_m";
    private const string WallMaterialKey = "default_wall_material";
    private const string DitchWidthStepKey = "ditch_width_step_m";
    private const string DitchDepthStepKey = "ditch_depth_step_m";
    private const string DitchIntakeStepKey = "ditch_intake_step_m";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>The checks the schema cannot make: snap, trench, ditch steps, wall.</summary>
    public static ICrossValidator Validator => new DrawingRules();

    private static DrawingToolParameters Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        var values = entry.Value;
        return new DrawingToolParameters(
            Number(values, "snap_distance_px"),
            Number(values, MaxSnapDistanceKey),
            Number(values, "max_layout_m_per_px"),
            Number(values, "min_selection_radius_px"),
            Number(values, "angle_step_deg"),
            Number(values, "guide_distance_step_m"),
            Number(values, "auto_angle_snap_deg"),
            Number(values, "guide_visible_length_m"),
            values["auto_perpendicular_enabled"]!.GetValue<bool>(),
            Number(values, "height_step_m"),
            Number(values, "min_stroke_width_m"),
            Number(values, "max_stroke_width_m"),
            Number(values, "stroke_width_step_m"),
            Number(values, "default_trench_width_m"),
            Number(values, "default_trench_depth_m"),
            Number(values, "max_trench_depth_m"),
            Number(values, "min_area_m2"),
            Number(values, "min_terrain_point_spacing_m"),
            values["default_wall_material"]!.GetValue<string>(),
            Number(values, "default_footbridge_end_height_m"),
            Number(values, "ditch_slope_step_m_m"),
            Number(values, DitchWidthStepKey),
            Number(values, DitchDepthStepKey),
            Number(values, DitchIntakeStepKey),
            Number(values, "max_ditch_slope_m_m"),
            PlanViewParameters.Typed(values["plan_view"]!.AsObject()),
            MagnetViewParameters.Typed(values["magnet_view"]!.AsObject()),
            TrenchViewParameters.Typed(values["trench_view"]!.AsObject()));
    }

    // Read as decimal so that '0.1' is exactly that text and not a nearby binary value, then widened.
    private static double Number(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();

    private static decimal Exact(JsonNode node, string name) => node[name]!.GetValue<decimal>();

    private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    // min_node_spacing_m is global to the network (logistics/roads/limits.jsonc), not of each road type.
    private sealed class DrawingRules : ICrossValidator
    {
        private const decimal CellM = GridResolve.CellSizeMm / 1000m;

        // A unit of measure: what a ditch is measured in.
        private const decimal CentimetreM = 0.01m;

        public string Id => "drawing.restrictions";

        public IReadOnlyList<string> Reads => [Name, RoadLimitsBinding.Name, TerraformingBinding.Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            ArgumentNullException.ThrowIfNull(tables);
            var drawing = tables[Name];
            var entry = drawing.Document.Root![Name]![0]!;
            var report = new FileReport(drawing.File, drawing.Document);
            var minSpacing = Exact(tables[RoadLimitsBinding.Name].Document.Root!, MinNodeSpacingKey);
            var wallMaterials = tables[TerraformingBinding.Name].Document.Root!["wall_materials"]!.AsObject();
            return
            [
                .. SnapErrors(report, entry, minSpacing),
                .. TrenchErrors(report, entry),
                .. DitchStepErrors(report, entry),
                .. WallErrors(report, entry, wallMaterials),
            ];
        }

        private static IEnumerable<ContentError> DitchStepErrors(FileReport report, JsonNode entry)
        {
            foreach (var key in new[] { DitchWidthStepKey, DitchDepthStepKey, DitchIntakeStepKey })
            {
                if (Exact(entry, key) % CentimetreM != 0)
                {
                    yield return At(report, key, $"{key} must be a whole number of centimetres");
                }
            }
        }

        private static IEnumerable<ContentError> SnapErrors(FileReport report, JsonNode entry, decimal minSpacing)
        {
            var maxSnap = Exact(entry, MaxSnapDistanceKey);
            if (maxSnap < minSpacing)
            {
                yield return At(
                    report,
                    MaxSnapDistanceKey,
                    $"{MaxSnapDistanceKey} = {Text(maxSnap)} must be at least {MinNodeSpacingKey} = {Text(minSpacing)}");
            }
        }

        private static IEnumerable<ContentError> TrenchErrors(FileReport report, JsonNode entry)
        {
            var minWidth = Exact(entry, MinWidthKey);
            var maxWidth = Exact(entry, MaxWidthKey);
            var width = Exact(entry, DefaultWidthKey);
            var depth = Exact(entry, DefaultDepthKey);
            var heightStep = Exact(entry, HeightStepKey);
            var maxDepth = Exact(entry, MaxDepthKey);
            if (width < minWidth || width > maxWidth)
            {
                yield return At(report, DefaultWidthKey, $"{DefaultWidthKey} = {Text(width)} must be between {MinWidthKey} = {Text(minWidth)} and {MaxWidthKey} = {Text(maxWidth)}");
            }

            if (depth < heightStep)
            {
                yield return At(report, DefaultDepthKey, $"{DefaultDepthKey} = {Text(depth)} must be at least {HeightStepKey} = {Text(heightStep)}");
            }

            if (depth > maxDepth)
            {
                yield return At(report, DefaultDepthKey, $"{DefaultDepthKey} = {Text(depth)} must be at most {MaxDepthKey} = {Text(maxDepth)}");
            }

            if (maxWidth < minWidth)
            {
                yield return At(report, MaxWidthKey, $"{MaxWidthKey} = {Text(maxWidth)} must be at least {MinWidthKey} = {Text(minWidth)}");
            }

            foreach (var key in new[] { MinWidthKey, MaxWidthKey, StepKey })
            {
                if (Exact(entry, key) % CellM != 0)
                {
                    yield return At(report, key, $"{key} must be a whole number of terrain cells of {Text(CellM)} m");
                }
            }
        }

        private static IEnumerable<ContentError> WallErrors(FileReport report, JsonNode entry, JsonObject wallMaterials)
        {
            var material = entry[WallMaterialKey]!.GetValue<string>();
            if (!wallMaterials.ContainsKey(material))
            {
                yield return At(report, WallMaterialKey, $"{WallMaterialKey} = '{material}' is not a wall material of terraforming");
            }
        }

        private static ContentError At(FileReport report, string key, string statement) =>
            report.At($"/{Name}/0/{key}", statement);
    }
}
