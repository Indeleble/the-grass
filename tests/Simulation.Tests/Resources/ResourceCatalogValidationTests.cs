using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>The schema of the catalogue of resources and its cross checks (recursos-y-materiales 002).</summary>
public sealed class ResourceCatalogValidationTests : IDisposable
{
    private const string ModName = "mod_a";
    private const string SchemaPath = "resources/resources.schema.json";
    private const string UsesData = "test/uses.jsonc";
    private const string UsesSchema = "test/uses.schema.json";

    private const string Catalogue = """
        { "$schema": "resources.schema.json", "schema_version": 1,
          "resource_tags": [ { "id": "construction" }, { "id": "fill" } ],
          "resource_attributes": [
            { "id": "substrate", "kind": "discrete", "values_from": "soil_substrates" },
            { "id": "soil", "kind": "discrete" },
            { "id": "ph", "kind": "continuous" }
          ],
          "resources": [
            { "id": "earth", "unit": "m3", "mass_per_unit_kg": 1600, "tags": ["fill"], "attributes": [
              { "id": "substrate", "values": ["sand", "clay"] },
              { "id": "soil", "values": ["with", "without"] },
              { "id": "ph", "min": 3.5, "max": 10 } ] },
            { "id": "wood", "unit": "m3", "mass_per_unit_kg": 600, "tags": ["construction"], "attributes": [] },
            { "id": "food", "unit": "kg", "mass_per_unit_kg": 1, "tags": [], "attributes": [] }
          ] }
        """;

    private static readonly string[] TagsOfEarth = ["fill"];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-resources-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void Load_ValidCatalogue_TypesUnitMassTagsAndAttributes()
    {
        var resources = TableOf(Load(_ => { }).Content);

        var earth = resources.Get(resources.IdOf("earth"));
        Assert.Equal((ResourceUnit.CubicMetre, new Mass(1_600_000)), (earth.Unit, earth.MassPerUnit));
        Assert.Equal(TagsOfEarth, earth.Tags);
        Assert.Equal(["ph", "soil", "substrate"], earth.Attributes.Select(attribute => attribute.Id));
        var substrate = Assert.IsType<DiscreteAttributeDefinition>(earth.Attributes[2]);
        Assert.Equal(["clay", "sand"], substrate.Values);
        var ph = Assert.IsType<ContinuousAttributeDefinition>(earth.Attributes[0]);
        Assert.Equal((3.5, 10), (ph.Minimum, ph.Maximum));
    }

    // CA-03
    [Fact]
    public void Load_DataCitingAResourceThatDoesNotExist_IsRejectedNamingTheDatumAndTheId()
    {
        var errors = ErrorsOf(_ => { }, cited: "roble_tablon");

        var error = Assert.Single(errors);
        Assert.Equal(UsesData, error.File);
        Assert.Contains("roble_tablon", error.Reason, StringComparison.Ordinal);
    }

    // CA-03b
    [Theory]
    [InlineData("""{ "id": "x", "unit": "m3", "mass_per_unit_kg": 1, "tags": ["magic"], "attributes": [] }""", "magic")]
    [InlineData(
        """{ "id": "x", "unit": "m3", "mass_per_unit_kg": 1, "tags": [], "attributes": [ { "id": "shine", "values": ["a"] } ] }""",
        "shine")]
    public void Load_UndeclaredTagOrAttribute_IsRejectedNamingTheField(string resource, string undeclared)
    {
        var errors = ErrorsOf(root => List(root, "resources").Add(JsonNode.Parse(resource)));

        var error = Assert.Single(errors);
        Assert.StartsWith("resources.x.", error.Key, StringComparison.Ordinal);
        Assert.Contains(undeclared, error.Reason, StringComparison.Ordinal);
    }

