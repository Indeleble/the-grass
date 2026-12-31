using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The terraforming parameters of data/ (terraforming, "Parameters"; TR-terra-003, CA-35).</summary>
public sealed class TerraformingDataTests : IDisposable
{
    private const string Terraforming = TerraformingBinding.DataPath;
    private const string Substrates = SubstrateBinding.DataPath;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-terraforming-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void Load_BaseGame_HasTheProposedValues()
    {
        var parameters = ParametersOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(4, parameters.SegmentSizeM);
        Assert.Equal(1, parameters.TopLayerThicknessM);
        Assert.Equal(new Ratio(2, 1), parameters.ExcavationWorkPerM3H);
        Assert.Equal(new Ratio(1, 1), parameters.FillWorkPerM3H);
        Assert.Equal(new Ratio(6, 1), parameters.OutcropRockWorkFactor);
        Assert.Equal(new Ratio(12, 1), parameters.MassiveRockWorkFactor);
        Assert.Equal(new Ratio(1, 10), parameters.RockWorkIncreasePerM);
        Assert.Equal(50, parameters.MaxBatterWidthM);
        Assert.Equal(new Volume(2_000_000_000), parameters.StockpileCapacity);
        Assert.Equal(new Duration(8 * 3_600_000), parameters.StockpilePreparation);
        Assert.Equal(0.05, parameters.UnderwaterMinDepthM);
        Assert.Equal(0.02, parameters.UnderwaterHysteresisM);
    }

    [Fact]
    public void Load_BaseGame_HasTheWallMaterialsInIdOrderWithTheirValues()
    {
        var walls = ParametersOf(DataFolderTests.LoadBaseGame()).WallMaterials;

        Assert.Equal(
            [
                new WallMaterialParameters("stone", new Ratio(4, 1), new Ratio(2, 1), 3, new Ratio(1, 2)),
                new WallMaterialParameters("wood", new Ratio(2, 1), new Ratio(1, 1), 1.5, new Ratio(1, 10)),
            ],
            walls);
    }

    [Fact]
    public void Load_BaseGame_WallMaterialsAreResources()
    {
        var content = DataFolderTests.LoadBaseGame();
        var resources = (IContentTable<ResourceDefinition>)content.Tables[ResourceCatalogBinding.Name];

        Assert.All(
            ParametersOf(content).WallMaterials,
            wall => Assert.True(resources.Contains(resources.IdOf(wall.ResourceId)), wall.ResourceId));
    }

    // The angle belongs to each substrate (user, 2026-12-10).
    [Fact]
    public void Load_BaseGame_BatterAnglesComeFromTheSubstrates()
    {
        var table = (IContentTable<Substrate>)DataFolderTests.LoadBaseGame().Tables[SubstrateBinding.Name];

        double AngleOf(string id) => table.Get(table.IdOf(id)).MaxBatterAngleDeg;

        Assert.Equal(
            [35, 30, 25, 40, 90],
            [AngleOf("gravel"), AngleOf("sand"), AngleOf("silt"), AngleOf("clay"), AngleOf("rock")]);
    }

    [Fact]
    public void Load_ABatterAngleInThisTable_IsRejected()
    {
        var errors = ErrorsAfter(Terraforming, root => root["max_batter_angle_deg"] = 35);

        Assert.Contains(errors, error => Names(error, "max_batter_angle_deg"));
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("segment_size_m")]
    [InlineData("top_layer_thickness_m")]
    [InlineData("excavation_work_per_m3_h")]
    [InlineData("fill_work_per_m3_h")]
    [InlineData("outcrop_rock_work_factor")]
    [InlineData("massive_rock_work_factor")]
    [InlineData("rock_work_increase_per_m")]
    [InlineData("wall_materials")]
    [InlineData("max_batter_width_m")]
    [InlineData("stockpile_capacity_m3")]
    [InlineData("stockpile_preparation_h")]
    [InlineData("underwater_min_depth_m")]
    [InlineData("underwater_hysteresis_m")]
    public void Load_AMissingParameter_FailsNamingIt(string key)
    {
        var errors = ErrorsAfter(Terraforming, root => Assert.True(root.Remove(key)));

        Assert.Contains(errors, error => Names(error, key));
    }

    [Theory]
    [InlineData("stone", null)]
    [InlineData("wood", null)]
    [InlineData("stone", "wall_work_per_m2_h")]
    [InlineData("stone", "wall_demolition_work_per_m2_h")]
    [InlineData("wood", "max_wall_height_m")]
    [InlineData("wood", "wall_material_per_m2_m3")]
    public void Load_AMissingWallMaterialValue_FailsNamingIt(string material, string? key)
    {
        var errors = ErrorsAfter(Terraforming, root =>
        {
            var walls = root["wall_materials"]!.AsObject();
            Assert.True(key is null ? walls.Remove(material) : walls[material]!.AsObject().Remove(key));
        });

        Assert.Contains(errors, error => Names(error, key ?? material));
    }

