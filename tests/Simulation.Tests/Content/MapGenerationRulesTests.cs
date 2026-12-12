using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>
/// The restrictions between the parameters of the terrain (generation F4; generacion-del-mapa 003). Each one is
/// accepted with equality and rejected one representable step past it, except V6 and V20, which reject equality.
/// </summary>
public sealed class MapGenerationRulesTests : IDisposable
{
    private const string Map = "world/map_generation/map_generation.jsonc";
    private const string Substrates = "world/substrates/substrates.jsonc";
    private const string Roads = "logistics/roads/limits.jsonc";
    private const string Types = "logistics/roads/types.jsonc";
    private const string Block = "technical_shape";

    // The slope of the road that crosses a bed is that of its type (story 027).
    private const string DirtRoadSlope = "dirt_road.max_slope_deg";

    private const double Step = 0.0001;
    private const double VolumeStep = 0.001;

    // Values the specification proposes, read here as the boundaries are computed from them.
    private const double ScarpSlopeDeg = 12;
    private const double TerraceStepM = 4;
    private const double TerraceWidthM = 250;

    // A steep and winding channel: the only way to bring the drop of V4 above the lowest allowed relief.
    private static readonly (string, double)[] Steep = [("min_channel_gradient", 0.005), ("max_sinuosity", 2.5)];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-rules-");

    public void Dispose() => _folder.Delete(recursive: true);

