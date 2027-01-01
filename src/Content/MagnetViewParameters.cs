using System.Text.Json.Nodes;
using static TheGrass.Content.PlanViewFields;

namespace TheGrass.Content;

/// <summary>How the mark of the magnet looks, as the data file of the drawing tools says it.</summary>
public sealed record MagnetViewParameters(
    TerrainColour RingColour,
    double RingOpacity,
    double RingWidthRatio,
    TerrainColour IconColour,
    TerrainColour RefusedIconColour,
    double IconLiftM,
    double IconSizeRatio,
    double LabelPixelSizeRatio,
    int LabelFontSizePx,
    int LabelOutlinePx,
    int LabelOffsetPx)
{
    internal static MagnetViewParameters Typed(JsonObject values) => new(
        Colour(values, "ring_colour"),
        Number(values, "ring_opacity"),
        Number(values, "ring_width_ratio"),
        Colour(values, "icon_colour"),
        Colour(values, "refused_icon_colour"),
        Number(values, "icon_lift_m"),
        Number(values, "icon_size_ratio"),
        Number(values, "label_pixel_size_ratio"),
        Whole(values, "label_font_size_px"),
        Whole(values, "label_outline_px"),
        Whole(values, "label_offset_px"));
}
