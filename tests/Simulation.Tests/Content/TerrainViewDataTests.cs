using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The parameters of the drawn terrain, written as data (render-del-terreno-y-camara 015b).</summary>
public sealed class TerrainViewDataTests : IDisposable
{
    private static readonly string[] Substrates = ["rock", "gravel", "sand", "silt", "clay"];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-terrain-view-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_TerrainView_HasTheCapsAndAColourPerSubstrate()
    {
        var view = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(2, view.RegionsPerFrameMax);
        Assert.Equal(32, view.UploadsPerFrameMax);
        Assert.Equal(Substrates.Order(StringComparer.Ordinal), view.SubstrateColours.Keys.Order(StringComparer.Ordinal));
    }

    // CA-H022-7
    [Fact]
    public void BaseData_TerrainView_HasTheResolutionAndTheMarginOfTheRoadField()
    {
        var view = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(500, view.RoadFieldCellMm);
        Assert.Equal(2_000, view.RoadFieldMarginMm);
    }

    // CA-H019c-1
    [Fact]
    public void BaseData_TerrainView_HasTheFrameBudget()
    {
        var view = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(60, view.FrameRateMedianMinHz);
        Assert.Equal(25, view.FrameTimeP99MaxMs);
    }

    // CA-H019c-1
    [Theory]
    [InlineData("frame_rate_median_min_hz")]
    [InlineData("frame_time_p99_max_ms")]
    public void Load_FrameBudgetThatIsNotPositive_IsRejectedNamingIt(string cap)
    {
        var error = Assert.Single(Failure(Write(zeroed: cap)).Errors);

        Assert.Equal(cap, error.Key.Split('.').Last());
    }

