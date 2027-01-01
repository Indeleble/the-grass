using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Vegetation;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The grass and the fertility of each substrate against their real schema (vegetacion 002 and 040).</summary>
public sealed class VegetationParametersTests : IDisposable
{
    private const string Moisture = "provisional_moisture";

    private static readonly ProvisionalMoistureParameters ApprovedMoisture =
        new() { NearWaterPct = 60, FullDistanceM = 4, ReachM = 12, DryGroundPct = 10 };

    private static readonly JsonDocumentOptions Jsonc =
        new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-vegetation-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_Grass_IsThatOfTheSpecification()
    {
        var expected = new HerbParameters
        {
            MinSoilFactor = 0.05,
            MinMoisturePct = 15,
            MaxMoisturePct = 100,
            MoistureMarginPct = 5,
            MoistureMemoryDays = 10,
            MinFertility = 0,
            OptimalFertility = 20,
            ShadeTolerance = 0.5,
            CropCoefficient = 0.6,
            GrowthPerDay = 0.05,
            WitheringPerDay = 0.03,
            BiomassKgPerM2 = 0.3,
        };

        Assert.Equal(expected, ParametersOf(DataFolderTests.LoadBaseGame()).Herb);
    }

    [Fact]
    public void BaseData_SoilSubstrates_HaveTheApprovedFertility()
    {
        var fertility = ParametersOf(DataFolderTests.LoadBaseGame()).Fertility;

        Assert.Equal(
            [("gravel", 2.5), ("sand", 7.5), ("silt", 20), ("clay", 25)],
            fertility.Select(entry => (entry.SubstrateId, entry.Fertility)));
    }

    // vegetacion 040, F1 «Provisional para el MVP».
    [Fact]
    public void BaseData_ProvisionalMoisture_IsThatOfTheSpecification() =>
        Assert.Equal(ApprovedMoisture, ParametersOf(DataFolderTests.LoadBaseGame()).ProvisionalMoisture);

    // vegetacion 040: a file of version 1 did not know the block.
    [Fact]
    public void Load_VersionOne_IsMigratedWithTheProvisionalMoistureOfTheBaseGame()
    {
        var content = Load(data =>
        {
            data["schema_version"] = 1;
            data.Remove(Moisture);
        });

        Assert.Equal(ApprovedMoisture, ParametersOf(content).ProvisionalMoisture);
    }

