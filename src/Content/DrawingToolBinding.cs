using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>The parameters of the snap and of the guides of the drawing tools, as the data says them.</summary>
public sealed record DrawingToolParameters(
    double SnapDistancePx,
    double MaxSnapDistanceM,
    double MaxLayoutMPerPx,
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
    string DefaultWallMaterial);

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

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>The check that the snap reaches at least as far as two nodes of the network must stand apart.</summary>
    public static ICrossValidator Validator => new SnapRules();

    private static DrawingToolParameters Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        var values = entry.Value;
        return new DrawingToolParameters(
            Number(values, "snap_distance_px"),
            Number(values, MaxSnapDistanceKey),
            Number(values, "max_layout_m_per_px"),
            Number(values, "angle_step_deg"),
            Number(values, "guide_distance_step_m"),
            Number(values, "auto_angle_snap_deg"),
            Number(values, "guide_visible_length_m"),
            values["auto_perpendicular_enabled"]!.GetValue<bool>(),
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            string.Empty);
    }

    // Read as decimal so that '0.1' is exactly that text and not a nearby binary value, then widened.
    private static double Number(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();

    private static decimal Exact(JsonNode node, string name) => node[name]!.GetValue<decimal>();

    private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    // min_node_spacing_m is global to the network (logistics/roads/limits.jsonc), not of each road type.
    private sealed class SnapRules : ICrossValidator
    {
        public string Id => "drawing.snap";

        public IReadOnlyList<string> Reads => [Name, RoadLimitsBinding.Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            ArgumentNullException.ThrowIfNull(tables);
            var drawing = tables[Name];
            var entry = drawing.Document.Root![Name]![0]!;
            var maxSnap = Exact(entry, MaxSnapDistanceKey);
            var minSpacing = Exact(tables[RoadLimitsBinding.Name].Document.Root!, MinNodeSpacingKey);
            if (maxSnap < minSpacing)
            {
                yield return new FileReport(drawing.File, drawing.Document).At(
                    $"/{Name}/0/{MaxSnapDistanceKey}",
                    $"{MaxSnapDistanceKey} = {Text(maxSnap)} must be at least {MinNodeSpacingKey} = {Text(minSpacing)}");
            }
        }
    }
}
