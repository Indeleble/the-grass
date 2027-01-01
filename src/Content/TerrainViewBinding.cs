using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>A colour of the drawn terrain, one byte per channel.</summary>
public readonly record struct TerrainColour(byte Red, byte Green, byte Blue);

/// <summary>How the terrain is drawn, which only the presentation reads.</summary>
/// <param name="RegionsPerFrameMax">Most regions of relief and substrate that one frame sends to the terrain.</param>
/// <param name="UploadsPerFrameMax">Most uploads in all of those regions that one frame makes.</param>
/// <param name="SubstrateColours">The colour of each substrate, by its id.</param>
/// <param name="RoadFieldCellMm">The distance between two samples of the road field.</param>
/// <param name="RoadFieldMarginMm">How far from the edge of a road the field keeps its distance.</param>
/// <param name="ColourMipmapIntervalFrames">One frame in this many, with colour mipmaps pending, goes to them.</param>
/// <param name="ColourMipmapRegionsPerFrameMax">Most regions whose colour mipmaps one such frame rebuilds.</param>
/// <param name="FrameRateMedianMinHz">The median frame rate the valley on screen must reach.</param>
/// <param name="FrameTimeP99MaxMs">The longest frame, at the 99th percentile, the valley on screen may take.</param>
/// <param name="RoadBuiltColour">The colour of a built road.</param>
/// <param name="RoadEdgeWidthMm">The width of the edge of a road.</param>
/// <param name="RoadTilesPerFrameMax">Most road tiles one frame uploads.</param>
/// <param name="RoadTilesResidentMax">Most road tiles kept on the graphics card at once.</param>
/// <param name="RoadInWorksFillOpacityFraction">How opaque the fill of a road in works is: the ghost of the finished one.</param>
/// <param name="RoadInWorksEdgeOpacityFraction">How opaque the edge of a road in works is.</param>
/// <param name="RoadEdgeShadeFraction">How bright the edge of a road is, against its fill.</param>
/// <param name="RoadEdgeNoiseMm">How far the irregular edge of a road strays from its line.</param>
/// <param name="RoadNoiseWavelengthMm">The wavelength of the noise of the edge and of the earth.</param>
/// <param name="RoadSurfaceVariationFraction">How much the tone of the earth of a road varies.</param>
/// <param name="Grass">How the grass is painted on the terrain.</param>
/// <param name="Footbridge">How the footbridges are drawn.</param>
/// <param name="Dug">How what has been dug is drawn.</param>
/// <param name="SunShadow">How finely the shadows of the sun are drawn.</param>
/// <param name="Ditch">How irrigation ditches are drawn.</param>
public sealed record TerrainView(
    int RegionsPerFrameMax,
    int UploadsPerFrameMax,
    IReadOnlyDictionary<string, TerrainColour> SubstrateColours,
    int RoadFieldCellMm,
    int RoadFieldMarginMm,
    int FrameRateMedianMinHz,
    int FrameTimeP99MaxMs,
    TerrainColour RoadBuiltColour,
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
    double RoadSurfaceVariationFraction,
    GrassView Grass,
    FootbridgeView Footbridge,
    DugView Dug,
    SunShadowView SunShadow,
    DitchView Ditch);

/// <summary>How finely the shadows of the sun are drawn, which is most of what they cost.</summary>
/// <param name="Cascades">How many shadow maps share the distance: one, two or four.</param>
/// <param name="AtlasSidePx">The side of the texture that holds them all.</param>
public sealed record SunShadowView(int Cascades, int AtlasSidePx);

/// <summary>How a footbridge is drawn.</summary>
/// <param name="DeckThicknessMm">From the top of the deck down to its underside.</param>
/// <param name="PierSideMm">The side of the square of a pillar.</param>
/// <param name="DeckLiftMm">How far over the heights of its nodes the deck is drawn, so that the ground that reaches them
/// does not hide it. Only drawing: the simulation does not know it.</param>
/// <param name="Colour">The colour of its wood.</param>
public sealed record FootbridgeView(int DeckThicknessMm, int PierSideMm, int DeckLiftMm, TerrainColour Colour);

