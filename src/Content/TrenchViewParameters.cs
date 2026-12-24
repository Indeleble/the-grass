using System.Text.Json.Nodes;
using static TheGrass.Content.PlanViewFields;

namespace TheGrass.Content;

/// <summary>How the texts of the terrain tool look, as the data file of the drawing tools says it.</summary>
public sealed record TrenchViewParameters(
    double WarningLiftM,
    double WarningPixelSizeRatio,
    int WarningFontSizePx,
    int WarningOutlinePx,
    int CursorOffsetPx,
    int CursorOutlinePx)
{
    internal static TrenchViewParameters Typed(JsonObject values) => new(
        Number(values, "warning_lift_m"),
        Number(values, "warning_pixel_size_ratio"),
        Whole(values, "warning_font_size_px"),
        Whole(values, "warning_outline_px"),
        Whole(values, "cursor_offset_px"),
        Whole(values, "cursor_outline_px"));
}
