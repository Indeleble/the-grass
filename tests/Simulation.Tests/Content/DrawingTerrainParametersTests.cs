using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The parameters of the terrain tool, written as data (herramientas-de-trazado 088a).</summary>
public sealed class DrawingTerrainParametersTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-drawing-terrain-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_DrawingTool_HasTheTerrainValues()
    {
        var parameters = BaseGameContent.DrawingTool(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(0.25, parameters.HeightStepM);
        Assert.Equal(2, parameters.MinStrokeWidthM);
        Assert.Equal(20, parameters.MaxStrokeWidthM);
        Assert.Equal(2, parameters.StrokeWidthStepM);
        Assert.Equal(2, parameters.DefaultTrenchWidthM);
        Assert.Equal(1, parameters.DefaultTrenchDepthM);
        Assert.Equal(5, parameters.MaxTrenchDepthM);
        Assert.Equal(4, parameters.MinAreaM2);
        Assert.Equal("stone", parameters.DefaultWallMaterial);
    }

    [Theory]
    [InlineData("height_step_m", "0.04")]
    [InlineData("height_step_m", "1.1")]
    [InlineData("min_stroke_width_m", "0.4")]
    [InlineData("min_stroke_width_m", "51")]
    [InlineData("max_stroke_width_m", "0.4")]
    [InlineData("max_stroke_width_m", "51")]
    [InlineData("stroke_width_step_m", "0.09")]
    [InlineData("stroke_width_step_m", "5.1")]
    [InlineData("default_trench_width_m", "0.4")]
    [InlineData("default_trench_width_m", "51")]
    [InlineData("default_trench_depth_m", "0.04")]
    [InlineData("default_trench_depth_m", "20.1")]
    [InlineData("max_trench_depth_m", "0.04")]
    [InlineData("max_trench_depth_m", "20.1")]
    [InlineData("min_area_m2", "0.9")]
    [InlineData("min_area_m2", "51")]
    public void Load_ValueOutOfItsRange_IsRejectedNamingIt(string name, string value)
    {
        var errors = ErrorsAfter(entry => entry[name] = JsonNode.Parse(value));

        Assert.Contains(errors, error => Names(error, name));
    }

    [Theory]
    [InlineData("height_step_m", "0.05")]
    [InlineData("height_step_m", "1")]
    [InlineData("max_trench_depth_m", "20")]
    [InlineData("min_area_m2", "1")]
    [InlineData("min_area_m2", "50")]
    public void Load_ValueAtTheEndOfItsRange_Loads(string name, string value)
    {
        Assert.Empty(ErrorsAfter(entry => entry[name] = JsonNode.Parse(value)));
    }

    [Theory]
    [InlineData("min_stroke_width_m", "4", "default_trench_width_m")]
    [InlineData("max_stroke_width_m", "1", "default_trench_width_m")]
    [InlineData("default_trench_depth_m", "0.1", "default_trench_depth_m")]
    [InlineData("default_trench_depth_m", "6", "default_trench_depth_m")]
    [InlineData("min_stroke_width_m", "1", "min_stroke_width_m")]
    [InlineData("stroke_width_step_m", "3", "stroke_width_step_m")]
    [InlineData("max_stroke_width_m", "5", "max_stroke_width_m")]
    public void Load_ValuesThatContradictEachOther_AreRejectedNamingTheOne(string name, string value, string named)
    {
        var errors = ErrorsAfter(entry => entry[name] = JsonNode.Parse(value));

        Assert.Contains(errors, error => Names(error, named));
    }

    [Fact]
    public void Load_MaximumWidthBelowTheMinimum_IsRejectedNamingTheMaximum()
    {
        var errors = ErrorsAfter(entry =>
        {
            entry["min_stroke_width_m"] = 10;
            entry["max_stroke_width_m"] = 4;
        });

        Assert.Contains(errors, error => Names(error, "max_stroke_width_m"));
    }

    [Fact]
    public void Load_DefaultWallMaterialThatIsNotAWallMaterial_IsRejectedNamingIt()
    {
        var errors = ErrorsAfter(entry => entry["default_wall_material"] = "iron");

        Assert.Contains(errors, error => Names(error, "default_wall_material"));
    }

    [Fact]
    public void Load_DefaultWallMaterialThatIsAWallMaterial_Loads()
    {
        Assert.Empty(ErrorsAfter(entry => entry["default_wall_material"] = "wood"));
    }

    // The two tables are presentation data: out of the content set and of its hash.
    [Fact]
    public void BaseData_TheTerrainValues_StayOutOfTheContentSet()
    {
        var loaded = BaseGameContent.LoadWithPresentation(DataFolderTests.Find());

        Assert.DoesNotContain(DrawingToolBinding.Name, loaded.Content.Tables.Keys);
    }

    private static bool Names(ContentError error, string name) =>
        error.ToString()!.Contains(name, StringComparison.Ordinal);

    /// <returns>The errors of the base game with the entry of the drawing tool edited.</returns>
    private System.Collections.Generic.List<ContentError> ErrorsAfter(Action<JsonObject> edit)
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var path = Path.Combine(_folder.FullName, DrawingToolBinding.DataPath);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        edit(root["drawing"]!.AsArray()[0]!.AsObject());
        File.WriteAllText(path, root.ToJsonString());
        try
        {
            BaseGameContent.LoadWithPresentation(_folder.FullName);
            return [];
        }
        catch (ContentLoadException failure)
        {
            return [.. failure.Errors];
        }
    }
}
