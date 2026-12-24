using System;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>How the plan of the drawing tools and the mark of the orbit look, as their data file says it.</summary>
public sealed record PlanViewParameters(
    TerrainColour UnknownColour,
    TerrainColour BuildableColour,
    TerrainColour AdjustedColour,
    TerrainColour NotBuildableColour,
    TerrainColour ChangingColour,
    double PlanOpacity,
    double BorderShade,
    double PatternShade,
    double PatternTileM,
    double GhostBorderOpacity,
    double PendingOpacityFactor,
    double LabelLiftM,
    double LabelPixelSizeM,
    int LabelFontSizePx,
    int LabelOutlinePx,
    TerrainColour OrbitMarkColour,
    double OrbitMarkOpacity,
    double OrbitMarkRadiusPx,
    double OrbitMarkThicknessRatio)
{
    // The 'plan_view' block of the drawing tools data, whose schema has already checked every field.
    internal static PlanViewParameters Typed(JsonObject values) => new(
        Colour(values, "unknown_colour"),
        Colour(values, "buildable_colour"),
        Colour(values, "adjusted_colour"),
        Colour(values, "not_buildable_colour"),
        Colour(values, "changing_colour"),
        Number(values, "plan_opacity"),
        Number(values, "border_shade"),
        Number(values, "pattern_shade"),
        Number(values, "pattern_tile_m"),
        Number(values, "ghost_border_opacity"),
        Number(values, "pending_opacity_factor"),
        Number(values, "label_lift_m"),
        Number(values, "label_pixel_size_m"),
        Whole(values, "label_font_size_px"),
        Whole(values, "label_outline_px"),
        Colour(values, "orbit_mark_colour"),
        Number(values, "orbit_mark_opacity"),
        Number(values, "orbit_mark_radius_px"),
        Number(values, "orbit_mark_thickness_ratio"));

    private static double Number(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();

    private static int Whole(JsonObject values, string name) => (int)values[name]!.GetValue<decimal>();

    private static TerrainColour Colour(JsonObject values, string name)
    {
        var channels = Convert.FromHexString(values[name]!.GetValue<string>().AsSpan(1));
        return new TerrainColour(channels[0], channels[1], channels[2]);
    }
}