/// <summary>How what has been dug is drawn: along the line of the order, not by cells.</summary>
/// <param name="FieldCellMm">The distance between two samples of the field of what has been dug.</param>
/// <param name="FieldMarginMm">How far from the drawn edge the field keeps its distance.</param>
/// <param name="BankSlopeRatio">How much the bank rises for each unit it runs.</param>
/// <param name="ToeInsetMm">How far inside the drawn edge the bank starts.</param>
/// <param name="RayStepsMax">Most steps one pixel takes down to the bank or the bottom.</param>
/// <param name="FillRadiusCells">How far the undug ground of a cell is looked for around it.</param>
/// <param name="FillChunksPerFrameMax">Most chunks whose undug ground one frame fills again.</param>
/// <param name="TilesPerFrameMax">Most tiles of the field one frame uploads.</param>
/// <param name="TilesResidentMax">Most tiles of the field kept on the graphics card at once.</param>
/// <param name="GroundColour">The colour of the bank and of the bottom.</param>
public sealed record DugView(
    int FieldCellMm,
    int FieldMarginMm,
    double BankSlopeRatio,
    int ToeInsetMm,
    int RayStepsMax,
    int FillRadiusCells,
    int FillChunksPerFrameMax,
    int TilesPerFrameMax,
    int TilesResidentMax,
    TerrainColour GroundColour);

/// <summary>A point of the curve from the green cover of a cell to the strength of its colour.</summary>
/// <param name="HFraction">The green cover of the cell, h.</param>
/// <param name="StrengthFraction">How strong the grass colour is at that cover.</param>
public sealed record GrassStrengthPoint(double HFraction, double StrengthFraction);

