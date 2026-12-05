using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class LayerValidationTests
{
    private const string BaseOrigin = "base";
    private const string ModA = "mod_a";
    private const string ModB = "mod_b";
    private const string TableName = "recursos";

    private const string Schema = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "type": "object",
          "required": ["$schema", "version_esquema", "recursos", "ajuste"],
          "additionalProperties": false,
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "ajuste": { "type": "integer" },
            "recursos": { "type": "array", "minItems": 2, "maxItems": 4, "items": { "$ref": "#/$defs/recurso" } }
          },
          "$defs": {
            "recurso": {
              "type": "object",
              "required": ["id", "masa_g"],
              "additionalProperties": false,
              "properties": {
                "id": { "type": "string" },
                "masa_g": { "type": "integer", "minimum": 1 },
                "uso": {
                  "type": "object",
                  "required": ["calor"],
                  "properties": { "calor": { "type": "integer" }, "humo": { "type": "integer" } }
                },
                "partes": {
                  "type": "array",
                  "items": { "type": "object", "required": ["peso_g"], "properties": { "peso_g": { "type": "integer" } } }
                }
              }
            }
          }
        }
        """;

    private const string BaseEntries = """
        [
          { "id": "lena", "masa_g": 5, "uso": { "calor": 3, "humo": 1 } },
          { "id": "agua", "masa_g": 7 }
        ]
        """;

    private static readonly ConditionalWeakTable<object, string[]> IdsOfTables = [];

    // CA-RC009-1
    [Fact]
    public void TryBuild_LayerWithAnInvalidEntry_ReportsItsFileAndLine()
    {
        var bad = Layer(ModA, LayerOperation.Add, """
            [
              { "id": "piedra",
                "masa_g": 0 }
            ]
            """);

        var (_, withError) = Build(Base(), bad);

        var layer = Assert.Single(withError);
        Assert.Equal(ModA, layer.Origin);
        var error = Assert.Single(layer.Errors);
        Assert.StartsWith("mod_a.jsonc:3 [recursos.piedra.masa_g] valor menor que el mínimo", error.ToString());
    }

    // CA-RC009-1
    [Fact]
    public void TryBuild_LayerWithAnInvalidEntry_AppliesNoneOfItAndAllTheOthers()
    {
        var bad = Layer(ModA, LayerOperation.Add, """
            [ { "id": "barro", "masa_g": 2 }, { "id": "piedra", "masa_g": 0 } ]
            """);
        var good = Layer(ModB, LayerOperation.Add, """[ { "id": "mijo", "masa_g": 4 } ]""");

        var (content, withError) = Build(Base(), bad, good);

        Assert.Equal(["agua", "lena", "mijo"], Ids(content));
        Assert.Equal([ModA], withError.Select(layer => layer.Origin));
    }

    // CA-RC009-1: every error of the layer in one pass.
    [Fact]
    public void TryBuild_LayerWithSeveralInvalidEntries_ReportsThemAll()
    {
        var bad = Layer(ModA, LayerOperation.Add, """
            [
              { "id": "barro" },
              { "id": "piedra", "masa_g": 0 }
            ]
            """);

        var (_, withError) = Build(Base(), bad);

        Assert.Equal(
            ["2 recursos.barro.masa_g", "3 recursos.piedra.masa_g"],
            Assert.Single(withError).Errors.Select(error => $"{error.Line} {error.Key}"));
    }

    // CA-RC009-1: a patch is partial, but what it does say must fit.
    [Theory]
    [InlineData("""[ { "id": "lena", "masa_g": "mucha" } ]""", "recursos.lena.masa_g")]
    [InlineData("""[ { "id": "lena", "color": 1 } ]""", "recursos.lena.color")]
    [InlineData("""[ { "id": "lena", "uso": { "humo": "poco" } } ]""", "recursos.lena.uso.humo")]
    [InlineData("""[ { "id": "lena", "partes": [ { } ] } ]""", "recursos.lena.partes.0.peso_g")]
    [InlineData("""[ { "masa_g": 3 } ]""", "recursos.0.id")]
    public void TryBuild_InvalidPatch_ReportsItsLine(string entries, string key)
    {
        var (_, withError) = Build(Base(), Layer(ModA, LayerOperation.Patch, entries));

        var error = Assert.Single(Assert.Single(withError).Errors);
        Assert.Equal($"{ModA}.jsonc", error.File);
        Assert.Equal(1, error.Line);
        Assert.Equal(key, error.Key);
    }

    [Theory]
    [InlineData("""[ { "id": "lena", "masa_g": 9 } ]""")]
    [InlineData("""[ { "id": "lena", "uso": { "humo": 2 } } ]""")]
    [InlineData("""[ { "id": "lena", "uso": null } ]""")]
    [InlineData("""[ { "id": "lena", "uso": { "humo": null } } ]""")]
    public void TryBuild_ValidPatch_IsApplied(string entries)
    {
        var (_, withError) = Build(Base(), Layer(ModA, LayerOperation.Patch, entries));

        Assert.Empty(withError);
    }

    // CA-RC009-1: a null removes a key only in a patch.
    [Theory]
    [InlineData(LayerOperation.Add, "barro")]
    [InlineData(LayerOperation.Replace, "lena")]
    public void TryBuild_NullOutsideAPatch_IsAnError(LayerOperation operation, string id)
    {
        var layer = Layer(ModA, operation, $$"""[ { "id": "{{id}}", "masa_g": 3, "uso": null } ]""");

        var (_, withError) = Build(Base(), layer);

        Assert.Equal($"recursos.{id}.uso", Assert.Single(Assert.Single(withError).Errors).Key);
    }

    // CA-RC009-1: the target of a change must exist.
    [Fact]
    public void TryBuild_ChangeToAnUnknownTable_ReportsItsLine()
    {
        var file = File(ModA, """[ { "id": "x" } ]""");
        var layer = new SourcedLayer(ModA, [new SourcedChange("cultivos", LayerOperation.Add, file, "/0")]);

        var (_, withError) = Build(Base(), layer);

        var error = Assert.Single(Assert.Single(withError).Errors);
        Assert.Equal(1, error.Line);
        Assert.Contains("cultivos", error.Reason);
    }

    // CA-RC009-2
    [Theory]
    [InlineData("""[ { "id": "lena", "masa_g": null } ]""", "recursos.lena.masa_g")]
    [InlineData("""[ { "id": "lena", "uso": { "calor": null } } ]""", "recursos.lena.uso.calor")]
    [InlineData("""[ { "id": "agua", "uso": { "humo": 2 } } ]""", "recursos.agua.uso.calor")]
    public void TryBuild_ValidPatchWithAnInvalidResult_NamesTheOriginWithoutALine(string entries, string key)
    {
        var (content, withError) = Build(Base(), Layer(ModA, LayerOperation.Patch, entries));

        var layer = Assert.Single(withError);
        Assert.Equal(ModA, layer.Origin);
        var error = Assert.Single(layer.Errors);
        Assert.Equal(ModA, error.File);
        Assert.Null(error.Line);
        Assert.Equal(key, error.Key);
        Assert.Equal(["agua", "lena"], Ids(content));
    }

    // CA-RC009-2: a rule of the whole list is only known once composed.
    [Fact]
    public void TryBuild_LayerThatOverflowsTheList_NamesTheOriginWithoutALine()
    {
        var first = Layer(ModA, LayerOperation.Add, """[ { "id": "a", "masa_g": 1 }, { "id": "b", "masa_g": 1 } ]""");
        var second = Layer(ModB, LayerOperation.Add, """[ { "id": "c", "masa_g": 1 } ]""");

        var (content, withError) = Build(Base(), first, second);

        var layer = Assert.Single(withError);
        Assert.Equal(ModB, layer.Origin);
        var error = Assert.Single(layer.Errors);
        Assert.Null(error.Line);
        Assert.Equal(TableName, error.Key);
        Assert.Equal(["a", "agua", "b", "lena"], Ids(content));
    }

    // CA-RC009-2: the layer that breaks the entry is blamed, not a later one that also touches it.
    [Fact]
    public void TryBuild_LaterLayerOnABrokenEntry_BlamesOnlyTheOneThatBrokeIt()
    {
        var breaks = Layer(ModA, LayerOperation.Patch, """[ { "id": "lena", "masa_g": null } ]""");
        var innocent = Layer(ModB, LayerOperation.Patch, """[ { "id": "lena", "uso": { "humo": 2 } } ]""");

        var (_, withError) = Build(Base(), breaks, innocent);

        Assert.Equal([ModA], withError.Select(layer => layer.Origin));
    }

    // CA-RC009-1: a change that does not fit leaves its layer out, and so what depended on it.
    [Fact]
    public void TryBuild_LayerThatDependsOnARejectedOne_IsRejectedToo()
    {
        var rejected = Layer(ModA, LayerOperation.Add, """[ { "id": "barro", "masa_g": 2 }, { "id": "x" } ]""");
        var dependent = Layer(ModB, LayerOperation.Patch, """[ { "id": "barro", "masa_g": 3 } ]""");

        var (content, withError) = Build(Base(), rejected, dependent);

        Assert.Equal([ModA, ModB], withError.Select(layer => layer.Origin));
        Assert.Null(withError[1].Errors[0].Line);
        Assert.Equal(["agua", "lena"], Ids(content));
    }

    // CA-RC009-1: the layer is left out of every table, not only of the one that fails.
    [Fact]
    public void TryBuild_LayerThatFailsInOneTable_IsNotAppliedToTheOthersEither()
    {
        const string Other = "cultivos";
        LayeredTable[] tables = [Table(), new(Other, Schema.Replace(TableName, Other), TypedTable)];
        var baseGame = Merge(Base(), Layer(BaseOrigin, LayerOperation.Add, BaseEntries, Other));
        var half = Merge(
            Layer(ModA, LayerOperation.Add, """[ { "id": "mijo", "masa_g": 4 } ]"""),
            Layer(ModA, LayerOperation.Patch, """[ { "id": "lena", "masa_g": null } ]""", Other));

        Assert.True(LayerValidator.TryBuild(tables, [baseGame, half], out var content, out var withError));

        Assert.Equal([ModA], withError.Select(layer => layer.Origin));
        Assert.Equal(["agua", "lena"], Ids(content));
    }

    // Layers are made of entries: what the schema asks of the header of a file does not reach them.
    [Theory]
    [InlineData("""
        "version_esquema": { "const": 3 }
        """)]
    [InlineData("""
        "version_esquema": { "type": "integer", "minimum": 2 }
        """)]
    public void TryBuild_SchemaThatConstrainsTheHeader_StillTakesTheEntries(string version)
    {
        var schema = Schema.Replace("\"version_esquema\": { \"type\": \"integer\" }", version.Trim());

        var built = LayerValidator.TryBuild(
            [new LayeredTable(TableName, schema, TypedTable)], [Base()], out _, out var withError);

        Assert.True(built, string.Join('\n', Describe(withError)));
    }

    // CA-RC009-3
    [Theory]
    [InlineData(LayerOperation.Add, """[ { "id": "agua", "masa_g": 0 }, { "id": "lena", "masa_g": 1 } ]""")]
    [InlineData(LayerOperation.Add, """[ { "id": "agua", "masa_g": 1 } ]""")]
    [InlineData(LayerOperation.Replace, """[ { "id": "agua", "masa_g": 1 } ]""")]
    public void TryBuild_InvalidBaseGame_GivesNoContent(LayerOperation operation, string entries)
    {
        var good = Layer(ModA, LayerOperation.Add, """[ { "id": "mijo", "masa_g": 4 } ]""");

        var built = LayerValidator.TryBuild(
            [Table()], [Layer(BaseOrigin, operation, entries), good], out var content, out var withError);

        Assert.False(built);
        Assert.Null(content);
        Assert.Equal([BaseOrigin], withError.Select(layer => layer.Origin));
        Assert.NotEmpty(withError[0].Errors);
    }

    // CA-RC009-4
    [Theory]
    [InlineData("lena", "lena")]
    [InlineData("lena", "agua")]
    public void TryBuild_SameLayersInAnotherOrder_GivesAnotherHash(string firstId, string secondId)
    {
        var first = Layer(ModA, LayerOperation.Patch, $$"""[ { "id": "{{firstId}}", "masa_g": 10 } ]""");
        var second = Layer(ModB, LayerOperation.Patch, $$"""[ { "id": "{{secondId}}", "masa_g": 20 } ]""");

        var (forward, _) = Build(Base(), first, second);
        var (backward, _) = Build(Base(), second, first);

        Assert.NotEqual(forward.Hash, backward.Hash);
    }

    // CA-RC009-4: a layer with errors is not loaded, so it is not part of the load order.
    [Fact]
    public void TryBuild_LayerWithErrors_StaysOutOfTheHash()
    {
        var bad = Layer(ModA, LayerOperation.Add, """[ { "id": "piedra" } ]""");

        var (with, _) = Build(Base(), bad);
        var (without, _) = Build(Base());

        Assert.Equal(without.Hash, with.Hash);
    }

    // CA-RC009-4
    [Fact]
    public void Create_SameModelWithAnotherLoadOrder_GivesAnotherHash()
    {
        var tables = new Dictionary<string, object>();

        var forward = ContentSet.Create(tables, [ModA, ModB]);
        var backward = ContentSet.Create(tables, [ModB, ModA]);

        Assert.NotEqual(forward.Hash, backward.Hash);
    }

    // Determinism
    [Fact]
    public void TryBuild_SameLayersTwice_GivesTheSameErrorsAndHash()
    {
        SourcedLayer[] layers =
        [
            Base(),
            Layer(ModA, LayerOperation.Add, """[ { "id": "b" }, { "id": "a", "masa_g": 0, "z": 1 } ]"""),
            Layer(ModB, LayerOperation.Patch, """[ { "id": "lena", "masa_g": 8 } ]"""),
        ];

        var (first, firstErrors) = Build(layers);
        var (second, secondErrors) = Build(layers);

        Assert.Equal(Describe(firstErrors), Describe(secondErrors));
        Assert.Equal(first.Hash, second.Hash);
    }

    private static (ContentSet Content, IReadOnlyList<LayerWithError> WithError) Build(params SourcedLayer[] layers)
    {
        var built = LayerValidator.TryBuild([Table()], layers, out var content, out var withError);

        Assert.True(built, string.Join('\n', Describe(withError)));
        return (content!, withError);
    }

    private static LayeredTable Table() => new(TableName, Schema, TypedTable);

    private static ContentTable<Resource> TypedTable(IReadOnlyList<ContentEntry<JsonObject>> entries)
    {
        var table = new ContentTable<Resource>(entries.Select(
            entry => new ContentEntry<Resource>(entry.TextId, new Resource(entry.Value.ToJsonString()), entry.Origin)));

        // A table cannot list its ids, so they are noted as it is built.
        IdsOfTables.Add(table, [.. entries.Select(entry => entry.TextId)]);
        return table;
    }

    private static SourcedLayer Base() => Layer(BaseOrigin, LayerOperation.Add, BaseEntries);

    // A file of a layer is here a bare list of entries; how a mod writes its file is not decided yet.
    private static SourcedLayer Layer(
        string origin, LayerOperation operation, string entries, string table = TableName)
    {
        var file = File(origin, entries);
        var count = file.Document.Root!.AsArray().Count;
        return new SourcedLayer(
            origin,
            [.. Enumerable.Range(0, count).Select(index => new SourcedChange(table, operation, file, $"/{index}"))]);
    }

    private static SourcedLayer Merge(SourcedLayer first, SourcedLayer second) =>
        first with { Changes = [.. first.Changes, .. second.Changes] };

    private static ContentFile File(string origin, string text)
    {
        Assert.True(JsoncReader.TryRead($"{origin}.jsonc", text, out var document, out var error), error?.ToString());
        return new ContentFile($"{origin}.jsonc", document);
    }

    private static string[] Ids(ContentSet content)
    {
        Assert.True(IdsOfTables.TryGetValue(content.Tables[TableName], out var ids));
        return ids;
    }

    private static IEnumerable<string> Describe(IEnumerable<LayerWithError> layers) =>
        layers.SelectMany(layer => layer.Errors.Select(error => $"{layer.Origin} {error}"));

    private sealed record Resource(string Json) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteText(Json);
    }
}