    public static TheoryData<string, Edge> Cases() => new()
    {
        { "V1", Boundary(
            "max_start_to_centre_distance_m", Round(400 + StartOffset()), -Step,
            ["max_channel_to_centre_distance_m = 400", "start_flat_radius_m = 60"]) },
        { "V2", Boundary("terrace_width_m", 180, -Step, ["start_flat_radius_m = 60", "finishing_blend_width_m = 30"]) },
        { "V3", Boundary("min_start_terrace_height_m", 5, Step, ["terrace_step_height_m = 4"]) },
        { "V4", Boundary("max_height_m", Round(Drop()), -Step, ["min_channel_gradient = 0.005"], Steep)
            with { AlsoAtEquality = ["V18"], AlsoPast = ["V18"] } },
        { "V5", Boundary(
            "min_hillside_width_m", Round(2000 - 710 - (3 * (ScarpWidth() + TerraceWidthM))), Step,
            ["map_size_m = 4000", "terrace_levels = 3"], [("terrace_levels", 3), ("max_outcrop_to_start_distance_m", 900)]) },
        { "V6", Boundary("max_natural_slope_deg", 20, -Step, ["min_scarp_slope_deg = 20"], [("min_scarp_slope_deg", 20)]) },
        { "V7", Boundary("max_natural_slope_deg", 22, Step, ["max_walkable_slope_deg = 22"], [("max_walkable_slope_deg", 22)]) },
        { "V9", Boundary(
            "max_pond_to_start_distance_m", Round(BedScarpWidth() + TerraceWidthM - 90), -Step,
            ["terrace_width_m = 250"]) },
        { "V10", Boundary(
            "max_outcrop_to_start_distance_m", Round(2 * (TerraceWidthM + ScarpWidth())), -Step,
            ["terrace_levels = 2", "terrace_width_m = 250"]) },
        { "V12", Boundary(
            "max_crossing_bank_slope_deg", 5, Step, ["dirt_road.max_slope_deg = 5"], [(DirtRoadSlope, 5)]) },
        { "V13", Boundary("min_river_to_corner_distance_m", 310, -Step, ["floodplain_width_m = 250"]) },
        { "V14", Boundary("channel_width_m", 3, -Step, ["channel_width_m = 2.9999"]) },
        { "V14", Boundary("max_wadi_width_m", 4, -Step, ["max_wadi_width_m = 3.9999"]) },
        { "V17", Boundary(
            "min_outcrop_volume_m3", 800, VolumeStep, ["min_start_outcrop_volume_m3 = 800"]) },
        { "V17", Boundary(
            "max_outcrop_volume_m3", 800, -VolumeStep, ["min_start_outcrop_volume_m3 = 800"]) },
        { "V18", Boundary("max_height_m", Round(1 + Drop()), -Step, ["pond_depth_m = 1"], Steep) },
        { "V18", Boundary(
            "max_height_m", Round(2.5 + Drop(floodplainHeightM: 0.5)), -Step, ["meander_depth_m = 3"],
            [.. Steep, ("meander_depth_m", 3), ("floodplain_height_above_channel_m", 0.5)]) },
        { "V25", Boundary(
            "tec_min_curve_radius_m", Round(310 + (2 * (ScarpWidth() + TerraceWidthM))), -Step,
            ["dry_bed_width_m = 120"]) },
        { "V26", Boundary(
            "tec_channel_margin_m", 56.5, Step, ["min_node_spacing_m = 2", "dry_bed_width_m = 120"]) },
        { "V27", Boundary("tec_noise_mask_ramp_m", 30, Step, ["finishing_blend_width_m = 30"]) },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Load_AtTheBoundary_MeetsTheRestriction(string rule, Edge boundary)
    {
        var broken = ErrorsOf([.. boundary.Setup, (boundary.Key, boundary.Accepted)]);

        Assert.DoesNotContain(rule, broken.Select(RuleOf));
        Assert.Equal(boundary.AlsoAtEquality, broken.Select(RuleOf));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Load_OneStepPastTheBoundary_IsRejectedNamingRuleAndValues(string rule, Edge boundary)
    {
        var past = Round(boundary.Accepted + boundary.Past);

        var broken = ErrorsOf([.. boundary.Setup, (boundary.Key, past)]);

        Assert.Equal(new[] { rule }.Concat(boundary.AlsoPast).Order(), broken.Select(RuleOf).Order());
        var error = broken.Single(found => RuleOf(found) == rule);
        Assert.Equal(MapGenerationBinding.DataPath, error.File);
        Assert.Contains($"{boundary.Key} = {Text(past)}", error.Reason, StringComparison.Ordinal);
        Assert.All(boundary.Named, named => Assert.Contains(named, error.Reason, StringComparison.Ordinal));
    }

    // CA-27: V19 is withdrawn; a channel deeper than it is wide opens its banks outwards.
    [Fact]
    public void Load_ADeepNarrowChannel_IsAccepted() =>
        Assert.Empty(ErrorsOf([("channel_depth_m", 1), ("channel_width_m", 3)]));

    // V6: a bank resting just on the angle of a soil is not safe.
    [Theory]
    [InlineData("21.9999", false)]
    [InlineData("22", true)]
    public void Load_NaturalSlopeAgainstTheBatterOfTheWeakestSoil_MustStayBelowIt(string naturalSlope, bool rejected)
    {
        var broken = ErrorsOf(
            [("max_natural_slope_deg", double.Parse(naturalSlope, CultureInfo.InvariantCulture))],
            batter: ("silt", 22));

        Assert.Equal(rejected ? ["V6"] : [], broken.Select(RuleOf));
        Assert.All(broken, error => Assert.Contains("silt", error.Reason, StringComparison.Ordinal));
    }

    // Terraforming, "Parameters": 90 degrees is only for rock.
    [Theory]
    [InlineData("clay", 89, false)]
    [InlineData("clay", 89.0001, true)]
    [InlineData("rock", 90, false)]
    public void Load_BatterAngleOfAWall_IsOnlyForRock(string substrate, double angle, bool rejected)
    {
        var errors = ErrorsOf([], (substrate, angle));

        Assert.Equal(rejected, errors.Any(error => error.Reason.Contains(substrate, StringComparison.Ordinal)));
    }

    // V20: a scarp of no height is no longer a step, so equality is rejected.
    [Theory]
    [InlineData(0.0001, false)]
    [InlineData(0, true)]
    public void Load_TerraceFallAgainstTheStep_MustStayBelowIt(double above, bool rejected)
    {
        var fall = Round(TerraceWidthM * Tan(1));

        var broken = ErrorsOf([("min_drainage_slope_deg", 1), ("terrace_step_height_m", Round(fall + above))]);

        Assert.Equal(rejected ? ["V20"] : [], broken.Select(RuleOf));
    }

    // V8 cannot be broken within the safe ranges (drainage up to 1 degree, flat and terrace from 1), so the
    // rejection is asked of the validator, past the schema.
    [Theory]
    [InlineData("max_start_slope_deg", 1, false)]
    [InlineData("max_start_slope_deg", 0.9999, true)]
    [InlineData("max_terrace_slope_deg", 1, false)]
    [InlineData("max_terrace_slope_deg", 0.9999, true)]
    public void Validate_FlatLessSteepThanTheDrainage_IsRejected(string key, double slope, bool rejected)
    {
        var rules = new MapGenerationRules();
        var tables = new Dictionary<string, ContentFile>(StringComparer.Ordinal)
        {
            [MapGenerationBinding.Name] = Edited(
                Map, [("min_drainage_slope_deg", 1), ("terrace_step_height_m", 8), (key, slope)]),
            [SubstrateBinding.Name] = Edited(Substrates, []),
            [RoadLimitsBinding.Name] = Edited(Roads, []),
            [RoadTypeBinding.Name] = Edited(Types, []),
        };

        var errors = rules.Validate(tables).ToList();

        Assert.Equal(rejected ? ["V8"] : [], errors.Select(RuleOf));
    }

    [Fact]
    public void BaseData_ProposedValues_MeetEveryRestriction()
    {
        Assert.Empty(ErrorsOf([]));
    }

    [Fact]
    public void BaseData_RoadLimits_HaveTheApprovedValues()
    {
        var content = DataFolderTests.LoadBaseGame();

        var table = (IContentTable<RoadLimitParameters>)content.Tables[RoadLimitsBinding.Name];

        var limits = table.Get(table.IdOf(RoadLimitsBinding.Name));
        Assert.Equal((30, 2), (limits.MaxWalkableSlopeDeg, limits.MinNodeSpacingM));
    }

    [Fact]
    public void BaseData_RoadLimits_DoNotRepeatTheSlopeOfTheDirtRoad()
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), Roads));

        Assert.DoesNotContain("max_road_slope_deg", text, StringComparison.Ordinal);
    }

    // The banks of the generated map are crossed with the dirt road as the mods leave it.
    [Fact]
    public void Load_ModThatLowersTheSlopeOfTheDirtRoadBelowTheBanks_IsLeftOut()
    {
        WriteBase([("max_crossing_bank_slope_deg", 10)], batter: null);
        Assert.True(JsoncReader.TryRead(
            "mod_a.jsonc", """[{ "id": "dirt_road", "max_slope_deg": 9 }]""", out var document, out var fault),
            fault?.ToString());
        var patch = new SourcedChange(
            RoadTypeBinding.Name, LayerOperation.Patch, new ContentFile("mod_a.jsonc", document), "/0");

        var loaded = Loader([new SourcedLayer("mod_a", [patch])]).LoadWithMods();

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.StartsWith("V12:", error.Reason, StringComparison.Ordinal);
    }

    private static Edge Boundary(
        string key, double accepted, double past, string[] named, params (string, double)[] setup) =>
        new(key, accepted, past, named, setup);

    // The derived widths of F4, with the proposed values.
    private static double ScarpWidth() => TerraceStepM / Tan(ScarpSlopeDeg);

    private static double BedScarpWidth(double floodplainHeightM = 1) =>
        (floodplainHeightM + TerraceStepM - 0.5) / Tan(ScarpSlopeDeg);

    private static double StartOffset() => 60 + BedScarpWidth() + 60 + 30;

    // The right side of V4 with the steep channel.
    private static double Drop(double floodplainHeightM = 1) =>
        (0.005 * 2.5 * Math.Sqrt(2) * 4000) + floodplainHeightM + (2 * TerraceStepM) + (TerraceWidthM * Tan(0.3));

    private static double Tan(double degrees) => Math.Tan(degrees * Math.PI / 180);

    private static double Round(double value) => Math.Round(value, 4);

    private static string Text(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string RuleOf(ContentError error) => error.Reason[..error.Reason.IndexOf(':', StringComparison.Ordinal)];

    private List<ContentError> ErrorsOf((string Key, double Value)[] edits, (string, double)? batter = null)
    {
        WriteBase(edits, batter);
        try
        {
            Loader().Load();
            return [];
        }
        catch (ContentLoadException failure)
        {
            return [.. failure.Errors];
        }
    }

    private static bool IsRoadLimit(string key) => key is "max_walkable_slope_deg" or "min_node_spacing_m";

    private void WriteBase((string Key, double Value)[] edits, (string, double)? batter)
    {
        Write(Map, edits, batter: null);
        Write(Substrates, [], batter);
        Write(SpeciesBinding.DataPath, [], batter: null);
        Write(WorldTimeBinding.DataPath, [], batter: null);
        Write(Roads, edits.Where(edit => IsRoadLimit(edit.Key)).ToArray(), batter: null);
        Write(Types, edits.Where(edit => edit.Key == DirtRoadSlope).ToArray(), batter: null);
    }

    private ContentLoader Loader(IReadOnlyList<SourcedLayer>? mods = null) => new(
        _folder.FullName, [SubstrateBinding.Table, SpeciesBinding.Table, RoadTypeBinding.Table], [], mods,
        [MapGenerationBinding.Parameters, RoadLimitsBinding.Parameters, WorldTimeBinding.Parameters]);

    private void Write(string relative, (string Key, double Value)[] edits, (string, double)? batter)
    {
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(relative, ".schema.json");
        File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        File.WriteAllText(target, EditedRoot(relative, edits, batter).ToJsonString());
    }

    private static ContentFile Edited(string relative, (string Key, double Value)[] edits)
    {
        var text = EditedRoot(relative, edits, batter: null).ToJsonString();
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return new ContentFile(relative, document);
    }

    private static JsonObject EditedRoot(string relative, (string Key, double Value)[] edits, (string, double)? batter)
    {
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative)), null, options)!
            .AsObject();
        foreach (var (key, value) in edits)
        {
            if (relative == Types)
            {
                root[RoadTypeBinding.Name]![0]!["max_slope_deg"] = JsonValue.Create((decimal)Round(value));
            }
            else if (relative == Map || relative == Roads)
            {
                ObjectHolding(root, key)[key] = JsonValue.Create((decimal)Round(value));
            }
        }

        if (batter is var (substrate, angle))
        {
            root["substrates"]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == substrate)!
                ["max_batter_angle_deg"] = JsonValue.Create((decimal)angle);
        }

        return root;
    }

    private static JsonObject ObjectHolding(JsonObject root, string key)
    {
        if (key.StartsWith("tec_", StringComparison.Ordinal))
        {
            return root[Block]!.AsObject();
        }

        // A road limit is not a key of the map: it is left where the load of the map will not read it.
        return root.ContainsKey(key) ? root : new JsonObject();
    }

    /// <summary>A boundary: the value that meets a restriction with equality and the way past it.</summary>
    public sealed record Edge(string Key, double Accepted, double Past, string[] Named, (string, double)[] Setup)
    {
        /// <summary>Other restrictions the accepted value cannot meet.</summary>
        public string[] AlsoAtEquality { get; init; } = [];

        public string[] AlsoPast { get; init; } = [];
    }
}