    // CA-35, one wrong value per case.
    [Theory]
    [InlineData("outcrop_rock_work_factor", "25")]
    [InlineData("max_batter_width_m", "5")]
    [InlineData("underwater_min_depth_m", "0.009")]
    [InlineData("underwater_min_depth_m", "0.21")]
    [InlineData("underwater_hysteresis_m", "0")]
    [InlineData("segment_size_m", "3")]
    [InlineData("rock_work_increase_per_m", "2")]
    [InlineData("massive_rock_work_factor", "5.9")]
    [InlineData("massive_rock_work_factor", "41")]
    [InlineData("stockpile_preparation_h", "-1")]
    public void Load_AWrongParameter_FailsNamingIt(string key, string value)
    {
        var errors = ErrorsAfter(Terraforming, root => root[key] = JsonNode.Parse(value));

        Assert.Contains(errors, error => Names(error, key));
    }

    [Fact]
    public void Load_ANegativeDemolitionWork_FailsNamingIt()
    {
        var errors = ErrorsAfter(
            Terraforming, root => root["wall_materials"]!["wood"]!["wall_demolition_work_per_m2_h"] = -1);

        Assert.Contains(errors, error => Names(error, "wall_demolition_work_per_m2_h"));
    }

    [Theory]
    [InlineData("segment_size_m", "2")]
    [InlineData("segment_size_m", "16")]
    [InlineData("massive_rock_work_factor", "6")]
    [InlineData("massive_rock_work_factor", "40")]
    [InlineData("stockpile_preparation_h", "0")]
    [InlineData("underwater_min_depth_m", "0.01")]
    [InlineData("underwater_min_depth_m", "0.2")]
    public void Load_AValueOnTheBoundary_IsAccepted(string key, string value)
    {
        var errors = ErrorsAfter(Terraforming, root => root[key] = JsonNode.Parse(value));

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("silt", 5, "max_batter_angle_deg")]
    [InlineData("silt", 90, "max_batter_angle_deg")]
    [InlineData("silt", 20, "max_batter_angle_deg")]
    public void Load_AWrongBatterAngleOfASoil_FailsNamingIt(string substrate, int angle, string named)
    {
        var errors = ErrorsAfter(Substrates, root => EntryOf(root, substrate)["max_batter_angle_deg"] = angle);

        Assert.Contains(errors, error => Names(error, named));
    }

    [Fact]
    public void Load_ARepeatedSubstrate_FailsNamingIt()
    {
        var errors = ErrorsAfter(
            Substrates,
            root => root[SubstrateBinding.Name]!.AsArray().Add(EntryOf(root, "silt").DeepClone()));

        Assert.Contains(errors, error => error.File == Substrates && Names(error, "silt"));
    }

    // Without a soil there is no angle for a fill (rule 8). The base load would fail for other reasons too,
    // so the rule is asked alone.
    [Fact]
    public void Rules_NoSoilSubstrate_FailsNamingTheAngle()
    {
        var tables = new Dictionary<string, ContentFile>
        {
            [TerraformingBinding.Name] = ContentOf(Terraforming, _ => { }),
            [SubstrateBinding.Name] = ContentOf(Substrates, root =>
            {
                foreach (var entry in root[SubstrateBinding.Name]!.AsArray())
                {
                    entry!["type"] = "rock";
                }
            }),
        };

        var error = Assert.Single(new TerraformingRules().Validate(tables));

        Assert.Contains("max_batter_angle_deg", error.Reason, StringComparison.Ordinal);
    }

    private static TerraformingParameters ParametersOf(ContentSet content)
    {
        var table = (IContentTable<TerraformingParameters>)content.Tables[TerraformingBinding.Name];
        return table.Get(table.IdOf(TerraformingBinding.Name));
    }

    private static bool Names(ContentError error, string name) =>
        error.ToString()!.Contains(name, StringComparison.Ordinal);

    private static JsonObject EntryOf(JsonObject root, string substrate) =>
        root[SubstrateBinding.Name]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == substrate)!
            .AsObject();

    /// <returns>The errors of the base game with one of its files edited.</returns>
    private List<ContentError> ErrorsAfter(string file, Action<JsonObject> edit)
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        File.WriteAllText(Path.Combine(_folder.FullName, file), EditedRoot(file, edit).ToJsonString());
        try
        {
            BaseGameContent.Load(_folder.FullName);
            return [];
        }
        catch (ContentLoadException failure)
        {
            return [.. failure.Errors];
        }
    }

    private static JsonObject EditedRoot(string file, Action<JsonObject> edit)
    {
        var path = Path.Combine(DataFolderTests.Find(), file);
        Assert.True(File.Exists(path), $"No data file at {path}");
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        edit(root);
        return root;
    }

    private static ContentFile ContentOf(string file, Action<JsonObject> edit)
    {
        var text = EditedRoot(file, edit).ToJsonString();
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        return new ContentFile(file, document);
    }
}
