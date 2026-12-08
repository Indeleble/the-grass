using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

// 'add_to' and 'remove_from' on lists of scalar values (ADR-0021 D12). A change names its entry by 'id' and
// gives, under the name of each list it changes, the values to add or to remove.
public class ListLayerOperationTests
{
    private const string BaseOrigin = "base";
    private const string ModA = "mod_a";
    private const string ModB = "mod_b";
    private const string TableName = "resources";

    private const string Schema = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "type": "object",
          "required": ["$schema", "schema_version", "resources"],
          "additionalProperties": false,
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "resources": { "type": "array", "items": { "$ref": "#/$defs/resource" } }
          },
          "$defs": {
            "resource": {
              "type": "object",
              "required": ["id", "mass_g"],
              "additionalProperties": false,
              "properties": {
                "id": { "type": "string" },
                "mass_g": { "type": "integer" },
                "tags": { "type": "array", "minItems": 2, "items": { "enum": ["a", "b", "c", "d", "e"] } },
                "extras": { "type": "array", "items": { "type": "string" } },
                "use": {
                  "type": "object",
                  "properties": { "seasons": { "type": "array", "items": { "type": "string" } } }
                },
                "parts": { "type": "array", "items": { "type": "object" } }
              }
            }
          }
        }
        """;

    private const string BaseEntries = """
        [
          { "id": "firewood", "mass_g": 5, "tags": ["a", "b"], "use": { "seasons": ["winter"] },
            "parts": [ { "name": "bark" } ] },
          { "id": "water", "mass_g": 7 }
        ]
        """;

    // CA-RC016-1
    [Fact]
    public void TryCompose_AddTo_AppendsTheAbsentValuesInTheOrderGiven()
    {
        var entry = Composed("firewood", Change(LayerOperation.AddTo, """{ "id": "firewood", "tags": ["b", "c", "d"] }"""));

        Assert.Equal("""["a","b","c","d"]""", entry.Value["tags"]!.ToJsonString());
        Assert.Equal(ModA, entry.Origin);
    }

    [Theory]
    [InlineData("""["d", "c"]""", """["a","b","d","c"]""")]
    [InlineData("""["c", "c"]""", """["a","b","c"]""")]
    [InlineData("[]", """["a","b"]""")]
    public void TryCompose_AddTo_NeverRepeatsAValueNorReordersThem(string added, string expected)
    {
        var entry = Composed("firewood", Change(LayerOperation.AddTo, $$"""{ "id": "firewood", "tags": {{added}} }"""));

        Assert.Equal(expected, entry.Value["tags"]!.ToJsonString());
    }

    [Fact]
    public void TryCompose_AddTo_TakesNumbersOfTheSameValueAsOne()
    {
        var entry = Composed(
            "water",
            Change(LayerOperation.Patch, """{ "id": "water", "sizes": [1, 2.50, true] }"""),
            Change(LayerOperation.AddTo, """{ "id": "water", "sizes": [1.0, 2.5, "1", false] }"""));

        Assert.Equal("""[1,2.50,true,"1",false]""", entry.Value["sizes"]!.ToJsonString());
    }

    [Fact]
    public void TryCompose_AddToAnAbsentList_CreatesIt()
    {
        var entry = Composed("water", Change(LayerOperation.AddTo, """{ "id": "water", "use": { "seasons": ["summer"] } }"""));

        Assert.Equal("""{"seasons":["summer"]}""", entry.Value["use"]!.ToJsonString());
    }

    // CA-RC016-2
    [Fact]
    public void TryCompose_RemoveFrom_RemovesThePresentValuesAndIgnoresTheRest()
    {
        var entry = Composed("firewood", Change(LayerOperation.RemoveFrom, """{ "id": "firewood", "tags": ["a", "z"] }"""));

        Assert.Equal("""["b"]""", entry.Value["tags"]!.ToJsonString());
        Assert.Equal(ModA, entry.Origin);
    }

    [Fact]
    public void TryCompose_RemoveFromANestedList_LeavesTheRestOfTheEntry()
    {
        var entry = Composed(
            "firewood", Change(LayerOperation.RemoveFrom, """{ "id": "firewood", "use": { "seasons": ["winter"] } }"""));

        Assert.Equal("""{"seasons":[]}""", entry.Value["use"]!.ToJsonString());
        Assert.Equal("""["a","b"]""", entry.Value["tags"]!.ToJsonString());
    }

    // CA-RC016-3
    [Theory]
    [InlineData(LayerOperation.AddTo, "add_to")]
    [InlineData(LayerOperation.RemoveFrom, "remove_from")]
    public void TryCompose_ListChangeOfAnAbsentId_IsAnError(LayerOperation operation, string name)
    {
        var error = Rejected(Change(operation, """{ "id": "mud", "tags": ["a"] }"""));

        Assert.Equal((ModA, "mud"), (error.File, error.Key));
        Assert.Contains($"'{name}'", error.Reason);
    }

    [Theory]
    [InlineData(LayerOperation.AddTo, """ "mass_g": [1] """, "firewood.mass_g")]
    [InlineData(LayerOperation.RemoveFrom, """ "mass_g": [5] """, "firewood.mass_g")]
    [InlineData(LayerOperation.AddTo, """ "parts": ["bark"] """, "firewood.parts")]
    [InlineData(LayerOperation.RemoveFrom, """ "parts": ["bark"] """, "firewood.parts")]
    [InlineData(LayerOperation.AddTo, """ "use": ["x"] """, "firewood.use")]
    [InlineData(LayerOperation.AddTo, """ "tags": "c" """, "firewood.tags")]
    [InlineData(LayerOperation.RemoveFrom, """ "tags": null """, "firewood.tags")]
    [InlineData(LayerOperation.AddTo, """ "tags": [ { "name": "c" } ] """, "firewood.tags")]
    [InlineData(LayerOperation.RemoveFrom, """ "tags": [ null ] """, "firewood.tags")]
    [InlineData(LayerOperation.AddTo, """ "use": { "seasons": [ [] ] } """, "firewood.use.seasons")]
    [InlineData(LayerOperation.RemoveFrom, """ "extras": ["x"] """, "firewood.extras")]
    [InlineData(LayerOperation.RemoveFrom, """ "tgas": ["a"] """, "firewood.tgas")]
    public void TryCompose_ListChangeOfWhatIsNoListOfScalars_IsAnError(LayerOperation operation, string field, string key)
    {
        var error = Rejected(Change(operation, $$"""{ "id": "firewood", {{field}} }"""));

        Assert.Equal((ModA, key), (error.File, error.Key));
        Assert.Contains("list of scalar values", error.Reason);
    }

    // CA-RC016-1 and 2, with the schema of the table
    [Theory]
    [InlineData(LayerOperation.AddTo, """["c"]""", """["a","b","c"]""")]
    [InlineData(LayerOperation.RemoveFrom, """["z"]""", """["a","b"]""")]
    public void TryBuild_ListChangeThatSaysOnlyWhatChanges_IsAccepted(
        LayerOperation operation, string values, string expected)
    {
        // Alone, the change lacks 'mass_g' and its list is shorter than 'minItems' or outside the 'enum'.
        var (content, withError) = Build(Layer(ModA, operation, $$"""{ "id": "firewood", "tags": {{values}} }"""));

        Assert.Empty(withError);
        Assert.Contains($"\"tags\":{expected}", Json(content, "firewood"));
    }

    [Theory]
    [InlineData(LayerOperation.AddTo, """{ "id": "firewood", "tags": ["q"] }""", "resources.firewood.tags")]
    [InlineData(LayerOperation.AddTo, """{ "id": "water", "tgas": ["a"] }""", "resources.water.tgas")]
    [InlineData(LayerOperation.RemoveFrom, """{ "id": "firewood", "tags": ["a"] }""", "resources.firewood.tags")]
    [InlineData(LayerOperation.RemoveFrom, """{ "id": "firewood", "tgas": ["a"] }""", "firewood.tgas")]
    [InlineData(LayerOperation.AddTo, """{ "id": "firewood", "mass_g": [1] }""", "firewood.mass_g")]
    [InlineData(LayerOperation.AddTo, """{ "id": "mud", "tags": ["a"] }""", "mud")]
    public void TryBuild_ListChangeThatDoesNotFit_PutsTheModInError(LayerOperation operation, string entry, string key)
    {
        var (content, withError) = Build(Layer(ModA, operation, entry));

        var rejected = Assert.Single(withError);
        Assert.Equal(ModA, rejected.Origin);
        Assert.Contains(rejected.Errors, error => error.Key.StartsWith(key, System.StringComparison.Ordinal));
        // A change says only what changes: what it leaves out is no error.
        Assert.DoesNotContain(rejected.Errors, error => error.Reason.StartsWith("required key", System.StringComparison.Ordinal));
        Assert.Contains("\"tags\":[\"a\",\"b\"]", Json(content, "firewood"));
    }

    // Determinism
    [Fact]
    public void TryBuild_SameListLayersTwice_GivesTheSameContentAndHash()
    {
        SourcedLayer[] mods =
        [
            Layer(ModA, LayerOperation.AddTo, """{ "id": "firewood", "tags": ["d", "c"] }"""),
            Layer(ModB, LayerOperation.RemoveFrom, """{ "id": "firewood", "tags": ["a", "d"] }"""),
        ];

        var (first, _) = Build(mods);
        var (second, _) = Build(mods);

        Assert.Contains("\"tags\":[\"b\",\"c\"]", Json(first, "firewood"));
        Assert.Equal(Json(first, "firewood"), Json(second, "firewood"));
        Assert.Equal(first.Hash, second.Hash);
    }

    private static ContentEntry<JsonObject> Composed(string id, params ContentChange[] changes)
    {
        var composed = LayerComposer.TryCompose([Base(), new ContentLayer(ModA, changes)], out var entries, out var errors);

        Assert.True(composed, string.Join('\n', errors));
        return entries.Single(entry => entry.TextId == id);
    }

    private static ContentError Rejected(ContentChange change)
    {
        var composed = LayerComposer.TryCompose([Base(), new ContentLayer(ModA, [change])], out _, out var errors);

        Assert.False(composed);
        return Assert.Single(errors);
    }

    private static ContentLayer Base() => new(
        BaseOrigin,
        [.. JsonNode.Parse(BaseEntries)!.AsArray()
            .Select(entry => new ContentChange(LayerOperation.Add, entry!.AsObject()))]);

    private static ContentChange Change(LayerOperation operation, string entry) =>
        new(operation, JsonNode.Parse(entry)!.AsObject());

    private static (ContentSet Content, IReadOnlyList<LayerWithError> WithError) Build(params SourcedLayer[] mods)
    {
        var table = new LayeredTable(TableName, Schema, entries => new ContentTable<Resource>(entries.Select(
            entry => new ContentEntry<Resource>(entry.TextId, new Resource(entry.Value.ToJsonString()), entry.Origin))));
        var baseGame = File(BaseOrigin, BaseEntries);
        var baseLayer = new SourcedLayer(
            BaseOrigin,
            [.. Enumerable.Range(0, baseGame.Document.Root!.AsArray().Count)
                .Select(index => new SourcedChange(TableName, LayerOperation.Add, baseGame, $"/{index}"))]);

        var built = LayerValidator.TryBuild([table], [baseLayer, .. mods], out var content, out var withError);

        Assert.True(built, string.Join('\n', withError.SelectMany(layer => layer.Errors)));
        return (content!, withError);
    }

    private static SourcedLayer Layer(string origin, LayerOperation operation, string entry) =>
        new(origin, [new SourcedChange(TableName, operation, File(origin, $"[ {entry} ]"), "/0")]);

    private static ContentFile File(string origin, string text)
    {
        Assert.True(JsoncReader.TryRead($"{origin}.jsonc", text, out var document, out var error), error?.ToString());
        return new ContentFile($"{origin}.jsonc", document);
    }

    private static string Json(ContentSet content, string id)
    {
        var table = (ContentTable<Resource>)content.Tables[TableName];
        return Enumerable.Range(0, table.Count)
            .Select(index => table.Get(index).Json)
            .Single(json => json.Contains($"\"id\":\"{id}\"", System.StringComparison.Ordinal));
    }

    private sealed record Resource(string Json) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteText(Json);
    }
}