    // CA-03b and CA-REC002-4: 'peat' is in no catalogue and 'rock' is not soil.
    [Theory]
    [InlineData("peat")]
    [InlineData("rock")]
    public void Load_EarthWithASubstrateThatIsNotASoilOfTheCatalogue_IsRejected(string substrate)
    {
        var errors = ErrorsOf(root => Attribute(root, "earth", "substrate")["values"] = new JsonArray(substrate));

        var error = Assert.Single(errors);
        Assert.StartsWith("resources.earth.attributes", error.Key, StringComparison.Ordinal);
        Assert.Contains(substrate, error.Reason, StringComparison.Ordinal);
    }

    // CA-03b
    [Fact]
    public void LoadWithMods_ModWithAnUnknownUnit_IsRejectedNamingTheField()
    {
        var loaded = Load(
            _ => { },
            Add("resources", """{ "id": "x", "unit": "fanega", "mass_per_unit_kg": 1, "tags": [], "attributes": [] }"""));

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.Equal("resources.x.unit", error.Key);
    }

    // CA-03b
    [Fact]
    public void LoadWithMods_ModAddingAResourceWithANewDeclaredTag_IsAccepted()
    {
        var loaded = Load(
            _ => { },
            Add("resource_tags", """{ "id": "fodder" }"""),
            Add("resources", """{ "id": "hay", "unit": "m3", "mass_per_unit_kg": 90, "tags": ["fodder"], "attributes": [] }"""));

        Assert.Empty(loaded.WithError);
        var resources = TableOf(loaded.Content);
        Assert.Equal(["fodder"], resources.Get(resources.IdOf("hay")).Tags);
    }

    // CA-04
    [Fact]
    public void LoadWithMods_ModThatDefinesAResourceAlreadyDefined_IsRejected()
    {
        var loaded = Load(
            _ => { },
            Add("resources", """{ "id": "wood", "unit": "m3", "mass_per_unit_kg": 500, "tags": [], "attributes": [] }"""));

        var rejected = Assert.Single(loaded.WithError);
        Assert.Contains(rejected.Errors, error => error.Key!.Contains("wood", StringComparison.Ordinal));
        var resources = TableOf(loaded.Content);
        Assert.Equal(new Mass(600_000), resources.Get(resources.IdOf("wood")).MassPerUnit);
    }

    // CA-REC002-4: the loaded declaration is what an amount is checked against.
    [Theory]
    [InlineData("without", 3_500, true)]
    [InlineData("without", 3_499, false)]
    [InlineData("without", 10_001, false)]
    [InlineData("frozen", 5_000, false)]
    public void LoadedCatalogue_ValueOutsideTheDeclaredOnes_IsRejectedInALot(string soil, long ph, bool accepted)
    {
        var resources = TableOf(Load(_ => { }).Content);

        var failure = Record.Exception(() => Lot.Create(
            resources, "earth", 1, [("substrate", "clay"), ("soil", soil)], [("ph", ph)]));

        Assert.Equal(accepted, failure is null);
    }

