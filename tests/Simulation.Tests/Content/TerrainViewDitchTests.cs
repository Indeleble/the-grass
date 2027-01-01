using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

// Story obras-hidraulicas 017b: how an irrigation ditch is drawn is data of the drawn terrain (CA-41, data part).
public sealed class TerrainViewDitchTests : TerrainViewFileTests
{
    public TerrainViewDitchTests()
        : base("thegrass-ditch-view-")
    {
    }

    [Fact]
    public void BaseData_TerrainView_HasTheLookOfAnIrrigationDitch() => Assert.Equal(BaseDitch(), View().Ditch);

    [Fact]
    public void Load_DitchValueChangedInData_IsWhatTheViewReads()
    {
        Rewrite("ditch_ray_advance_max_mm", "\"ditch_ray_advance_max_mm\": 80,");

        Assert.Equal(BaseDitch() with { RayAdvanceMaxMm = 80 }, View().Ditch);
    }

    [Theory]
    [InlineData("ditch_bank_slope_ratio")]
    [InlineData("ditch_toe_inset_mm")]
    [InlineData("ditch_field_cell_mm")]
    [InlineData("ditch_field_margin_mm")]
    [InlineData("ditch_ray_steps_max")]
    [InlineData("ditch_ray_advance_max_mm")]
    [InlineData("ditch_tiles_per_frame_max")]
    [InlineData("ditch_tiles_resident_max")]
    [InlineData("ditch_toe_inset_width_fraction")]
    [InlineData("ditch_ray_advance_width_fraction")]
    public void Load_DitchValueThatIsMissing_IsRejectedNamingIt(string name)
    {
        Rewrite(name, string.Empty);

        AssertRejected(name);
    }

    [Theory]
    [InlineData("ditch_bank_slope_ratio", "0")]
    [InlineData("ditch_bank_slope_ratio", "10.5")]
    [InlineData("ditch_toe_inset_mm", "-1")]
    [InlineData("ditch_field_cell_mm", "0")]
    [InlineData("ditch_field_margin_mm", "0")]
    [InlineData("ditch_ray_steps_max", "0")]
    [InlineData("ditch_ray_steps_max", "65")]
    [InlineData("ditch_ray_advance_max_mm", "0")]
    [InlineData("ditch_tiles_per_frame_max", "0")]
    [InlineData("ditch_tiles_resident_max", "0")]
    [InlineData("ditch_tiles_resident_max", "2048")]
    [InlineData("ditch_toe_inset_width_fraction", "0")]
    [InlineData("ditch_toe_inset_width_fraction", "0.51")]
    [InlineData("ditch_ray_advance_width_fraction", "0")]
    [InlineData("ditch_ray_advance_width_fraction", "1.01")]
    public void Load_DitchValueOutOfRange_IsRejectedNamingIt(string name, string value)
    {
        Rewrite(name, $"\"{name}\": {value},");

        AssertRejected(name);
    }

    [Theory]
    [InlineData("ditch_bank_slope_ratio", "10")]
    [InlineData("ditch_toe_inset_mm", "0")]
    [InlineData("ditch_field_cell_mm", "125")]
    [InlineData("ditch_field_cell_mm", "32000")]
    [InlineData("ditch_ray_steps_max", "1")]
    [InlineData("ditch_ray_advance_max_mm", "1")]
    [InlineData("ditch_tiles_resident_max", "2047")]
    [InlineData("ditch_toe_inset_width_fraction", "0.5")]
    [InlineData("ditch_ray_advance_width_fraction", "1")]
    public void Load_DitchValueAtTheBoundOfItsRange_IsAccepted(string name, string value)
    {
        Rewrite(name, $"\"{name}\": {value},");

        Assert.Null(Record.Exception(() => View()));
    }

    // Story 045a: the two measures that follow the width of a narrow ditch.
    [Fact]
    public void Load_DitchWidthFractionsChangedInData_AreWhatTheViewReads()
    {
        Rewrite("ditch_toe_inset_width_fraction", "\"ditch_toe_inset_width_fraction\": 0.4,");
        Rewrite("ditch_ray_advance_width_fraction", "\"ditch_ray_advance_width_fraction\": 0.5,");

        Assert.Equal(BaseDitch() with { ToeInsetWidthFraction = 0.4, RayAdvanceWidthFraction = 0.5 }, View().Ditch);
    }

