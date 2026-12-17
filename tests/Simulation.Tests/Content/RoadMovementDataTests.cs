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
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Movement, paths and footbridge data of roads ("Parameters" of the specification, CA-20).</summary>
public sealed class RoadMovementDataTests
{
    [Fact]
    public void BaseData_MudWadingAndTerrain_HaveTheApprovedValues()
    {
        var movement = BaseMovement();

        Assert.Equal(
            new RoadMudParameters { MudExcessMm = 2, MudDryingDaysWorld = 2, MudFactor = new Ratio(3, 5) },
            movement.Mud);
        Assert.Equal(
            new RoadWadingParameters { MaxWadeableDepthM = 0.5, WadingFactor = new Ratio(2, 5) }, movement.Wading);
        Assert.Equal(0.05, movement.WaterHysteresisM);
        Assert.Equal(new Ratio(3, 10), movement.MaxVegetationSlowdown);
        Assert.Equal(0.5, movement.MaxTerrainAdjustmentM);
    }

    [Fact]
    public void BaseData_Paths_HaveTheApprovedValues()
    {
        var paths = BaseMovement().Paths;

        Assert.Equal(
            new RoadPathParameters
            {
                SurfaceFactor = new Ratio(11, 10),
                InfiltrationFactor = new Ratio(7, 10),
                UseDecayPerDay = new Ratio(1, 20),
                CreationUse = 100,
                ErasureUse = 40,
            },
            paths);
    }

    [Fact]
    public void BaseData_Footbridge_HasTheApprovedValues()
    {
        var footbridge = BaseMovement().Footbridge;

        Assert.Equal(
            new FootbridgeParameters
            {
                MaxPierHeightM = 8,
                MinClearanceHeightM = 2,
                MaxPierSpacingM = 3,
                DeckWoodM3PerM = 0.15,
                PierWoodM3PerM2 = 0.05,
                DeckBuildHoursPerM = 4,
                PierBuildHoursPerM2 = 1,
                DismantleWorkFraction = new Ratio(1, 2),
            },
            footbridge);
    }

    // The node spacing and the walkable slope belong to limits.jsonc.
    [Theory]
    [InlineData("min_node_spacing_m")]
    [InlineData("max_walkable_slope_deg")]
    public void BaseData_ParametersOfTheLimits_AreNotRepeated(string key)
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), RoadMovementBinding.DataPath));

        Assert.DoesNotContain(key, text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(99.9, false)]
    [InlineData(100, true)]
    [InlineData(101, true)]
    public void Validate_ErasureAgainstCreationUse_MustStayBelowIt(double erasure, bool rejected)
    {
        var errors = ErrorsOf(root => root["paths"]!["path_erasure_use"] = (decimal)erasure);

        AssertRejection(errors, rejected, "path_erasure_use");
    }

    // The safe ranges keep the two apart, so the rejection is asked of the validator, past the schema.
    [Theory]
    [InlineData(0.49, false)]
    [InlineData(0.5, true)]
    [InlineData(0.51, true)]
    public void Validate_HysteresisAgainstTheWadeableDepth_MustStayBelowIt(double hysteresis, bool rejected)
    {
        var errors = ErrorsOf(root => root["water_hysteresis_m"] = (decimal)hysteresis);

        AssertRejection(errors, rejected, "water_hysteresis_m");
    }

    // The factors belong to the table of road surfaces (story 025).
    [Fact]
    public void BaseData_SubstrateSurfaceFactors_AreNotRepeated()
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), RoadMovementBinding.DataPath));

        Assert.DoesNotContain("surface_factors", text, StringComparison.Ordinal);
    }

    // F1 counts game days in a row, which only come whole.
    [Theory]
    [InlineData("2", false)]
    [InlineData("2.5", true)]
    public void Load_MudDryingDays_MustBeWhole(string days, bool rejected)
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-road-movement-");
        try
        {
            var root = BaseRoot(RoadMovementBinding.DataPath);
            root["mud"]!["mud_drying_days_world"] = JsonNode.Parse(days);
            Write(folder, RoadMovementBinding.DataPath, root);
            Write(folder, SubstrateBinding.DataPath, BaseRoot(SubstrateBinding.DataPath));
            var loader = new ContentLoader(
                folder.FullName, [SubstrateBinding.Table], [], parameters: [RoadMovementBinding.Parameters]);

            var failure = Record.Exception(() => loader.Load());

            Assert.Equal(rejected, failure is not null);
            if (failure is not null)
            {
                var error = Assert.Single(Assert.IsType<ContentLoadException>(failure).Errors);
                Assert.Contains("mud_drying_days_world", error.Key, StringComparison.Ordinal);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static void Write(DirectoryInfo folder, string relative, JsonObject root)
    {
        var target = Path.Combine(folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(relative, ".schema.json");
        File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(folder.FullName, schema));
        File.WriteAllText(target, root.ToJsonString());
    }

    private static void AssertRejection(List<ContentError> errors, bool rejected, string key)
    {
        if (!rejected)
        {
            Assert.Empty(errors);
            return;
        }

        var error = Assert.Single(errors);
        Assert.Equal(RoadMovementBinding.DataPath, error.File);
        Assert.Contains($"{key} = ", error.Reason, StringComparison.Ordinal);
    }

    private static RoadMovementParameters BaseMovement()
    {
        var content = DataFolderTests.LoadBaseGame();
        var table = (IContentTable<RoadMovementParameters>)content.Tables[RoadMovementBinding.Name];
        return table.Get(table.IdOf(RoadMovementBinding.Name));
    }

    private static List<ContentError> ErrorsOf(Action<JsonObject> edit)
    {
        var tables = new Dictionary<string, ContentFile>(StringComparer.Ordinal)
        {
            [RoadMovementBinding.Name] = Edited(RoadMovementBinding.DataPath, edit),
        };

        return new RoadMovementValidator().Validate(tables).ToList();
    }

    private static ContentFile Edited(string relative, Action<JsonObject> edit)
    {
        var root = BaseRoot(relative);
        edit(root);
        Assert.True(JsoncReader.TryRead(relative, root.ToJsonString(), out var document, out var error), error?.ToString());
        return new ContentFile(relative, document);
    }

    private static JsonObject BaseRoot(string relative)
    {
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        return JsonNode.Parse(text, null, options)!.AsObject();
    }
}
