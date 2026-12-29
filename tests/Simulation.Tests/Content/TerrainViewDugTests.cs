using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

// Story suavizado 005: how what has been dug is drawn is data of the drawn terrain.
public sealed class TerrainViewDugTests : IDisposable
{
    private static readonly string[] Names =
    [
        "dug_bank_slope_ratio",
        "dug_toe_inset_mm",
        "dug_field_cell_mm",
        "dug_field_margin_mm",
        "dug_ray_steps_max",
        "dug_fill_radius_cells",
        "dug_fill_chunks_per_frame_max",
        "dug_tiles_per_frame_max",
        "dug_tiles_resident_max",
        "dug_ground_colour",
    ];

    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-dug-view-");

    public TerrainViewDugTests()
    {
        foreach (var file in Directory.EnumerateFiles(DataFolderTests.Find(), "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(_copy.FullName, Path.GetRelativePath(DataFolderTests.Find(), file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public void Dispose() => _copy.Delete(recursive: true);

    private string DataFile => Path.Combine(_copy.FullName, TerrainViewBinding.DataPath);

    [Fact]
    public void BaseData_TerrainView_HasTheLookOfWhatIsDug() => Assert.Equal(BaseDug(), View().Dug);

    [Fact]
    public void Load_DugValueChangedInData_IsWhatTheViewReads()
    {
        Rewrite("dug_ray_steps_max", "\"dug_ray_steps_max\": 20,");

        Assert.Equal(BaseDug() with { RayStepsMax = 20 }, View().Dug);
    }

    [Theory]
    [InlineData("dug_bank_slope_ratio")]
    [InlineData("dug_toe_inset_mm")]
    [InlineData("dug_field_cell_mm")]
    [InlineData("dug_field_margin_mm")]
    [InlineData("dug_ray_steps_max")]
    [InlineData("dug_fill_radius_cells")]
    [InlineData("dug_fill_chunks_per_frame_max")]
    [InlineData("dug_tiles_per_frame_max")]
    [InlineData("dug_tiles_resident_max")]
    [InlineData("dug_ground_colour")]
    public void Load_DugValueThatIsMissing_IsRejectedNamingIt(string name)
    {
        Rewrite(name, string.Empty);

        AssertRejected(name);
    }

    [Theory]
    [InlineData("dug_bank_slope_ratio", "0")]
    [InlineData("dug_bank_slope_ratio", "10.5")]
    [InlineData("dug_toe_inset_mm", "-1")]
    [InlineData("dug_field_cell_mm", "0")]
    [InlineData("dug_field_margin_mm", "0")]
    [InlineData("dug_ray_steps_max", "0")]
    [InlineData("dug_ray_steps_max", "65")]
    [InlineData("dug_fill_radius_cells", "0")]
    [InlineData("dug_fill_radius_cells", "65")]
    [InlineData("dug_fill_chunks_per_frame_max", "0")]
    [InlineData("dug_tiles_per_frame_max", "0")]
    [InlineData("dug_tiles_resident_max", "0")]
    [InlineData("dug_tiles_resident_max", "2048")]
    [InlineData("dug_ground_colour", "\"brown\"")]
    public void Load_DugValueOutOfRange_IsRejectedNamingIt(string name, string value)
    {
        Rewrite(name, $"\"{name}\": {value},");

        AssertRejected(name);
    }

    [Theory]
    [InlineData("dug_bank_slope_ratio", "10")]
    [InlineData("dug_toe_inset_mm", "0")]
    [InlineData("dug_ray_steps_max", "1")]
    [InlineData("dug_ray_steps_max", "64")]
    [InlineData("dug_fill_radius_cells", "64")]
    [InlineData("dug_tiles_resident_max", "2047")]
    public void Load_DugValueAtTheBoundOfItsRange_IsAccepted(string name, string value)
    {
        Rewrite(name, $"\"{name}\": {value},");

        Assert.Null(Record.Exception(() => View()));
    }

    // A file of version 4, as the base game shipped it before suavizado 005, gets the values 005 shipped with.
    [Fact]
    public void Load_VersionFour_IsMigratedWithTheDugLookOfTheBaseGame()
    {
        foreach (var name in Names)
        {
            Rewrite(name, string.Empty);
        }

        File.WriteAllText(
            DataFile,
            File.ReadAllText(DataFile).Replace("\"schema_version\": 5", "\"schema_version\": 4", StringComparison.Ordinal));

        Assert.Equal(BaseDug(), View().Dug);
    }

    private static DugView BaseDug() => new(
        FieldCellMm: 500,
        FieldMarginMm: 6_000,
        BankSlopeRatio: 1,
        ToeInsetMm: 300,
        RayStepsMax: 12,
        FillRadiusCells: 8,
        FillChunksPerFrameMax: 4,
        TilesPerFrameMax: 2,
        TilesResidentMax: 1_024,
        GroundColour: new TerrainColour(0x5c, 0x4a, 0x33));

    private TerrainView View() => BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(_copy.FullName));

    // The line of a value of the file, which is one per line.
    private void Rewrite(string name, string line) => File.WriteAllLines(
        DataFile,
        File.ReadAllLines(DataFile).Select(
            old => old.TrimStart().StartsWith($"\"{name}\":", StringComparison.Ordinal) ? line : old).ToArray());

    private void AssertRejected(string name)
    {
        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => View()).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }
}
