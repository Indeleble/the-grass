using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>How an irrigation ditch is drawn.</summary>
/// <param name="FieldCellMm">The distance between two samples of the field of the ditches.</param>
/// <param name="FieldMarginMm">How far from the drawn edge the field keeps its distance.</param>
/// <param name="BankSlopeRatio">How much the bank rises for each unit it runs.</param>
/// <param name="ToeInsetMm">How far inside the drawn edge the bank starts.</param>
/// <param name="RayStepsMax">Most steps one pixel takes down to the bank or the bottom.</param>
/// <param name="RayAdvanceMaxMm">Most one such step advances.</param>
/// <param name="TilesPerFrameMax">Most tiles of the field one frame uploads.</param>
/// <param name="TilesResidentMax">Most tiles of the field kept on the graphics card at once.</param>
/// <param name="ToeInsetWidthFraction">How far inside the edge the bank starts at most, as a fraction of the width.</param>
/// <param name="RayAdvanceWidthFraction">Most one step advances, as a fraction of the width.</param>
public sealed record DitchView(
    int FieldCellMm,
    int FieldMarginMm,
    double BankSlopeRatio,
    int ToeInsetMm,
    int RayStepsMax,
    int RayAdvanceMaxMm,
    int TilesPerFrameMax,
    int TilesResidentMax,
    double ToeInsetWidthFraction,
    double RayAdvanceWidthFraction)
{
    internal const string FieldCellKey = "ditch_field_cell_mm";

    internal static DitchView From(JsonObject values)
    {
        // The schema has bounded them; an integer may still be written as '2.0', which only decimal reads.
        int Whole(string name) => (int)values[name]!.GetValue<decimal>();
        double Fraction(string name) => (double)values[name]!.GetValue<decimal>();

        return new DitchView(
            Whole(FieldCellKey),
            Whole("ditch_field_margin_mm"),
            Fraction("ditch_bank_slope_ratio"),
            Whole("ditch_toe_inset_mm"),
            Whole("ditch_ray_steps_max"),
            Whole("ditch_ray_advance_max_mm"),
            Whole("ditch_tiles_per_frame_max"),
            Whole("ditch_tiles_resident_max"),
            Fraction("ditch_toe_inset_width_fraction"),
            Fraction("ditch_ray_advance_width_fraction"));
    }

    // What the migration from version 6 writes: the values of the base game when the ditches came, frozen here because
    // the migration must give the same result whatever data/ says later. Not balance: the look of the ditches.
    internal static void AddBaseLook(JsonObject view)
    {
        view["ditch_bank_slope_ratio"] = 2m;
        view["ditch_toe_inset_mm"] = 150m;
        view[FieldCellKey] = 250m;
        view["ditch_field_margin_mm"] = 1000m;
        view["ditch_ray_steps_max"] = 64m;
        view["ditch_ray_advance_max_mm"] = 100m;
        view["ditch_tiles_per_frame_max"] = 2m;
        view["ditch_tiles_resident_max"] = 512m;
    }

    // Frozen for the same reason, with the values of the base game when version 8 came.
    internal static void AddBaseWidthFractions(JsonObject view)
    {
        view["ditch_toe_inset_width_fraction"] = 0.3m;
        view["ditch_ray_advance_width_fraction"] = 0.25m;
    }
}
