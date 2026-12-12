using System;
using System.Collections.Generic;
using System.Globalization;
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

/// <summary>
/// The provisional list of species and the restrictions the starting plants put on it (generation rule 8 and
/// F4; generacion-del-mapa 004).
/// </summary>
public sealed class SpeciesDataTests : IDisposable
{
    private const string Species = "ecology/vegetation/species.jsonc";
    private const string Map = "world/map_generation/map_generation.jsonc";
    private const string Time = "game/time/time.jsonc";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-species-");

    public void Dispose() => _folder.Delete(recursive: true);

    // The catalogue of vegetation, "Placement" and "Wood / firewood / residue".
    [Theory]
    [InlineData("poplar", 0, 12, 15, 40, "0.4", "0.2", "0.15", false, "0", false)]
    [InlineData("willow", 0, 6, 8, 30, "0.1", "0.15", "0.1", false, "0", false)]
    [InlineData("tamarisk", 0, 30, 8, 40, "0.05", "0.12", "0.08", false, "0", false)]
    [InlineData("broom", 20, 5000, 2, 30, "0", "0.02", "0.03", true, "0", false)]
    [InlineData("rosemary", 20, 5000, 1, 20, "0", "0.005", "0.01", true, "0", false)]
    [InlineData("thyme", 20, 5000, 1, 12, "0", "0", "0.002", true, "0", false)]
    [InlineData("prickly_pear", 0, 5000, 2, 40, "0", "0", "0.1", true, "6", true)]
    [InlineData("rush", 0, 3, 1, 15, "0", "0", "0.005", false, "0", false)]
    public void BaseData_Species_HasTheValuesOfItsCatalogue(
        string id, double minWaterM, double maxWaterM, int minAge, int maxAge,
        string timber, string firewood, string residue, bool xerophyte, string foodKg, bool formsPatch)
    {
        var table = TableOf(DataFolderTests.LoadBaseGame());

        var species = table.Get(table.IdOf(id));

        Assert.Equal((minWaterM, maxWaterM), (species.MinWaterDistanceM, species.MaxWaterDistanceM));
        Assert.Equal((minAge, maxAge), (species.MinPlacementAgeYears, species.MaxPlacementAgeYears));
        Assert.Equal(
            (CubicMetres(timber), CubicMetres(firewood), CubicMetres(residue)),
            (species.Timber, species.Firewood, species.Residue));
        Assert.Equal((xerophyte, Kilograms(foodKg), formsPatch), (species.IsXerophyte, species.AdultFood, species.FormsStartPatch));
    }

    [Theory]
    [InlineData("poplar", "clay,gravel,sand,silt")]
    [InlineData("prickly_pear", "gravel,sand,silt")]
    [InlineData("rush", "clay,sand,silt")]
    public void BaseData_Species_AdmitsTheSubstratesOfItsCatalogue(string id, string substrates)
    {
        var table = TableOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(substrates, string.Join(",", table.Get(table.IdOf(id)).Substrates));
    }

    // CA-11h: a plant that gives nothing at all would break the account of matter.
    [Theory]
    [InlineData("rush", "residue_per_plant_m3")]
    [InlineData("willow", null)]
    public void Load_SpeciesThatGivesNothing_IsRejectedNamingIt(string id, string? onlyKey)
    {
        var errors = ErrorsOf(species: root =>
        {
            foreach (var key in onlyKey is null
                ? ["timber_per_plant_m3", "firewood_per_plant_m3", "residue_per_plant_m3"]
                : new[] { onlyKey })
            {
                Set(root, id, key, 0);
            }
        });

        Assert.Contains(errors, error => error.Reason.Contains($"'{id}'", StringComparison.Ordinal));
    }

    // CA-11h
    [Theory]
    [InlineData("timber_per_plant_m3", "0.001")]
    [InlineData("residue_per_plant_m3", "0")]
    public void Load_XerophyteWithTimberOrWithoutResidue_IsRejectedNamingIt(string key, string written)
    {
        var errors = ErrorsOf(species: root => Set(root, "thyme", key, Number(written)));

        Assert.Contains(errors, error => error.Reason.Contains("'thyme'", StringComparison.Ordinal));
    }