    [Theory]
    [InlineData("ph", """{ "id": "ph", "values": ["a"] }""")]
    [InlineData("ph", """{ "id": "ph", "min": 11, "max": 10 }""")]
    [InlineData("ph", """{ "id": "ph", "min": 1 }""")]
    [InlineData("soil", """{ "id": "soil", "min": 0, "max": 1 }""")]
    [InlineData("soil", """{ "id": "soil" }""")]
    [InlineData("soil", """{ "id": "soil", "values": [] }""")]
    [InlineData("soil", """{ "id": "soil", "values": ["with", "with"] }""")]
    [InlineData("soil", """{ "id": "ph", "min": 0, "max": 1 }""")]
    public void Load_AttributeDeclaredWrongly_IsRejectedNamingTheResource(string replaced, string written)
    {
        var errors = ErrorsOf(root =>
        {
            var attributes = List(root, "resources")[0]!["attributes"]!.AsArray();
            var index = attributes.IndexOf(Attribute(root, "earth", replaced));
            attributes[index] = JsonNode.Parse(written);
        });

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.StartsWith("resources.earth.attributes", error.Key, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("wood", "0")]
    [InlineData("wood", "-1")]
    [InlineData("food", "2")]
    [InlineData("wood", "0.0001")]
    public void Load_WrongMassPerUnit_IsRejectedNamingTheField(string id, string mass)
    {
        var errors = ErrorsOf(root => Entry(root, id)["mass_per_unit_kg"] = JsonNode.Parse(mass));

        var error = Assert.Single(errors);
        Assert.Equal($"resources.{id}.mass_per_unit_kg", error.Key);
    }

    [Theory]
    [InlineData("Roble")]
    [InlineData("leña")]
    [InlineData("wood")]
    public void Load_IdNotLowerCaseAsciiOrRepeated_IsRejected(string id)
    {
        var errors = ErrorsOf(root => Entry(root, "food")["id"] = id);

        Assert.NotEmpty(errors);
    }

    [Fact]
    public void Load_SeveralFaults_ComeInTheSameOrderEveryTime()
    {
        Action<JsonObject> faults = root =>
        {
            Entry(root, "wood")["tags"] = new JsonArray("magic");
            Entry(root, "food")["tags"] = new JsonArray("wonder");
        };

        var first = ErrorsOf(faults);

        Assert.Equal(2, first.Count);
        Assert.Equal(first, ErrorsOf(faults));
    }

    private static JsonArray List(JsonObject root, string table) => root[table]!.AsArray();

    private static JsonObject Entry(JsonObject root, string id) =>
        List(root, "resources").Single(entry => entry!["id"]!.GetValue<string>() == id)!.AsObject();

    private static JsonNode Attribute(JsonObject root, string resource, string id) =>
        Entry(root, resource)["attributes"]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == id)!;

    private static IContentTable<ResourceDefinition> TableOf(ContentSet content) =>
        Assert.IsAssignableFrom<IContentTable<ResourceDefinition>>(content.Tables[ResourceCatalogBinding.Name]);

    private List<ContentError> ErrorsOf(Action<JsonObject> edit, string cited = "wood")
    {
        var failure = Record.Exception(() => Load(edit, cited, []));
        return failure is null ? [] : [.. Assert.IsType<ContentLoadException>(failure).Errors];
    }

    private LoadedContent Load(Action<JsonObject> edit, params SourcedChange[] changes) => Load(edit, "wood", changes);

    private LoadedContent Load(Action<JsonObject> edit, string cited, SourcedChange[] changes)
    {
        var root = JsonNode.Parse(Catalogue)!.AsObject();
        edit(root);
        Write(ResourceCatalogBinding.DataPath, root.ToJsonString());
        Copy(SchemaPath);
        Copy(SubstrateBinding.DataPath);
        Copy(Path.ChangeExtension(SubstrateBinding.DataPath, ".schema.json"));
        Write(UsesData, $$"""
            { "$schema": "uses.schema.json", "schema_version": 1, "uses": [ { "id": "wall", "resource": "{{cited}}" } ] }
            """);
        Write(UsesSchema, """
            { "type": "object", "properties": { "uses": { "type": "array", "items": { "type": "object",
              "properties": { "id": { "type": "string" }, "resource": { "type": "string", "x-ref": "resources" } } } } } }
            """);

        var uses = TableBinding.Of("uses", UsesData, new SchemaMigrations(1), (_, _) => new Use());
        return new ContentLoader(
            _folder.FullName,
            [SubstrateBinding.Table, .. ResourceCatalogBinding.Tables, uses],
            [new ResourceCrossValidator()],
            changes.Length == 0 ? null : [new SourcedLayer(ModName, changes)]).LoadWithMods();
    }

    private static SourcedChange Add(string table, string entry)
    {
        Assert.True(JsoncReader.TryRead($"{ModName}/{table}.jsonc", $"{{ \"e\": {entry} }}", out var document, out _));
        return new SourcedChange(table, LayerOperation.Add, new ContentFile($"{ModName}/{table}.jsonc", document), "/e");
    }

    private void Copy(string relative) =>
        Write(relative, File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative)));

    private void Write(string relative, string text)
    {
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, text);
    }

    private sealed record Use : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
        }
    }
}