    // CA-H019c-1
    [Theory]
    [InlineData("frame_rate_median_min_hz")]
    [InlineData("frame_time_p99_max_ms")]
    public void Load_FrameBudgetThatIsMissing_IsRejectedNamingIt(string cap)
    {
        var error = Assert.Single(Failure(Write(missing: cap)).Errors);

        Assert.Contains(cap, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-H037-1-5
    [Fact]
    public void BaseData_TerrainView_HasThePaceOfTheColourMipmaps()
    {
        var view = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(8, view.ColourMipmapIntervalFrames);
        Assert.Equal(1, view.ColourMipmapRegionsPerFrameMax);
    }

    // CA-H037-1-5
    [Fact]
    public void Load_ColourMipmapIntervalChangedInData_IsWhatTheViewReads()
    {
        var copy = Directory.CreateTempSubdirectory("thegrass-data-copy-");
        try
        {
            CopyFolder(DataFolderTests.Find(), copy.FullName);
            var path = Path.Combine(copy.FullName, TerrainViewBinding.DataPath);
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"colour_mipmap_interval_frames\": 8", "\"colour_mipmap_interval_frames\": 5", StringComparison.Ordinal));

            var view = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(copy.FullName));

            Assert.Equal(5, view.ColourMipmapIntervalFrames);
        }
        finally
        {
            copy.Delete(recursive: true);
        }
    }

    // CA-H037-1-5: an interval of 1 would send every frame to the mipmaps, and none to the chunks.
    [Theory]
    [InlineData("colour_mipmap_interval_frames", 1)]
    [InlineData("colour_mipmap_interval_frames", 0)]
    [InlineData("colour_mipmap_regions_per_frame_max", 0)]
    public void Load_ColourMipmapPaceBelowItsMinimum_IsRejectedNamingIt(string name, int value)
    {
        var error = Assert.Single(Failure(Write(mipmapOverride: (name, value))).Errors);

        Assert.Equal(name, error.Key.Split('.').Last());
    }

    // CA-H023a-5, CA-H023b0-1 and CA-H023b0-1b
    [Fact]
    public void BaseData_TerrainView_HasTheRoadDrawing()
    {
        var view = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(new TerrainColour(0x78, 0x5e, 0x42), view.RoadBuiltColour);
        Assert.Equal(150, view.RoadEdgeWidthMm);
        Assert.Equal(2, view.RoadTilesPerFrameMax);
        Assert.Equal(1_024, view.RoadTilesResidentMax);
        Assert.Equal(0.35, view.RoadInWorksFillOpacityFraction);
        Assert.Equal(0.75, view.RoadInWorksEdgeOpacityFraction);
        Assert.Equal(0.75, view.RoadEdgeShadeFraction);
        Assert.Equal(120, view.RoadEdgeNoiseMm);
        Assert.Equal(600, view.RoadNoiseWavelengthMm);
        Assert.Equal(0.2, view.RoadSurfaceVariationFraction);
    }

    // CA-H023a-5
    [Theory]
    [InlineData("road_edge_width_mm")]
    [InlineData("road_tiles_per_frame_max")]
    [InlineData("road_tiles_resident_max")]
    [InlineData("road_edge_noise_mm")]
    [InlineData("road_noise_wavelength_mm")]
    public void Load_RoadNumberThatIsNotPositive_IsRejectedNamingIt(string name)
    {
        var error = Assert.Single(Failure(Write(zeroed: name)).Errors);

        Assert.Equal(name, error.Key.Split('.').Last());
    }

    // CA-H023b0-3: the indirection keeps 'layer + 1' in a 16-bit float, exact up to 2048.
    [Theory]
    [InlineData("road_tiles_resident_max", "2048")]
    [InlineData("road_in_works_fill_opacity_fraction", "1.5")]
    [InlineData("road_in_works_edge_opacity_fraction", "-0.1")]
    [InlineData("road_edge_shade_fraction", "1.5")]
    [InlineData("road_surface_variation_fraction", "1.5")]
    public void Load_RoadValueOutOfItsRange_IsRejectedNamingIt(string name, string value)
    {
        var error = Assert.Single(Failure(Write(set: (name, value))).Errors);

        Assert.Equal(name, error.Key.Split('.').Last());
    }

    // CA-H023b0-3: the bounds themselves are allowed.
    [Theory]
    [InlineData("road_tiles_resident_max", "1")]
    [InlineData("road_tiles_resident_max", "2047")]
    [InlineData("road_in_works_fill_opacity_fraction", "0")]
    [InlineData("road_edge_shade_fraction", "1")]
    public void Load_RoadValueAtTheBoundOfItsRange_IsAccepted(string name, string value)
    {
        Write(set: (name, value));

        Assert.Null(Record.Exception(Load));
    }

    // CA-H023a-5
    [Theory]
    [InlineData("road_edge_width_mm")]
    [InlineData("road_tiles_per_frame_max")]
    [InlineData("road_built_colour")]
    [InlineData("road_tiles_resident_max")]
    [InlineData("road_in_works_fill_opacity_fraction")]
    [InlineData("road_in_works_edge_opacity_fraction")]
    [InlineData("road_edge_shade_fraction")]
    [InlineData("road_edge_noise_mm")]
    [InlineData("road_noise_wavelength_mm")]
    [InlineData("road_surface_variation_fraction")]
    public void Load_RoadValueThatIsMissing_IsRejectedNamingIt(string name)
    {
        var error = Assert.Single(Failure(Write(missing: name)).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-H023a-5
    [Fact]
    public void Load_RoadColourBadlyWritten_IsRejectedNamingIt()
    {
        var error = Assert.Single(Failure(Write(badColour: "road_built_colour")).Errors);

        Assert.Equal("road_built_colour", error.Key.Split('.').Last());
    }

    // CA-H023b0-2: the pattern and the colour in works are gone.
    [Theory]
    [InlineData("road_pattern_step_mm", "1000")]
    [InlineData("road_in_works_colour", "\"#b89a5c\"")]
    public void Load_RemovedRoadValueInVersionTwo_IsRejectedNamingIt(string name, string value)
    {
        var error = Assert.Single(Failure(Write(extra: (name, value))).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-H023b0-2: a whole file of version 1, as the base game shipped it before 023b-0, is migrated.
    [Fact]
    public void Load_VersionOne_IsMigratedWithTheNewRoadValuesOfTheBaseGame()
    {
        WriteVersionOne();

        var view = BaseGameContent.TerrainView(LoadWithPresentation());

        Assert.Equal(new TerrainColour(0x8a, 0x84, 0x7a), view.RoadBuiltColour);
        Assert.Equal(150, view.RoadEdgeWidthMm);
        Assert.Equal(1_024, view.RoadTilesResidentMax);
        Assert.Equal(0.35, view.RoadInWorksFillOpacityFraction);
        Assert.Equal(0.75, view.RoadInWorksEdgeOpacityFraction);
        Assert.Equal(0.75, view.RoadEdgeShadeFraction);
        Assert.Equal(120, view.RoadEdgeNoiseMm);
        Assert.Equal(600, view.RoadNoiseWavelengthMm);
        Assert.Equal(0.2, view.RoadSurfaceVariationFraction);
    }

    // CA-H023b0-2: the migration leaves a badly written file to validation, which names what is wrong.
    [Fact]
    public void Load_VersionOneWithAnEntryThatIsNotAnObject_IsRejectedNamingTheType()
    {
        CopyDependencies();
        WriteData("""{ "$schema": "terrain_view.schema.json", "schema_version": 1, "terrain_view": [7] }""");

        var error = Assert.Single(Failure(TerrainViewBinding.DataPath).Errors);

        Assert.Contains("\"object\"", error.Reason, StringComparison.Ordinal);
        Assert.DoesNotContain("failed", error.Reason, StringComparison.Ordinal);
    }

    // CA-H023b0-2: a list that is not a list is left to validation too, not to a failed migration.
    [Fact]
    public void Load_VersionOneWhoseListIsNotAList_IsRejectedNamingTheType()
    {
        CopyDependencies();
        WriteData("""{ "$schema": "terrain_view.schema.json", "schema_version": 1, "terrain_view": {} }""");

        var error = Assert.Single(Failure(TerrainViewBinding.DataPath).Errors);

        Assert.Contains("\"array\"", error.Reason, StringComparison.Ordinal);
        Assert.DoesNotContain("failed", error.Reason, StringComparison.Ordinal);
    }

    // CA-H023b0-2: a mod brings changes without a version, which are not migrated (ADR-0007);
    // a patch with a key removed in version 2 leaves the mod out, naming the key.
    [Fact]
    public void LoadWithMods_PatchWithTheRemovedColourInWorks_LeavesTheModOutNamingIt()
    {
        Write();
        var patch = ModChange("""{ "id": "default", "road_in_works_colour": "#ff0000" }""");

        var loaded = new ContentLoader(_folder.FullName, [SubstrateBinding.Table, TerrainViewBinding.Table], [TerrainViewBinding.Validator], [new SourcedLayer("mod_a", [patch])], [WaterCoreBinding.Parameters]).LoadWithMods();

        var rejected = Assert.Single(loaded.WithError);
        Assert.Contains(rejected.Errors, error => (error.Key + error.Reason).Contains("road_in_works_colour", StringComparison.Ordinal));
    }

    [Fact]
    public void BaseData_TerrainView_StaysOutOfTheHashOfTheContent()
    {
        var loaded = BaseGameContent.LoadWithPresentation(DataFolderTests.Find());

        Assert.DoesNotContain(TerrainViewBinding.Name, loaded.Content.Tables.Keys);
        Assert.Contains(TerrainViewBinding.Name, loaded.Presentation.Tables.Keys);
    }

    [Fact]
    public void Load_SubstrateWithoutColour_IsRejectedNamingIt()
    {
        var error = Assert.Single(Failure(Write(colours: Colours(Substrates.Take(4)))).Errors);

        Assert.Contains("clay", error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_ColourOfAnUnknownSubstrate_IsRejectedNamingIt()
    {
        var error = Assert.Single(Failure(Write(colours: Colours(Substrates.Append("lava")))).Errors);

        Assert.Contains("lava", error.Reason, StringComparison.Ordinal);
    }

    // CA-H028a-5
    [Fact]
    public void Load_SubstrateWithTwoColours_IsRejectedNamingIt()
    {
        var error = Assert.Single(Failure(Write(colours: Colours(Substrates.Append("sand")))).Errors);

        Assert.Contains("'sand'", error.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("regions_per_frame_max")]
    [InlineData("uploads_per_frame_max")]
    [InlineData("road_field_cell_mm")]
    [InlineData("road_field_margin_mm")]
    public void Load_CapThatIsNotPositive_IsRejectedNamingIt(string cap)
    {
        var error = Assert.Single(Failure(Write(zeroed: cap)).Errors);

        Assert.Equal(cap, error.Key.Split('.').Last());
    }

    // CA-030b-1
    [Fact]
    public void BaseData_TerrainView_HasTheLookOfTheGrass()
    {
        var grass = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find())).Grass;

        Assert.Equal(new TerrainColour(0x5f, 0x8a, 0x3a), grass.GreenColour);
        Assert.Equal(new TerrainColour(0xc2, 0xad, 0x68), grass.ParchedColour);
        Assert.Equal(
            [new(0, 0), new(0.12, 0.45), new(0.37, 0.75), new GrassStrengthPoint(1, 1)],
            grass.StrengthCurve);
        Assert.Equal(2, grass.RegionsPerFrameMax);
        Assert.Equal(32, grass.UploadsPerFrameMax);
    }

    // CA-030b-1: its own quota and cap, apart from those of the relief and the substrate.
    [Fact]
    public void Load_GrassQuotaAndCap_AreReadApartFromThoseOfTheRelief()
    {
        Write(set: ("grass_regions_per_frame_max", "3"));
        var regions = BaseGameContent.TerrainView(LoadWithPresentation());
        Write(set: ("grass_uploads_per_frame_max", "7"));
        var uploads = BaseGameContent.TerrainView(LoadWithPresentation());

        Assert.Equal((3, 2), (regions.Grass.RegionsPerFrameMax, regions.RegionsPerFrameMax));
        Assert.Equal((7, 32), (uploads.Grass.UploadsPerFrameMax, uploads.UploadsPerFrameMax));
    }

    // CA-030b-2
    [Theory]
    [InlineData("grass_green_colour")]
    [InlineData("grass_parched_colour")]
    public void Load_GrassColourBadlyWritten_IsRejectedNamingFileAndField(string name)
    {
        var error = Assert.Single(Failure(Write(badColour: name)).Errors);

        AssertNames(error, name);
    }

    // CA-030b-2
    [Theory]
    [InlineData("grass_regions_per_frame_max", "0")]
    [InlineData("grass_uploads_per_frame_max", "0")]
    public void Load_GrassCapOutOfRange_IsRejectedNamingFileAndField(string name, string value)
    {
        var error = Assert.Single(Failure(Write(set: (name, value))).Errors);

        AssertNames(error, name);
    }

    // CA-030b-2
    [Theory]
    [InlineData("h_fraction", "[[0, 0], [1.5, 1]]")]
    [InlineData("h_fraction", "[[-0.1, 0], [1, 1]]")]
    [InlineData("strength_fraction", "[[0, 0], [1, 1.5]]")]
    [InlineData("strength_fraction", "[[0, -0.1], [1, 1]]")]
    [InlineData("grass_strength_curve", "[[0, 0]]")]
    [InlineData("grass_strength_curve", "[]")]
    public void Load_GrassCurveOutOfShape_IsRejectedNamingFileAndField(string field, string points)
    {
        var error = Assert.Single(Failure(Write(curve: points)).Errors);

        AssertNames(error, field);
    }

    // CA-030b-2: the order, which the schema cannot write, is checked on load.
    [Theory]
    [InlineData("[[0.5, 0], [0.2, 1]]")]
    [InlineData("[[0.5, 0], [0.5, 1]]")]
    [InlineData("[[0, 0], [0.8, 0.5], [0.3, 1]]")]
    public void Load_GrassCurveOutOfOrder_IsRejectedNamingFileAndField(string points)
    {
        var error = Assert.Single(Failure(Write(curve: points)).Errors);

        AssertNames(error, "h_fraction");
        Assert.Contains("increase", error.Reason, StringComparison.Ordinal);
    }

    // CA-030b-2: the bounds themselves, and a curve of two points, are allowed.
    [Fact]
    public void Load_GrassCurveOfTwoPointsAtTheBounds_IsAccepted()
    {
        Write(curve: "[[0, 0], [1, 1]]");

        var grass = BaseGameContent.TerrainView(LoadWithPresentation()).Grass;

        Assert.Equal([new(0, 0), new GrassStrengthPoint(1, 1)], grass.StrengthCurve);
    }

    // CA-030b-2
    [Theory]
    [InlineData("grass_green_colour")]
    [InlineData("grass_parched_colour")]
    [InlineData("grass_strength_curve")]
    [InlineData("grass_regions_per_frame_max")]
    [InlineData("grass_uploads_per_frame_max")]
    public void Load_GrassValueThatIsMissing_IsRejectedNamingIt(string name)
    {
        var error = Assert.Single(Failure(Write(missing: name)).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-030b-3: a file of version 2, as the base game shipped it before 030b, gets the grass 030b shipped with. Literals,
    // and not what data/ says, because the migration stays as it is when the look of the grass is tuned later.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Load_EarlierVersion_IsMigratedWithTheGrassOfTheBaseGame(int version)
    {
        if (version == 1)
        {
            WriteVersionOne();
        }
        else
        {
            WriteVersionTwo();
        }

        var migrated = BaseGameContent.TerrainView(LoadWithPresentation()).Grass;

        Assert.Equal(new TerrainColour(0x5f, 0x8a, 0x3a), migrated.GreenColour);
        Assert.Equal(new TerrainColour(0xc2, 0xad, 0x68), migrated.ParchedColour);
        Assert.Equal(
            [new(0, 0), new(0.12, 0.45), new(0.37, 0.75), new GrassStrengthPoint(1, 1)],
            migrated.StrengthCurve);
        Assert.Equal(2, migrated.RegionsPerFrameMax);
        Assert.Equal(32, migrated.UploadsPerFrameMax);
    }

    // CA-030b-4
    [Fact]
    public void Load_GrassChangedInData_DoesNotChangeTheHashOfTheContent()
    {
        Write();
        var before = LoadWithPresentation().Content.Hash;
        Write(set: ("grass_uploads_per_frame_max", "7"), curve: "[[0, 0], [1, 0.5]]");
        var after = LoadWithPresentation();

        Assert.Equal(before, after.Content.Hash);
        Assert.Equal(7, BaseGameContent.TerrainView(after).Grass.UploadsPerFrameMax);
    }

    private static void AssertNames(ContentError error, string field)
    {
        Assert.EndsWith("terrain_view.jsonc", error.File, StringComparison.Ordinal);
        Assert.Contains(field, error.Key.Split('.').Last(), StringComparison.Ordinal);
    }

    private ContentLoadException Failure(string _) =>
        Assert.Throws<ContentLoadException>(() => Load());

    private ContentSet Load() => Loader().Load();

    private LoadedContent LoadWithPresentation() => Loader().LoadWithMods();

    private ContentLoader Loader() =>
        new(
            _folder.FullName,
            [SubstrateBinding.Table, TerrainViewBinding.Table],
            [TerrainViewBinding.Validator],
            parameters: [WaterCoreBinding.Parameters]);

    private static string Colours(System.Collections.Generic.IEnumerable<string> ids) =>
        string.Join(",", ids.Select(id => $$"""{ "substrate": "{{id}}", "colour": "#808080" }"""));

    private string Write(string? colours = null, string? zeroed = null, string? missing = null, string? badColour = null, (string Name, int Value)? mipmapOverride = null, (string Name, string Value)? set = null, (string Name, string Value)? extra = null, string? curve = null)
    {
        string Curve() =>
            missing == "grass_strength_curve"
                ? string.Empty
                : $"\"grass_strength_curve\": {CurveJson(curve ?? "[[0, 0], [1, 1]]")},";

        string Number(string name, string value) =>
            name == missing ? string.Empty : $"\"{name}\": {(set is { } given && given.Name == name ? given.Value : zeroed == name ? "0" : value)},";

        string ColourField(string name, string value) =>
            name == missing ? string.Empty : $"\"{name}\": \"{(badColour == name ? "grey" : value)}\",";

        CopyDependencies();
        return WriteData(
            $$"""
            {
              "$schema": "terrain_view.schema.json",
              "schema_version": 3,
              "terrain_view": [
                {
                  "id": "default",
                  {{ColourField("grass_green_colour", "#5f8a3a")}}
                  {{ColourField("grass_parched_colour", "#c2ad68")}}
                  {{Curve()}}
                  {{Number("grass_regions_per_frame_max", "2")}}
                  {{Number("grass_uploads_per_frame_max", "32")}}
                  {{Number("regions_per_frame_max", "2")}}
                  {{Number("uploads_per_frame_max", "32")}}
                  {{Pace(mipmapOverride, "colour_mipmap_interval_frames", 8)}}
                  {{Pace(mipmapOverride, "colour_mipmap_regions_per_frame_max", 1)}}
                  {{Number("road_field_cell_mm", "500")}}
                  {{Number("road_field_margin_mm", "2000")}}
                  {{Number("frame_rate_median_min_hz", "60")}}
                  {{Number("frame_time_p99_max_ms", "25")}}
                  {{ColourField("road_built_colour", "#8a847a")}}
                  {{Number("road_edge_width_mm", "150")}}
                  {{Number("road_tiles_per_frame_max", "2")}}
                  {{Number("road_tiles_resident_max", "1024")}}
                  {{Number("road_in_works_fill_opacity_fraction", "0.35")}}
                  {{Number("road_in_works_edge_opacity_fraction", "0.75")}}
                  {{Number("road_edge_shade_fraction", "0.75")}}
                  {{Number("road_edge_noise_mm", "120")}}
                  {{Number("road_noise_wavelength_mm", "600")}}
                  {{Number("road_surface_variation_fraction", "0.2")}}
                  {{Extra(extra)}}
                  "substrate_colours": [{{colours ?? Colours(Substrates)}}]
                }
              ]
            }
            """);
    }

    // The file of version 1, as the base game shipped it before 023b-0.
    private void WriteVersionOne()
    {
        CopyDependencies();
        WriteData(
            $$"""
            {
              "$schema": "terrain_view.schema.json",
              "schema_version": 1,
              "terrain_view": [
                {
                  "id": "default",
                  "regions_per_frame_max": 2,
                  "uploads_per_frame_max": 32,
                  "colour_mipmap_interval_frames": 8,
                  "colour_mipmap_regions_per_frame_max": 1,
                  "road_field_cell_mm": 500,
                  "road_field_margin_mm": 2000,
                  "frame_rate_median_min_hz": 60,
                  "frame_time_p99_max_ms": 25,
                  "road_built_colour": "#8a847a",
                  "road_in_works_colour": "#b89a5c",
                  "road_pattern_step_mm": 1000,
                  "road_edge_width_mm": 150,
                  "road_tiles_per_frame_max": 2,
                  "substrate_colours": [{{Colours(Substrates)}}]
                }
              ]
            }
            """);
    }

    // The file of version 2, as the base game shipped it before 030b.
    private void WriteVersionTwo()
    {
        CopyDependencies();
        WriteData(
            $$"""
            {
              "$schema": "terrain_view.schema.json",
              "schema_version": 2,
              "terrain_view": [
                {
                  "id": "default",
                  "regions_per_frame_max": 2,
                  "uploads_per_frame_max": 32,
                  "colour_mipmap_interval_frames": 8,
                  "colour_mipmap_regions_per_frame_max": 1,
                  "road_field_cell_mm": 500,
                  "road_field_margin_mm": 2000,
                  "frame_rate_median_min_hz": 60,
                  "frame_time_p99_max_ms": 25,
                  "road_built_colour": "#8a847a",
                  "road_edge_width_mm": 150,
                  "road_tiles_per_frame_max": 2,
                  "road_tiles_resident_max": 1024,
                  "road_in_works_fill_opacity_fraction": 0.35,
                  "road_in_works_edge_opacity_fraction": 0.75,
                  "road_edge_shade_fraction": 0.75,
                  "road_edge_noise_mm": 120,
                  "road_noise_wavelength_mm": 600,
                  "road_surface_variation_fraction": 0.2,
                  "substrate_colours": [{{Colours(Substrates)}}]
                }
              ]
            }
            """);
    }

    // Each pair is [h, strength].
    private static string CurveJson(string pairs) =>
        "[" + string.Join(",", System.Text.Json.JsonSerializer.Deserialize<decimal[][]>(pairs)!
            .Select(pair => FormattableString.Invariant($$"""{ "h_fraction": {{pair[0]}}, "strength_fraction": {{pair[1]}} }"""))) + "]";

    private void CopyDependencies()
    {
        Copy("world/substrates/substrates.jsonc");
        Copy("world/substrates/substrates.schema.json");
        Copy("game/terrain_view/terrain_view.schema.json");
        Copy("water/core/core.jsonc");
        Copy("water/core/core.schema.json");
    }

    private string WriteData(string text)
    {
        var path = Path.Combine(_folder.FullName, TerrainViewBinding.DataPath);
        File.WriteAllText(path, text);
        return path;
    }

    private static SourcedChange ModChange(string entry)
    {
        Assert.True(JsoncReader.TryRead("mod_a.jsonc", entry, out var document, out var error), error?.ToString());
        return new SourcedChange(TerrainViewBinding.Name, LayerOperation.Patch, new ContentFile("mod_a.jsonc", document), string.Empty);
    }

    private static string Extra((string Name, string Value)? extra) =>
        extra is { } added ? $"\"{added.Name}\": {added.Value}," : string.Empty;

    private static string Pace((string Name, int Value)? overridden, string name, int value) =>
        $"\"{name}\": {(overridden is { } set && set.Name == name ? set.Value : value)},";

    private static void CopyFolder(string from, string to)
    {
        foreach (var directory in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, directory)));
        }

        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            File.Copy(file, Path.Combine(to, Path.GetRelativePath(from, file)));
        }
    }

    private void Copy(string relative)
    {
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(Path.Combine(DataFolderTests.Find(), relative), target, overwrite: true);
    }
}