    // A chunk is 32 m: every field of the drawn terrain has a whole number of samples in it, or its tiles cannot be
    // made. The road field and the field of what is dug have the same need.
    [Theory]
    [InlineData("ditch_field_cell_mm", "300")]
    [InlineData("ditch_field_cell_mm", "64000")]
    [InlineData("dug_field_cell_mm", "300")]
    [InlineData("road_field_cell_mm", "300")]
    public void Load_SampleThatDoesNotDivideTheChunk_IsRejectedNamingIt(string name, string value)
    {
        Rewrite(name, $"\"{name}\": {value},");

        AssertRejected(name);
    }

    // A mod is judged by the same rule, with the side of a chunk read from the parameters of the base game.
    [Fact]
    public void LoadWithMods_ModSampleThatDoesNotDivideTheChunk_IsLeftOutNamingIt()
    {
        Assert.True(JsoncReader.TryRead(
            "mod_a.jsonc",
            $$"""{ "id": "{{TerrainViewBinding.EntryId}}", "ditch_field_cell_mm": 300 }""",
            out var document,
            out var fault), fault?.ToString());
        var patch = new SourcedChange(
            TerrainViewBinding.Name, LayerOperation.Patch, new ContentFile("mod_a.jsonc", document), string.Empty);

        var loaded = new ContentLoader(
            DataFolder,
            BaseGameContent.Tables(),
            BaseGameContent.Validators(),
            [new SourcedLayer("mod_a", [patch])],
            BaseGameContent.Parameters()).LoadWithMods();

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.Contains("ditch_field_cell_mm", error.Key + error.Reason, StringComparison.Ordinal);
        Assert.Equal(BaseDitch(), BaseGameContent.TerrainView(loaded).Ditch);
    }

    // A file as the base game shipped it before 017b gets the values 017b shipped with.
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void Load_OlderVersion_IsMigratedWithTheDitchLookOfTheBaseGame(int version)
    {
        foreach (var line in File.ReadAllLines(DataFile).Where(l => l.TrimStart().StartsWith("\"ditch_", StringComparison.Ordinal)))
        {
            Rewrite(line.Split('"')[1], string.Empty);
        }

        Rewrite("schema_version", $"\"schema_version\": {version},");

        Assert.Equal(BaseDitch(), View().Ditch);
    }

    // A file of version 7, as the base game shipped it before 045a, had every ditch value but the two of the width.
    [Fact]
    public void Load_VersionSeven_IsMigratedWithTheWidthFractionsOfTheBaseGame()
    {
        Rewrite("ditch_toe_inset_width_fraction", string.Empty);
        Rewrite("ditch_ray_advance_width_fraction", string.Empty);
        Rewrite("schema_version", "\"schema_version\": 7,");

        Assert.Equal(BaseDitch(), View().Ditch);
    }

    [Fact]
    public void Load_DitchValueChangedInData_DoesNotChangeTheHashOfTheContent()
    {
        var before = BaseGameContent.LoadWithPresentation(DataFolder).Content.Hash;
        Rewrite("ditch_ray_steps_max", "\"ditch_ray_steps_max\": 32,");
        var after = BaseGameContent.LoadWithPresentation(DataFolder);

        Assert.Equal(before, after.Content.Hash);
        Assert.Equal(32, BaseGameContent.TerrainView(after).Ditch.RayStepsMax);
    }

    private static DitchView BaseDitch() => new(
        FieldCellMm: 250,
        FieldMarginMm: 1_000,
        BankSlopeRatio: 2,
        ToeInsetMm: 150,
        RayStepsMax: 64,
        RayAdvanceMaxMm: 100,
        TilesPerFrameMax: 2,
        TilesResidentMax: 512,
        ToeInsetWidthFraction: 0.3,
        RayAdvanceWidthFraction: 0.25);
}