    // CA-11h: amounts cannot be negative.
    [Theory]
    [InlineData("timber_per_plant_m3")]
    [InlineData("firewood_per_plant_m3")]
    [InlineData("residue_per_plant_m3")]
    public void Load_NegativeAmount_IsRejected(string key)
    {
        var errors = ErrorsOf(species: root => Set(root, "poplar", key, -0.001m));

        Assert.Contains(errors, error => error.Key == $"species.poplar.{key}");
    }

    [Fact]
    public void Load_UnknownSubstrate_IsRejected()
    {
        var errors = ErrorsOf(species: root => Entry(root, "poplar")["substrates"] = new JsonArray("marl"));

        Assert.Contains(errors, error => error.Reason.Contains("marl", StringComparison.Ordinal));
    }

    // V15: 15 per ha over a radius of 300 m holds 424.1 plants.
    [Theory]
    [InlineData(424, false)]
    [InlineData(425, true)]
    public void Load_StartPlantsAgainstTheirDensity_AreCheckedByV15(int plants, bool rejected)
    {
        var errors = ErrorsOf(map: root => root["max_start_plants_world"] = plants);

        Assert.Equal(rejected ? ["V15"] : [], RulesOf(errors));
    }

    // V16: 15 poplars of 0.4 m3 give the 6 m3 of timber.
    [Theory]
    [InlineData(15, false)]
    [InlineData(14, true)]
    public void Load_TimberOfTheStartPlants_IsCheckedByV16(int plants, bool rejected)
    {
        var errors = ErrorsOf(map: root =>
        {
            root["max_start_plants_world"] = plants;
            root["min_start_firewood_m3"] = 0;
        });

        Assert.Equal(rejected ? ["V16"] : [], RulesOf(errors));
    }

    // CA-11n: 7 m3 times a calendar factor of 6.0875 asks for 42.6 m3 of firewood.
    [Theory]
    [InlineData(240, false)]
    [InlineData(200, true)]
    public void Load_FirewoodOfTheStartPlants_IsCheckedByV21(int plants, bool rejected)
    {
        var errors = ErrorsOf(map: root => root["max_start_plants_world"] = plants);

        Assert.Equal(rejected ? ["V21"] : [], RulesOf(errors));
    }

    // CA-11n asks for a factor of 1; the longest season gives 1.0146, the nearest data can write.
    [Fact]
    public void Load_FirewoodWithALongSeason_NeedsFarFewerPlants()
    {
        var errors = ErrorsOf(
            map: root => root["max_start_plants_world"] = 40, time: root => root["days_per_season"] = 90);

        Assert.Empty(errors);
    }

    // V16 and V21 read the viable species of most timber: without the poplar it is the willow.
    [Fact]
    public void Load_BestTimberNotViableAtTheStart_IsNotCountedOn()
    {
        var errors = ErrorsOf(species: root => Entry(root, "poplar")["substrates"] = new JsonArray("gravel"));

        var error = Assert.Single(errors);
        Assert.StartsWith("V21:", error.Reason, StringComparison.Ordinal);
        Assert.Contains("willow", error.Reason, StringComparison.Ordinal);
    }

    // V23: 974 prickly pears of 6 kg give exactly the bridge of 960 kg at 6.0875.
    [Theory]
    [InlineData("960", false)]
    [InlineData("960.001", true)]
    public void Load_FoodOfThePatch_IsCheckedByV23(string bridgeKg, bool rejected)
    {
        var errors = ErrorsOf(species: root => root["start_patch_bridge_food_kg"] = Number(bridgeKg));

        Assert.Equal(rejected ? ["V23"] : [], RulesOf(errors));
    }

    // V23: the cap of the patch cannot be below its minimum.
    [Theory]
    [InlineData(974, false)]
    [InlineData(973, true)]
    public void Load_PatchCapBelowItsMinimum_IsCheckedByV23(int cap, bool rejected)
    {
        var errors = ErrorsOf(map: root => root["max_nopal_patch_plants_world"] = cap);

        Assert.Equal(rejected ? ["V23"] : [], RulesOf(errors));
    }