    [Fact]
    public void Load_VersionTwoWithoutProvisionalMoisture_IsRejectedNamingIt()
    {
        var error = Assert.Single(Rejected(data => data.Remove(Moisture)));

        Assert.Contains(Moisture, error.Key + error.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("near_water_pct", "-0.1")]
    [InlineData("near_water_pct", "100.1")]
    [InlineData("full_distance_m", "-0.1")]
    [InlineData("full_distance_m", "30.1")]
    [InlineData("reach_m", "-0.1")]
    [InlineData("reach_m", "30.1")]
    [InlineData("dry_ground_pct", "-0.1")]
    [InlineData("dry_ground_pct", "100.1")]
    public void Load_ProvisionalMoistureOutOfItsRange_IsRejectedNamingTheKey(string key, string written)
    {
        var errors = Rejected(data => data[Moisture]![key] = JsonNode.Parse(written));

        Assert.All(
            errors, error => Assert.Equal((VegetationBinding.DataPath, $"{Moisture}.{key}"), (error.File, error.Key)));
    }

    [Theory]
    [InlineData("full_distance_m", "12")]
    [InlineData("full_distance_m", "12.5")]
    [InlineData("dry_ground_pct", "60")]
    [InlineData("dry_ground_pct", "61")]
    public void Load_ProvisionalMoistureBackwards_IsRejectedNamingTheKey(string key, string written)
    {
        var error = Assert.Single(Rejected(data => data[Moisture]![key] = JsonNode.Parse(written)));

        Assert.Equal((VegetationBinding.DataPath, $"{Moisture}.{key}"), (error.File, error.Key));
        Assert.StartsWith(key, error.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("gravel")]
    [InlineData("clay")]
    public void Load_SoilSubstrateWithoutFertility_IsRejectedNamingIt(string substrate)
    {
        var error = Assert.Single(Rejected(data => Fertilities(data).Remove(Fertility(data, substrate))));

        Assert.Equal(
            (VegetationBinding.DataPath, "substrate_fertility"), (error.File, error.Key));
        Assert.Contains($"'{substrate}'", error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_RockWithFertility_IsRejectedNamingIt()
    {
        var error = Assert.Single(Rejected(data =>
            Fertilities(data).Add(JsonNode.Parse("""{ "substrate": "rock", "fertility": 1 }"""))));

        Assert.Equal((VegetationBinding.DataPath, "substrate_fertility.4.substrate"), (error.File, error.Key));
        Assert.Contains("'rock'", error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_FertilityOfAnUnknownSubstrate_IsRejectedNamingIt()
    {
        var errors = Rejected(data =>
            Fertilities(data).Add(JsonNode.Parse("""{ "substrate": "mud", "fertility": 1 }""")));

        Assert.Contains(errors, error => error.Reason.Contains("mud", StringComparison.Ordinal));
    }

    [Fact]
    public void Load_SubstrateWithTwoFertilities_IsRejectedNamingIt()
    {
        var error = Assert.Single(Rejected(data =>
            Fertilities(data).Add(JsonNode.Parse("""{ "substrate": "sand", "fertility": 1 }"""))));

        Assert.Equal((VegetationBinding.DataPath, "substrate_fertility.4.substrate"), (error.File, error.Key));
        Assert.Contains("'sand'", error.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("min_soil_factor_herb", "-0.01")]
    [InlineData("min_soil_factor_herb", "0.31")]
    [InlineData("herb_min_moisture_pct", "-1")]
    [InlineData("herb_max_moisture_pct", "101")]
    [InlineData("herb_moisture_margin_pct", "0.9")]
    [InlineData("herb_moisture_margin_pct", "50.1")]
    [InlineData("herb_moisture_memory_days", "0.9")]
    [InlineData("herb_moisture_memory_days", "366")]
    [InlineData("herb_min_fertility", "-1")]
    [InlineData("herb_optimal_fertility", "101")]
    [InlineData("herb_shade_tolerance", "-0.01")]
    [InlineData("herb_shade_tolerance", "1.01")]
    [InlineData("herb_crop_coefficient", "-0.01")]
    [InlineData("herb_crop_coefficient", "1.51")]
    [InlineData("herb_growth_per_day", "0.0009")]
    [InlineData("herb_growth_per_day", "0.51")]
    [InlineData("herb_withering_per_day", "0.0009")]
    [InlineData("herb_withering_per_day", "0.51")]
    [InlineData("herb_biomass_kg_m2", "-0.01")]
    [InlineData("herb_biomass_kg_m2", "2.01")]
    public void Load_ValueOutOfItsSafeRange_IsRejectedNamingTheKey(string key, string written)
    {
        var errors = Rejected(data => data[key] = JsonNode.Parse(written));

        Assert.All(errors, error => Assert.Equal((VegetationBinding.DataPath, key), (error.File, error.Key)));
    }

    [Theory]
    [InlineData("-0.1")]
    [InlineData("100.1")]
    public void Load_FertilityOutOfItsRange_IsRejectedNamingTheKey(string written)
    {
        var error = Assert.Single(Rejected(data => Fertility(data, "silt")["fertility"] = JsonNode.Parse(written)));

        Assert.Equal((VegetationBinding.DataPath, "substrate_fertility.2.fertility"), (error.File, error.Key));
    }

    [Theory]
    [InlineData("herb_min_moisture_pct", "100")]
    [InlineData("herb_min_fertility", "20")]
    public void Load_LowerBoundNotBelowTheUpperOne_IsRejectedByName(string key, string written)
    {
        var error = Assert.Single(Rejected(data => data[key] = JsonNode.Parse(written)));

        Assert.Equal((VegetationBinding.DataPath, key), (error.File, error.Key));
    }

    [Fact]
    public void ContentHash_AnyValueChanged_Differs()
    {
        var baseline = ParametersOf(DataFolderTests.LoadBaseGame());
        var herb = baseline.Herb;
        HerbParameters[] herbs =
        [
            herb with { MinSoilFactor = 9 }, herb with { MinMoisturePct = 9 }, herb with { MaxMoisturePct = 9 },
            herb with { MoistureMarginPct = 9 }, herb with { MoistureMemoryDays = 9 },
            herb with { MinFertility = 9 }, herb with { OptimalFertility = 9 }, herb with { ShadeTolerance = 9 },
            herb with { CropCoefficient = 9 }, herb with { GrowthPerDay = 9 }, herb with { WitheringPerDay = 9 },
            herb with { BiomassKgPerM2 = 9 },
        ];
        var moisture = baseline.ProvisionalMoisture;
        ProvisionalMoistureParameters[] moistures =
        [
            moisture with { NearWaterPct = 9 }, moisture with { FullDistanceM = 9 },
            moisture with { ReachM = 9 }, moisture with { DryGroundPct = 9 },
        ];
        var changed = herbs.Select(other => baseline with { Herb = other })
            .Concat(moistures.Select(other => baseline with { ProvisionalMoisture = other }))
            .Append(baseline with { Fertility = baseline.Fertility.SetItem(0, new("gravel", 9)) })
            .Append(baseline with { Fertility = baseline.Fertility.RemoveAt(0) });

        Assert.All(changed, parameters => Assert.NotEqual(HashOf(baseline), HashOf(parameters)));
    }

    private static string HashOf(VegetationParameters parameters)
    {
        var entry = new ContentEntry<VegetationParameters>(VegetationBinding.Name, parameters, ContentLoader.BaseOrigin);
        return ContentSet.Create(new System.Collections.Generic.Dictionary<string, object>
        {
            [VegetationBinding.Name] = new ContentTable<VegetationParameters>([entry]),
        }).Hash;
    }

    private static VegetationParameters ParametersOf(ContentSet content)
    {
        Assert.Contains(VegetationBinding.Name, content.Tables.Keys);
        var table = Assert.IsAssignableFrom<IContentTable<VegetationParameters>>(content.Tables[VegetationBinding.Name]);
        return table.Get(table.IdOf(VegetationBinding.Name));
    }

    private static JsonArray Fertilities(JsonObject data) => data["substrate_fertility"]!.AsArray();

    private static JsonNode Fertility(JsonObject data, string substrate) =>
        Fertilities(data).Single(entry => (string?)entry!["substrate"] == substrate)!;

    private System.Collections.Generic.IReadOnlyList<ContentError> Rejected(Action<JsonObject> change) =>
        Assert.Throws<ContentLoadException>(() => Load(change)).Errors;

    // The base files of the grass and of the substrates, with the first one changed.
    private ContentSet Load(Action<JsonObject> change)
    {
        Copy(SubstrateBinding.DataPath);
        Copy(Path.ChangeExtension(SubstrateBinding.DataPath, ".schema.json"));
        Copy(Path.ChangeExtension(VegetationBinding.DataPath, ".schema.json"));
        var data = JsonNode.Parse(
            File.ReadAllText(Path.Combine(DataFolderTests.Find(), VegetationBinding.DataPath)),
            documentOptions: Jsonc)!.AsObject();
        change(data);
        File.WriteAllText(Path.Combine(_folder.FullName, VegetationBinding.DataPath), data.ToJsonString());

        return new ContentLoader(
            _folder.FullName, [SubstrateBinding.Table], [], parameters: [VegetationBinding.Parameters]).Load();
    }

    private void Copy(string path)
    {
        var target = Path.Combine(_folder.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(Path.Combine(DataFolderTests.Find(), path), target, overwrite: true);
    }
}