/// <summary>How the grass is painted on the terrain.</summary>
/// <param name="GreenColour">The colour of green grass.</param>
/// <param name="ParchedColour">The colour of parched grass.</param>
/// <param name="StrengthCurve">From h to the strength of the colour, in increasing h.</param>
/// <param name="RegionsPerFrameMax">Most regions whose greenness one frame sends to the terrain.</param>
/// <param name="UploadsPerFrameMax">Most greenness uploads in all of them that one frame makes.</param>
public sealed record GrassView(
    TerrainColour GreenColour,
    TerrainColour ParchedColour,
    IReadOnlyList<GrassStrengthPoint> StrengthCurve,
    int RegionsPerFrameMax,
    int UploadsPerFrameMax);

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
    internal const string GrassCurve = "grass_strength_curve";
    internal const string CurveH = "h_fraction";

    // What the migration from version 1 writes: the values of the base game when version 2 came, frozen here because
    // the migration must give the same result whatever data/ says later. Not balance: the look of the roads.
    private static readonly (string Key, decimal Value)[] VersionTwoRoadValues =
    [
        ("road_tiles_resident_max", 1024m),
        ("road_in_works_fill_opacity_fraction", 0.35m),
        ("road_in_works_edge_opacity_fraction", 0.75m),
        ("road_edge_shade_fraction", 0.75m),
        ("road_edge_noise_mm", 120m),
        ("road_noise_wavelength_mm", 600m),
        ("road_surface_variation_fraction", 0.2m),
    ];

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, Migrations(), Typed);

    /// <summary>The coverage of the substrates, which presentation data reads from the simulation's.</summary>
    public static ICrossValidator Validator => new TerrainViewRules();

    // Version 2 (023b-0): a road in works is the ghost of the finished one, so its colour and the pattern go; the
    // values of the drawn road arrive with those of the base game, which a mod of version 1 did not know.
    // Version 3 (vegetacion 030b): the look of the grass arrives, again with the values of the base game.
    // Version 4 (caminos 037): the look of the footbridges arrives, likewise.
    // Version 5 (suavizado 005): the look of what has been dug arrives, likewise.
    // Version 6 (render 046): how finely the shadows of the sun are drawn arrives, likewise.
    // Version 7 (obras-hidraulicas 017b): the look of the irrigation ditches arrives, likewise.
    // Version 8 (obras-hidraulicas 045a): the measures that follow the width of a narrow ditch arrive, likewise.
    // Version 9 (caminos 045): how far over its nodes the deck of a footbridge is drawn arrives, likewise.
    private static SchemaMigrations Migrations()
    {
        var migrations = new SchemaMigrations(9);
        migrations.Register(1, tree =>
        {
            foreach (var view in ViewsOf(tree))
            {
                view.Remove("road_in_works_colour");
                view.Remove("road_pattern_step_mm");
                foreach (var (key, value) in VersionTwoRoadValues)
                {
                    view[key] = value;
                }
            }
        });
        migrations.Register(2, tree =>
        {
            foreach (var view in ViewsOf(tree))
            {
                AddVersionThreeGrass(view);
            }
        });
        migrations.Register(3, tree =>
        {
            foreach (var view in ViewsOf(tree))
            {
                AddVersionFourFootbridge(view);
            }
        });
        migrations.Register(4, tree =>
        {
            foreach (var view in ViewsOf(tree))
            {
                AddVersionFiveDug(view);
            }
        });
        migrations.Register(5, tree =>
        {
            foreach (var view in ViewsOf(tree))
            {
                // Frozen for the same reason as the road values of version 2.
                view["sun_shadow_cascades"] = 4m;
                view["sun_shadow_atlas_side_px"] = 2048m;
            }
        });
        migrations.Register(6, tree =>
        {
            foreach (var view in ViewsOf(tree))
            {
                DitchView.AddBaseLook(view);
            }
        });
        migrations.Register(7, tree =>
        {
            foreach (var view in ViewsOf(tree))
            {
                DitchView.AddBaseWidthFractions(view);
            }
        });
        migrations.Register(8, AddVersionNineDeckLift);
        return migrations;
    }

    // Whatever is not the shape of the old version is left as it is, for validation to name it.
    private static IEnumerable<JsonObject> ViewsOf(JsonNode tree) =>
        (tree[Name] as JsonArray ?? []).OfType<JsonObject>();

    // Frozen here for the same reason as the road values of version 2.
    private static void AddVersionThreeGrass(JsonObject view)
    {
        view["grass_green_colour"] = "#5f8a3a";
        view["grass_parched_colour"] = "#c2ad68";
        view[GrassCurve] = new JsonArray(
            VersionThreePoint(0m, 0m),
            VersionThreePoint(0.12m, 0.45m),
            VersionThreePoint(0.37m, 0.75m),
            VersionThreePoint(1m, 1m));
        view["grass_regions_per_frame_max"] = 2m;
        view["grass_uploads_per_frame_max"] = 32m;
    }

    private static JsonObject VersionThreePoint(decimal h, decimal strength) =>
        new() { [CurveH] = h, ["strength_fraction"] = strength };

    // Frozen here for the same reason as the road values of version 2.
    private static void AddVersionFourFootbridge(JsonObject view)
    {
        view["footbridge_deck_thickness_mm"] = 150m;
        view["footbridge_pier_side_mm"] = 200m;
        view["footbridge_colour"] = "#8b6b45";
    }

    // Frozen here for the same reason as the road values of version 2.
    private static void AddVersionNineDeckLift(JsonNode tree)
    {
        foreach (var view in ViewsOf(tree))
        {
            view["footbridge_deck_lift_mm"] = 10m;
        }
    }

    // Frozen here for the same reason as the road values of version 2.
    private static void AddVersionFiveDug(JsonObject view)
    {
        view["dug_bank_slope_ratio"] = 1m;
        view["dug_toe_inset_mm"] = 300m;
        view["dug_field_cell_mm"] = 500m;
        view["dug_field_margin_mm"] = 6000m;
        view["dug_ray_steps_max"] = 32m;
        view["dug_fill_radius_cells"] = 8m;
        view["dug_fill_chunks_per_frame_max"] = 4m;
        view["dug_tiles_per_frame_max"] = 2m;
        view["dug_tiles_resident_max"] = 512m;
        view["dug_ground_colour"] = "#5c4a33";
    }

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
            IntegerOf(entry.Value, "road_edge_width_mm"),
            IntegerOf(entry.Value, "road_tiles_per_frame_max"),
            IntegerOf(entry.Value, "colour_mipmap_interval_frames"),
            IntegerOf(entry.Value, "colour_mipmap_regions_per_frame_max"),
            IntegerOf(entry.Value, "road_tiles_resident_max"),
            FractionOf(entry.Value, "road_in_works_fill_opacity_fraction"),
            FractionOf(entry.Value, "road_in_works_edge_opacity_fraction"),
            FractionOf(entry.Value, "road_edge_shade_fraction"),
            IntegerOf(entry.Value, "road_edge_noise_mm"),
            IntegerOf(entry.Value, "road_noise_wavelength_mm"),
            FractionOf(entry.Value, "road_surface_variation_fraction"),
            GrassOf(entry.Value),
            FootbridgeOf(entry.Value),
            DugOf(entry.Value),
            new SunShadowView(
                IntegerOf(entry.Value, "sun_shadow_cascades"),
                IntegerOf(entry.Value, "sun_shadow_atlas_side_px")),
            DitchView.From(entry.Value));
    }

    private static FootbridgeView FootbridgeOf(JsonObject values) => new(
        IntegerOf(values, "footbridge_deck_thickness_mm"),
        IntegerOf(values, "footbridge_pier_side_mm"),
        IntegerOf(values, "footbridge_deck_lift_mm"),
        ColourOf(values["footbridge_colour"]!.GetValue<string>()));

    private static DugView DugOf(JsonObject values) => new(
        IntegerOf(values, "dug_field_cell_mm"),
        IntegerOf(values, "dug_field_margin_mm"),
        FractionOf(values, "dug_bank_slope_ratio"),
        IntegerOf(values, "dug_toe_inset_mm"),
        IntegerOf(values, "dug_ray_steps_max"),
        IntegerOf(values, "dug_fill_radius_cells"),
        IntegerOf(values, "dug_fill_chunks_per_frame_max"),
        IntegerOf(values, "dug_tiles_per_frame_max"),
        IntegerOf(values, "dug_tiles_resident_max"),
        ColourOf(values["dug_ground_colour"]!.GetValue<string>()));

    private static GrassView GrassOf(JsonObject values) => new(
        ColourOf(values["grass_green_colour"]!.GetValue<string>()),
        ColourOf(values["grass_parched_colour"]!.GetValue<string>()),
        values[GrassCurve]!.AsArray()
            .Select(point => point!.AsObject())
            .Select(point => new GrassStrengthPoint(
                FractionOf(point, CurveH), FractionOf(point, "strength_fraction")))
            .ToArray(),
        IntegerOf(values, "grass_regions_per_frame_max"),
        IntegerOf(values, "grass_uploads_per_frame_max"));

    private static double FractionOf(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();

    // The schema has bounded it; an integer may still be written as '2.0', which only decimal reads.
    private static int IntegerOf(JsonObject values, string name) => (int)values[name]!.GetValue<decimal>();

    // The schema only lets '#rrggbb' through.
    private static TerrainColour ColourOf(string text) => new(Channel(text, 1), Channel(text, 3), Channel(text, 5));

    private static byte Channel(string text, int start) =>
        byte.Parse(text.AsSpan(start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
}