    // V24: 60 per ha outside the flat and its blend hold 1543.8 plants.
    [Theory]
    [InlineData(1543, false)]
    [InlineData(1544, true)]
    public void Load_PatchCapAgainstItsArea_IsCheckedByV24(int cap, bool rejected)
    {
        var errors = ErrorsOf(map: root => root["max_nopal_patch_plants_world"] = cap);

        Assert.Equal(rejected ? ["V24"] : [], RulesOf(errors));
    }

    [Fact]
    public void Load_NoSpeciesForThePatch_IsRejectedByV23()
    {
        var errors = ErrorsOf(species: root => Set(root, "prickly_pear", "forms_start_patch", false));

        Assert.Equal(["V23"], RulesOf(errors));
    }

    [Fact]
    public void ContentHash_AnyChangedValueOfASpecies_Differs()
    {
        var before = Hash(_ => { });
        Action<JsonObject>[] changes =
        [
            root => Entry(root, "rush")["substrates"] = new JsonArray("clay"),
            root => Set(root, "rush", "min_water_distance_m", 1),
            root => Set(root, "rush", "max_water_distance_m", 4),
            root => Set(root, "rush", "min_placement_age_years", 2),
            root => Set(root, "rush", "max_placement_age_years", 16),
            root => Set(root, "rush", "timber_per_plant_m3", 0.001m),
            root => Set(root, "rush", "firewood_per_plant_m3", 0.001m),
            root => Set(root, "rush", "residue_per_plant_m3", 0.006m),
            root => Set(root, "rush", "is_xerophyte", true),
            root => Set(root, "rush", "adult_food_kg", 1),
            root => Set(root, "rush", "forms_start_patch", true),
        ];

        Assert.All(changes, change => Assert.NotEqual(before, Hash(change)));
    }

    private string Hash(Action<JsonObject> species)
    {
        Write(species, null, null);
        return Loader().Load().Hash;
    }

    private List<ContentError> ErrorsOf(
        Action<JsonObject>? species = null, Action<JsonObject>? map = null, Action<JsonObject>? time = null)
    {
        Write(species, map, time);
        var failure = Record.Exception(() => Loader().Load());
        return failure is null ? [] : [.. Assert.IsType<ContentLoadException>(failure).Errors];
    }

    private static string[] RulesOf(IEnumerable<ContentError> errors) =>
        errors.Select(error => error.Reason[..error.Reason.IndexOf(':', StringComparison.Ordinal)]).ToArray();

    private ContentLoader Loader() => new(
        _folder.FullName, [SubstrateBinding.Table, SpeciesBinding.Table, RoadTypeBinding.Table], [],
        parameters: [MapGenerationBinding.Parameters, RoadLimitsBinding.Parameters, WorldTimeBinding.Parameters]);

    private void Write(Action<JsonObject>? species, Action<JsonObject>? map, Action<JsonObject>? time)
    {
        Copy(SubstrateBinding.DataPath, null);
        Copy(RoadLimitsBinding.DataPath, null);
        Copy(RoadTypeBinding.DataPath, null);
        Copy(Species, species);
        Copy(Map, map);
        Copy(Time, time);
    }

    private void Copy(string relative, Action<JsonObject>? edit)
    {
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(relative, ".schema.json");
        File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative)), null, options)!
            .AsObject();
        edit?.Invoke(root);
        File.WriteAllText(target, root.ToJsonString());
    }

    private static JsonObject Entry(JsonObject root, string id) =>
        root["species"]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == id)!.AsObject();

    private static void Set(JsonObject root, string id, string key, JsonNode value) => Entry(root, id)[key] = value;

    private static decimal Number(string written) => decimal.Parse(written, CultureInfo.InvariantCulture);

    private static Volume CubicMetres(string written) => new((long)(Number(written) * 1_000_000));

    private static Mass Kilograms(string written) => new((long)(Number(written) * 1_000));

    private static IContentTable<PlantSpecies> TableOf(ContentSet content) =>
        Assert.IsAssignableFrom<IContentTable<PlantSpecies>>(content.Tables[SpeciesBinding.Name]);
}
