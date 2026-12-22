using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>A colour of the drawn terrain, one byte per channel.</summary>
public readonly record struct TerrainColour(byte Red, byte Green, byte Blue);

/// <summary>How the terrain is drawn, which only the presentation reads.</summary>
/// <param name="SubstrateColours">The colour of each substrate, by its id.</param>
/// <param name="RoadFieldCellMm">The distance between two samples of the road field.</param>
/// <param name="RoadFieldMarginMm">How far from the edge of a road the field keeps its distance.</param>
/// <param name="ColourMipmapIntervalFrames">One frame in this many, with colour mipmaps pending, goes to them.</param>
/// <param name="ColourMipmapRegionsPerFrameMax">Most regions whose colour mipmaps one such frame rebuilds.</param>
/// <param name="FrameRateMedianMinHz">The median frame rate the valley on screen must reach.</param>
/// <param name="FrameTimeP99MaxMs">The longest frame, at the 99th percentile, the valley on screen may take.</param>
public sealed record TerrainView(
    int RegionsPerFrameMax,
    int UploadsPerFrameMax,
    IReadOnlyDictionary<string, TerrainColour> SubstrateColours,
    int RoadFieldCellMm,
    int RoadFieldMarginMm,
    int FrameRateMedianMinHz,
    int FrameTimeP99MaxMs,
    TerrainColour RoadBuiltColour,
    TerrainColour RoadInWorksColour,
    int RoadPatternStepMm,
    int RoadEdgeWidthMm,
    int RoadTilesPerFrameMax,
    int ColourMipmapIntervalFrames,
    int ColourMipmapRegionsPerFrameMax,
    int RoadTilesResidentMax,
    double RoadInWorksFillOpacityFraction,
    double RoadInWorksEdgeOpacityFraction,
    double RoadEdgeShadeFraction,
    int RoadEdgeNoiseMm,
    int RoadNoiseWavelengthMm,
    double RoadSurfaceVariationFraction);

/// <summary>How the parameters of the drawn terrain are loaded from data/.</summary>
public static class TerrainViewBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "terrain_view";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/terrain_view/terrain_view.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    internal const string Colours = "substrate_colours";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>The coverage of the substrates, which presentation data reads from the simulation's.</summary>
    public static ICrossValidator Validator => new TerrainViewRules();

    private static TerrainView Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        var colours = new Dictionary<string, TerrainColour>();
        foreach (var item in entry.Value[Colours]!.AsArray())
        {
            var pair = item!.AsObject();
            colours[pair["substrate"]!.GetValue<string>()] = ColourOf(pair["colour"]!.GetValue<string>());
        }

        return new TerrainView(
            IntegerOf(entry.Value, "regions_per_frame_max"),
            IntegerOf(entry.Value, "uploads_per_frame_max"),
            colours,
            IntegerOf(entry.Value, "road_field_cell_mm"),
            IntegerOf(entry.Value, "road_field_margin_mm"),
            IntegerOf(entry.Value, "frame_rate_median_min_hz"),
            IntegerOf(entry.Value, "frame_time_p99_max_ms"),
            ColourOf(entry.Value["road_built_colour"]!.GetValue<string>()),
            ColourOf(entry.Value["road_in_works_colour"]!.GetValue<string>()),
            IntegerOf(entry.Value, "road_pattern_step_mm"),
            IntegerOf(entry.Value, "road_edge_width_mm"),
            IntegerOf(entry.Value, "road_tiles_per_frame_max"),
            IntegerOf(entry.Value, "colour_mipmap_interval_frames"),
            IntegerOf(entry.Value, "colour_mipmap_regions_per_frame_max"),
            0,
            0,
            0,
            0,
            0,
            0,
            0);
    }

    // The schema has bounded it; an integer may still be written as '2.0', which only decimal reads.
    private static int IntegerOf(JsonObject values, string name) => (int)values[name]!.GetValue<decimal>();

    // The schema only lets '#rrggbb' through.
    private static TerrainColour ColourOf(string text) => new(Channel(text, 1), Channel(text, 3), Channel(text, 5));

    private static byte Channel(string text, int start) =>
        byte.Parse(text.AsSpan(start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
}
