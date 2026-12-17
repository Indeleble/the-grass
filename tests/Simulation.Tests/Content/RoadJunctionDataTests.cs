using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The design limits of junctions (roads rule 1 and its "Parameters"; story roads 028).</summary>
public sealed class RoadJunctionDataTests
{
    [Fact]
    public void BaseData_Shape_HasTheApprovedValuesInMillimetres()
    {
        var junctions = BaseJunctions();

        Assert.Equal(new JunctionShape(CornerRadiusMm: 2_000, MaxTangentMm: 3_000, ToleranceMm: 1), junctions.Shape);
    }

    [Fact]
    public void BaseData_Limits_HaveTheApprovedValues()
    {
        var junctions = BaseJunctions();

        var expected = new JunctionAngleLimits(
            IntegerAngle.FromDegrees(new Ratio(30, 1)),
            IntegerAngle.FromDegrees(new Ratio(20, 1)),
            NarrowRoadMaxWidthMm: 3_000,
            ToleranceMm: 1);
        Assert.Equal(expected, junctions.Angles);
        Assert.Equal(5, junctions.MaxBranches);
        Assert.Equal(8_000, junctions.RampMm);
    }

    [Theory]
    [InlineData("junction_min_angle_deg", "31")]
    [InlineData("junction_narrow_min_angle_deg", "21")]
    [InlineData("narrow_road_max_width_m", "2")]
    [InlineData("max_junction_branches", "4")]
    [InlineData("junction_corner_radius_m", "2.5")]
    [InlineData("max_junction_tangent_m", "4")]
    [InlineData("junction_ramp_m", "9")]
    [InlineData("geometric_tolerance_m", "0.002")]
    public void Hash_OneLimitChanges_Changes(string key, string value)
    {
        var changed = Load(root => root[key] = JsonNode.Parse(value));

        Assert.NotEqual(Load(_ => { }).Hash, changed.Hash);
    }

    [Theory]
    [InlineData("junction_min_angle_deg")]
    [InlineData("junction_narrow_min_angle_deg")]
    [InlineData("narrow_road_max_width_m")]
    [InlineData("max_junction_branches")]
    [InlineData("junction_corner_radius_m")]
    [InlineData("max_junction_tangent_m")]
    [InlineData("junction_ramp_m")]
    [InlineData("geometric_tolerance_m")]
    public void Load_MissingLimit_NamesFileAndKey(string key)
    {
        var failure = Assert.Throws<ContentLoadException>(() => Load(root => Assert.True(root.Remove(key))));

        AssertNames(failure, key);
    }

    [Theory]
    [InlineData("junction_min_angle_deg", "14.9")]
    [InlineData("junction_min_angle_deg", "60.1")]
    [InlineData("junction_narrow_min_angle_deg", "14.9")]
    [InlineData("junction_narrow_min_angle_deg", "60.1")]
    [InlineData("narrow_road_max_width_m", "0")]
    [InlineData("max_junction_branches", "2")]
    [InlineData("max_junction_branches", "8")]
    [InlineData("max_junction_branches", "4.5")]
    [InlineData("junction_corner_radius_m", "0.999")]
    [InlineData("max_junction_tangent_m", "0.999")]
    [InlineData("max_junction_tangent_m", "6.001")]
    [InlineData("junction_ramp_m", "1.999")]
    [InlineData("junction_ramp_m", "20.001")]
    [InlineData("geometric_tolerance_m", "0.0009")]
    [InlineData("geometric_tolerance_m", "0.011")]
    public void Load_LimitOutOfRange_NamesFileAndKey(string key, string value)
    {
        var failure = Assert.Throws<ContentLoadException>(() => Load(root => root[key] = JsonNode.Parse(value)));

        AssertNames(failure, key);
    }

    [Theory]
    [InlineData("junction_min_angle_deg", "15")]
    [InlineData("junction_min_angle_deg", "60")]
    [InlineData("junction_narrow_min_angle_deg", "15")]
    [InlineData("junction_narrow_min_angle_deg", "60")]
    [InlineData("max_junction_branches", "3")]
    [InlineData("max_junction_branches", "7")]
    [InlineData("junction_corner_radius_m", "1")]
    [InlineData("max_junction_tangent_m", "1")]
    [InlineData("max_junction_tangent_m", "6")]
    [InlineData("junction_ramp_m", "2")]
    [InlineData("junction_ramp_m", "20")]
    [InlineData("geometric_tolerance_m", "0.01")]
    public void Load_LimitAtTheEndOfItsRange_IsAccepted(string key, string value)
    {
        var content = Load(root => root[key] = JsonNode.Parse(value));

        Assert.NotNull(content.Hash);
    }

    // In range for the schema, but with more figures than an exact ratio holds.
    [Theory]
    [InlineData("junction_min_angle_deg")]
    [InlineData("junction_narrow_min_angle_deg")]
    public void Load_AngleTooFineToBeExact_NamesFileAndKey(string key)
    {
        var failure = Assert.Throws<ContentLoadException>(
            () => Load(root => root[key] = JsonNode.Parse("30.000000000000000000000001")));

        AssertNames(failure, key);
    }

    private static void AssertNames(ContentLoadException failure, string key)
    {
        var error = Assert.Single(failure.Errors);
        Assert.Equal(RoadJunctionBinding.DataPath, error.File);
        Assert.Equal(key, error.Key);

        // A key that the schema does not know also names itself: that is not the range.
        Assert.DoesNotContain("not allowed", error.Reason, StringComparison.Ordinal);
    }

    private static RoadJunctionParameters BaseJunctions()
    {
        var table = (IContentTable<RoadJunctionParameters>)DataFolderTests.LoadBaseGame()
            .Tables[RoadJunctionBinding.Name];
        return table.Get(table.IdOf(RoadJunctionBinding.Name));
    }

    // Only the junction file, so that each case does not load the whole game.
    private static ContentSet Load(Action<JsonObject> edit)
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-junction-limits-");
        try
        {
            var data = Path.Combine(folder.FullName, RoadJunctionBinding.DataPath);
            Directory.CreateDirectory(Path.GetDirectoryName(data)!);
            var schema = Path.ChangeExtension(RoadJunctionBinding.DataPath, ".schema.json");
            File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(folder.FullName, schema));
            var root = BaseRoot();
            edit(root);
            File.WriteAllText(data, root.ToJsonString());

            return new ContentLoader(folder.FullName, [], [], parameters: [RoadJunctionBinding.Parameters]).Load();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static JsonObject BaseRoot()
    {
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), RoadJunctionBinding.DataPath));
        return JsonNode.Parse(text, null, options)!.AsObject();
    }
}
