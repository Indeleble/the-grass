using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Road types as content of data/ (roads rules 2 and 13, CA-20).</summary>
public sealed class RoadTypesTests : IDisposable
{
    private const string DirtRoad = "dirt_road";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-road-types-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_DirtRoad_HasTheApprovedValues()
    {
        var road = TypeOf(DataFolderTests.LoadBaseGame(), DirtRoad);

        Assert.Equal(new Ratio(5, 4), road.SurfaceFactor);
        Assert.Equal(15, road.MaxSlopeDeg);
        Assert.Equal(3, road.MinCurveRadiusM);
        Assert.Equal(1.5, road.MinWidthM);
        Assert.Equal(4, road.MaxWidthM);
        Assert.Equal(0.5, road.BuildHoursPerM2);
        Assert.Equal(new Ratio(1, 2), road.InfiltrationFactor);
    }

    // Until generation reads the type, the slope it has in the limits must be the same one.
    [Fact]
    public void BaseData_DirtRoadSlope_IsTheOneTheMapGenerationReads()
    {
        var content = DataFolderTests.LoadBaseGame();
        var limits = (IContentTable<RoadLimitParameters>)content.Tables[RoadLimitsBinding.Name];

        var limit = limits.Get(limits.IdOf(RoadLimitsBinding.Name)).DirtRoadMaxSlopeDeg;

        Assert.Equal(limit, TypeOf(content, DirtRoad).MaxSlopeDeg);
    }

    // With a width of 4 m the radius has to be above 2 m, and the walkable slope is set to 20 degrees.
    [Theory]
    [InlineData("min_curve_radius_m", 2.01)]
    [InlineData("max_slope_deg", 20)]
    [InlineData("min_width_m", 4)]
    public void Load_TypeAtItsAcceptedBoundary_Passes(string key, double value)
    {
        var errors = ErrorsOf((key, value));

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("min_curve_radius_m", 2)]
    [InlineData("min_curve_radius_m", 1.99)]
    [InlineData("max_slope_deg", 20.01)]
    [InlineData("min_width_m", 4.01)]
    public void Load_TypeThatBreaksACondition_IsRejectedNamingTheParameter(string key, double value)
    {
        var error = Assert.Single(ErrorsOf((key, value)));

        Assert.Equal(RoadTypeBinding.DataPath, error.File);
        Assert.Contains($"'{DirtRoad}'", error.Reason, StringComparison.Ordinal);
        Assert.Contains($"{key} = ", error.Reason, StringComparison.Ordinal);
    }

    private static RoadType TypeOf(ContentSet content, string id)
    {
        var table = (IContentTable<RoadType>)content.Tables[RoadTypeBinding.Name];
        return table.Get(table.IdOf(id));
    }

    private List<ContentError> ErrorsOf((string Key, double Value) edit)
    {
        Write(RoadTypeBinding.DataPath, root => root[RoadTypeBinding.Name]![0]![edit.Key] = (decimal)edit.Value);
        Write(RoadLimitsBinding.DataPath, root => root["max_walkable_slope_deg"] = 20);
        var loader = new ContentLoader(
            _folder.FullName, [RoadTypeBinding.Table], [new RoadTypeValidator()],
            parameters: [RoadLimitsBinding.Parameters]);
        try
        {
            loader.Load();
            return [];
        }
        catch (ContentLoadException failure)
        {
            return failure.Errors.ToList();
        }
    }

    private void Write(string relative, Action<JsonObject> edit)
    {
        var source = DataFolderTests.Find();
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(source, relative)), null, options)!.AsObject();
        edit(root);

        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(relative, ".schema.json");
        File.Copy(Path.Combine(source, schema), Path.Combine(_folder.FullName, schema));
        File.WriteAllText(target, root.ToJsonString());
    }
}
