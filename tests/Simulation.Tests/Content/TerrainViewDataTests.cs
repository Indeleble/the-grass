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

    // CA-H023a-5
    [Fact]
    public void BaseData_TerrainView_HasTheRoadDrawing()
    {
        var view = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(new TerrainColour(0x8a, 0x84, 0x7a), view.RoadBuiltColour);
        Assert.Equal(new TerrainColour(0xb8, 0x9a, 0x5c), view.RoadInWorksColour);
        Assert.Equal(1_000, view.RoadPatternStepMm);
        Assert.Equal(150, view.RoadEdgeWidthMm);
        Assert.Equal(2, view.RoadTilesPerFrameMax);
    }

    // CA-H023a-5
    [Theory]
    [InlineData("road_pattern_step_mm")]
    [InlineData("road_edge_width_mm")]
    [InlineData("road_tiles_per_frame_max")]
    public void Load_RoadNumberThatIsNotPositive_IsRejectedNamingIt(string name)
    {
        var error = Assert.Single(Failure(Write(zeroed: name)).Errors);

        Assert.Equal(name, error.Key.Split('.').Last());
    }

    // CA-H023a-5
    [Theory]
    [InlineData("road_pattern_step_mm")]
    [InlineData("road_edge_width_mm")]
    [InlineData("road_tiles_per_frame_max")]
    [InlineData("road_built_colour")]
    [InlineData("road_in_works_colour")]
    public void Load_RoadValueThatIsMissing_IsRejectedNamingIt(string name)
    {
        var error = Assert.Single(Failure(Write(missing: name)).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-H023a-5
    [Theory]
    [InlineData("road_built_colour")]
    [InlineData("road_in_works_colour")]
    public void Load_RoadColourBadlyWritten_IsRejectedNamingIt(string name)
    {
        var error = Assert.Single(Failure(Write(badColour: name)).Errors);

        Assert.Equal(name, error.Key.Split('.').Last());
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

    private ContentLoadException Failure(string _) =>
        Assert.Throws<ContentLoadException>(() => Load());

    private ContentSet Load() =>
        new ContentLoader(
            _folder.FullName,
            [SubstrateBinding.Table, TerrainViewBinding.Table],
            [TerrainViewBinding.Validator]).Load();

    private static string Colours(System.Collections.Generic.IEnumerable<string> ids) =>
        string.Join(",", ids.Select(id => $$"""{ "substrate": "{{id}}", "colour": "#808080" }"""));

    private string Write(string? colours = null, string? zeroed = null, string? missing = null, string? badColour = null, (string Name, int Value)? mipmapOverride = null)
    {
        string Budget(string name, int value) =>
            name == missing ? string.Empty : $"\"{name}\": {(zeroed == name ? 0 : value)},";

        string RoadColour(string name, string value) =>
            name == missing ? string.Empty : $"\"{name}\": \"{(badColour == name ? "grey" : value)}\",";

        Copy("world/substrates/substrates.jsonc");
        Copy("world/substrates/substrates.schema.json");
        Copy("game/terrain_view/terrain_view.schema.json");
        var path = Path.Combine(_folder.FullName, TerrainViewBinding.DataPath);
        File.WriteAllText(
            path,
            $$"""
            {
              "$schema": "terrain_view.schema.json",
              "schema_version": 1,
              "terrain_view": [
                {
                  "id": "default",
                  "regions_per_frame_max": {{(zeroed == "regions_per_frame_max" ? 0 : 2)}},
                  "uploads_per_frame_max": {{(zeroed == "uploads_per_frame_max" ? 0 : 32)}},
                  {{Pace(mipmapOverride, "colour_mipmap_interval_frames", 8)}}
                  {{Pace(mipmapOverride, "colour_mipmap_regions_per_frame_max", 1)}}
                  "road_field_cell_mm": {{(zeroed == "road_field_cell_mm" ? 0 : 500)}},
                  "road_field_margin_mm": {{(zeroed == "road_field_margin_mm" ? 0 : 2000)}},
                  {{Budget("frame_rate_median_min_hz", 60)}}
                  {{Budget("frame_time_p99_max_ms", 25)}}
                  {{RoadColour("road_built_colour", "#8a847a")}}
                  {{RoadColour("road_in_works_colour", "#b89a5c")}}
                  {{Budget("road_pattern_step_mm", 1000)}}
                  {{Budget("road_edge_width_mm", 150)}}
                  {{Budget("road_tiles_per_frame_max", 2)}}
                  "substrate_colours": [{{colours ?? Colours(Substrates)}}]
                }
              ]
            }
            """);
        return path;
    }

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
