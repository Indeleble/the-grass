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
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Movement, paths and footbridge data of roads ("Parameters" of the specification, CA-20).</summary>
public sealed class RoadMovementDataTests
{
    [Fact]
    public void BaseData_SubstrateSurfaceFactors_HaveTheApprovedValues()
    {
        var movement = BaseMovement();

        Assert.Equal(
            [
                new SubstrateSurfaceFactor("clay", new Ratio(17, 20)),
                new SubstrateSurfaceFactor("gravel", new Ratio(9, 10)),
                new SubstrateSurfaceFactor("rock", new Ratio(4, 5)),
                new SubstrateSurfaceFactor("sand", new Ratio(7, 10)),
                new SubstrateSurfaceFactor("silt", new Ratio(9, 10)),
            ],
            movement.SubstrateSurfaceFactors);
    }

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

    // A data mod can add a substrate but cannot change a parameter file, so the load cannot ask for its factor.
    [Fact]
    public void Validate_SubstrateWithoutFactor_IsAccepted()
    {
        var errors = ErrorsOf(root => root["substrate_surface_factors"]!.AsArray().RemoveAt(0));

        Assert.Empty(errors);
    }

    [Fact]
    public void BaseData_EverySubstrate_HasItsFactor()
    {
        var content = DataFolderTests.LoadBaseGame();
        var substrates = (IContentTable<Substrate>)content.Tables[SubstrateBinding.Name];

        var factors = BaseMovement().SubstrateSurfaceFactors;

        Assert.Equal(substrates.Count, factors.Length);
        Assert.All(factors, factor => substrates.IdOf(factor.Substrate));
    }

    [Fact]
    public void Validate_SubstrateWithTwoFactors_IsRejectedNamingIt()
    {
        var errors = ErrorsOf(root =>
        {
            var list = root["substrate_surface_factors"]!.AsArray();
            list.Add(list[0]!.DeepClone());
        });

        var error = Assert.Single(errors);
        Assert.Contains("'gravel'", error.Reason, StringComparison.Ordinal);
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
            [SubstrateBinding.Name] = Edited(SubstrateBinding.DataPath, _ => { }),
        };

        return new RoadMovementValidator().Validate(tables).ToList();
    }

    private static ContentFile Edited(string relative, Action<JsonObject> edit)
    {
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        var root = JsonNode.Parse(text, null, options)!.AsObject();
        edit(root);
        Assert.True(JsoncReader.TryRead(relative, root.ToJsonString(), out var document, out var error), error?.ToString());
        return new ContentFile(relative, document);
    }
}
