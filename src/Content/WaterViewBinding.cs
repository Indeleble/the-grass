using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>How the water is drawn, as its data file says it.</summary>
public sealed record WaterViewParameters(
    TerrainColour ShallowColour,
    TerrainColour DeepColour,
    double DeepColourDepthM,
    double ShallowOpacity,
    double DeepOpacity,
    double EdgeFadeDepthM,
    double DrawnMinDepthM,
    double SolverGpuBudgetMsPerFrame);

/// <summary>What the presentation needs to draw the water.</summary>
/// <param name="VisibleMinDepthM">The least depth that is seen as water, owned by hydrology.</param>
public sealed record WaterView(WaterViewParameters Parameters, double VisibleMinDepthM);

/// <summary>How the parameters of the drawn water are loaded from data/.</summary>
public static class WaterViewBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "water_view";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/water_view/water_view.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    private static WaterViewParameters Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        var values = entry.Value;
        return new WaterViewParameters(
            Colour(values, "shallow_colour"),
            Colour(values, "deep_colour"),
            Number(values, "deep_colour_depth_m"),
            Number(values, "shallow_opacity"),
            Number(values, "deep_opacity"),
            Number(values, "edge_fade_depth_m"),
            0,
            Number(values, "solver_gpu_budget_ms_per_frame"));
    }

    // Read as decimal so that '0.1' is exactly that text and not a nearby binary value, then widened.
    private static double Number(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();

    // The schema only lets '#rrggbb' through.
    private static TerrainColour Colour(JsonObject values, string name)
    {
        var channels = Convert.FromHexString(values[name]!.GetValue<string>().AsSpan(1));
        return new TerrainColour(channels[0], channels[1], channels[2]);
    }
}
