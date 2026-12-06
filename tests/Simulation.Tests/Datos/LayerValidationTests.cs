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
        Assert.StartsWith("mod_a.jsonc:3 [recursos.piedra.masa_g] value below the minimum", error.ToString());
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

    // Rules of an entry that a patch, read on its own, seems to break. The base game meets them all.
    private const string MinimumOfNames = """
        "allOf": [ { "properties": { "uso": { "minProperties": 2 } } } ]
        """;

    private const string NamesThatGoTogether = """
        "allOf": [ { "properties": { "uso": { "dependentRequired": { "humo": ["calor"] } } } } ]
        """;

    private const string Conditional = """
        "if": { "properties": { "uso": false } },
        "then": { "properties": { "masa_g": { "minimum": 6 } } }
        """;

    private const string Alternatives = """
        "oneOf": [
          { "required": ["uso"], "properties": { "uso": { "properties": { "calor": { "const": 3 } } } } },
          { "properties": { "uso": { "properties": { "calor": { "const": 0 } } } } }
        ]
        """;

    // CA-RC025-1 (TD-106)
    [Theory]
    [InlineData(MinimumOfNames, """[ { "id": "lena", "uso": { "humo": 2 } } ]""", "\"humo\":2")]
    [InlineData(NamesThatGoTogether, """[ { "id": "lena", "uso": { "humo": 2 } } ]""", "\"humo\":2")]
    [InlineData(Conditional, """[ { "id": "lena", "masa_g": 4 } ]""", "\"masa_g\":4")]
    [InlineData(Alternatives, """[ { "id": "lena", "uso": { "humo": 2 } } ]""", "\"humo\":2")]
    public void TryBuild_ValidPatchUnderRulesOfTheWholeEntry_IsApplied(string rules, string entries, string patched)
    {
        var (content, withError) = BuildWith(WithEntryRules(rules), Base(), Layer(ModA, LayerOperation.Patch, entries));

        Assert.Empty(Describe(withError));
        var resources = Assert.IsType<ContentTable<Resource>>(content.Tables[TableName]);
        Assert.Contains(patched, resources.Get(resources.IdOf("lena")).Json);
    }

    // CA-RC025-1: what is really wrong keeps its line, and nothing else is blamed.
    [Fact]
    public void TryBuild_InvalidPatchUnderRulesOfTheWholeEntry_ReportsOnlyWhatIsWrong()
    {
        var patch = Layer(ModA, LayerOperation.Patch, """[ { "id": "lena", "masa_g": "mucha", "uso": { "humo": 2 } } ]""");

        var (_, withError) = BuildWith(WithEntryRules(NamesThatGoTogether), Base(), patch);

        var error = Assert.Single(Assert.Single(withError).Errors);
        Assert.Equal((1, "recursos.lena.masa_g"), (error.Line, error.Key));
    }

    // CA-RC025-1: an invalid entry elsewhere in the layer does not bring the valid patch down with it.
    [Fact]
    public void TryBuild_ValidPatchNextToAnInvalidEntry_IsNotReported()
    {
        var layer = Merge(
            Layer(ModA, LayerOperation.Patch, """[ { "id": "lena", "uso": { "humo": 2 } } ]"""),
            Layer(ModA, LayerOperation.Add, """[ { "id": "barro", "masa_g": 0 } ]"""));

        var (_, withError) = BuildWith(WithEntryRules(NamesThatGoTogether), Base(), layer);

        Assert.Equal(["recursos.barro.masa_g"], Assert.Single(withError).Errors.Select(error => error.Key));
    }

    // CA-RC025-1: if the layer cannot be composed, the reason is told.
    [Fact]
    public void TryBuild_PatchUnderRulesOfTheWholeEntryNextToAnAbsentId_NamesTheAbsentId()
    {
        var layer = Layer(ModA, LayerOperation.Patch, """
            [ { "id": "lena", "uso": { "humo": 2 } }, { "id": "nada" } ]
            """);

        var (_, withError) = BuildWith(WithEntryRules(NamesThatGoTogether), Base(), layer);

        Assert.Contains(Assert.Single(withError).Errors, error => error.Key == "nada");
    }

    // CA-RC025-2 (TD-107)
    [Theory]
    [InlineData("""{ "type": "object" }""")]
    [InlineData("""{ "properties": { } }""")]
    [InlineData("""{ "properties": { "recursos": { "type": "array" } } }""")]
    [InlineData("""{ "properties": { "recursos": { "$ref": "#/$defs/lista" } }, "$defs": { "lista": { "items": { } } } }""")]
    [InlineData("""{ "properties": [ ] }""")]
    [InlineData("""[ ]""")]
    [InlineData("""{ "properties": """)]
    [InlineData("""{ "properties": { "recursos": { "items": { "type": 3 } } } }""")]
    public void TryBuild_SchemaOfAnotherShape_GivesAnErrorThatNamesTheTable(string schema)
    {
        var built = LayerValidator.TryBuild(
            [new LayeredTable(TableName, schema, TypedTable)], [Base()], out var content, out var withError);

        Assert.False(built);
        Assert.Null(content);
        var layer = Assert.Single(withError);
        Assert.Equal(BaseOrigin, layer.Origin);
        var error = Assert.Single(layer.Errors);
        Assert.Equal(TableName, error.File);
        Assert.Contains("schema", error.Reason, System.StringComparison.OrdinalIgnoreCase);
    }

    // CA-RC025-2: the schema is rewritten before it is compiled, so its lines would mislead.
    [Fact]
    public void TryBuild_SchemaWithAnExpressionThatDoesNotCompile_GivesNoLine()
    {
        var schema = Schema.Replace("\"humo\": { \"type\": \"integer\" }", "\"humo\": { \"patternProperties\": { \"(\": { } } }");

        var built = LayerValidator.TryBuild(
            [new LayeredTable(TableName, schema, TypedTable)], [Base()], out _, out var withError);

        Assert.False(built);
        Assert.All(Assert.Single(withError).Errors, error => Assert.Equal((TableName, null), (error.File, error.Line)));
    }

    // CA-RC025-2: a schema with its own "$id" is compiled twice, once for one entry and once for the list.
    [Fact]
    public void TryBuild_SchemaWithAnId_TakesTheBaseGame()
    {
        const string dialect = "\"$schema\": \"https://json-schema.org/draft/2020-12/schema\",";
        var schema = Schema.Replace(dialect, $"{dialect} \"$id\": \"https://thegrass.test/recursos\",");
        var table = new LayeredTable(TableName, schema, TypedTable);

        var (_, first) = BuildWith(table, Base());
        var (_, second) = BuildWith(table, Base());

        Assert.Empty(Describe(first.Concat(second)));
    }

    // CA-RC025-2: a schema that does not ask for objects still cannot let anything else into a table.
    [Fact]
    public void TryBuild_EntryThatIsNoObject_ReportsItsLine()
    {
        const string schema = """{ "properties": { "recursos": { "items": { } } } }""";

        var built = LayerValidator.TryBuild(
            [new LayeredTable(TableName, schema, TypedTable)],
            [Layer(BaseOrigin, LayerOperation.Add, """[ "lena" ]""")],
            out _,
            out var withError);

        Assert.False(built);
        Assert.Equal(1, Assert.Single(Assert.Single(withError).Errors).Line);
    }

    // CA-RC025-2: what the root asks of a file, however it is written, is not asked of a layer.
    [Theory]
    [InlineData("""
        "allOf": [ { "required": ["ajuste"] } ]
        """)]
    [InlineData("""
        "if": { "required": ["version_esquema"] }, "then": { "required": ["ajuste"] }
        """)]
    [InlineData("""
        "anyOf": [ { "required": ["ajuste"] }, { "patternProperties": { "^aju": { "type": "integer" } } } ]
        """)]
    [InlineData("""
        "oneOf": [ { "properties": { "ajuste": { "const": 1 } } }, { "properties": { "ajuste": { "const": 2 } } } ]
        """)]
    [InlineData("""
        "not": { "properties": { "ajuste": { "const": 1 } } }
        """)]
    [InlineData("""
        "$ref": "#/$defs/raiz"
        """)]
    [InlineData("""
        "minProperties": 4, "dependentRequired": { "recursos": ["ajuste"] }
        """)]
    [InlineData("""
        "dependentSchemas": { "recursos": { "required": ["ajuste"] } }
        """)]
    // TD-119: these say nothing of the list. It was already there to close, or never reaches "unevaluated".
    [InlineData("""
        "anyOf": [ { "required": ["ajuste"] }, { "unevaluatedProperties": false } ]
        """)]
    [InlineData("""
        "anyOf": [ { "additionalProperties": true, "unevaluatedProperties": { "maxItems": 3 } } ]
        """)]
    public void TryBuild_RootRulesAboutTheRestOfTheFile_StillTakeTheBaseGame(string rules)
    {
        var (_, withError) = BuildWith(WithRootRules(rules), Base());

        Assert.Empty(Describe(withError));
    }

    // TD-119: layers cannot be held to such a rule, so the schema may not write it there.
    [Theory]
    [InlineData("""
        "if": { "required": ["ajuste"] }, "then": { "properties": { "recursos": { "minItems": 9 } } }
        """, "then")]
    [InlineData("""
        "if": { "required": ["ajuste"] }, "else": { "properties": { "recursos": { "minItems": 9 } } }
        """, "else")]
    [InlineData("""
        "if": { "properties": { "recursos": { "minItems": 3 } } }, "then": { "required": ["ajuste"] }
        """, "if")]
    [InlineData("""
        "anyOf": [ { "required": ["ajuste"] }, { "properties": { "recursos": { "minItems": 9 } } } ]
        """, "anyOf")]
    [InlineData("""
        "oneOf": [ { "properties": { "recursos": { "maxItems": 3 } } } ]
        """, "oneOf")]
    [InlineData("""
        "not": { "properties": { "recursos": { "minItems": 3 } } }
        """, "not")]
    [InlineData("""
        "dependentSchemas": { "ajuste": { "properties": { "recursos": { "maxItems": 3 } } } }
        """, "dependentSchemas")]
    [InlineData("""
        "allOf": [ { "anyOf": [ { "properties": { "recursos": { "maxItems": 3 } } } ] } ]
        """, "anyOf")]
    [InlineData("""
        "anyOf": [ { "allOf": [ { "not": { "properties": { "recursos": { "maxItems": 1 } } } } ] } ]
        """, "anyOf")]
    [InlineData("""
        "not": { "if": { "properties": { "recursos": { "maxItems": 1 } } }, "then": false }
        """, "not")]
    [InlineData("""
        "anyOf": [ { "$ref": "#/$defs/lista_corta" } ]
        """, "anyOf")]
    [InlineData("""
        "anyOf": [ { "patternProperties": { "^rec": { "maxItems": 3 } } } ]
        """, "anyOf")]
    [InlineData("""
        "anyOf": [ { "properties": { "recursos": false } }, { "required": ["ajuste"] } ]
        """, "anyOf")]
    [InlineData("""
        "oneOf": [ { "additionalProperties": { "maxItems": 3 } } ]
        """, "oneOf")]
    [InlineData("""
        "anyOf": [ { "unevaluatedProperties": { "maxItems": 3 } }, { "required": ["ajuste"] } ]
        """, "anyOf")]
    [InlineData("""
        "if": { "required": ["ajuste"] }, "then": { "allOf": [ { "unevaluatedProperties": { "maxItems": 3 } } ] }
        """, "then")]
    public void TryBuild_ListRuleUnderARootCondition_IsAnErrorOfTheSchema(string rules, string keyword)
    {
        var table = WithRootRules(rules);
        table = table with
        {
            SchemaText = table.SchemaText.Replace(
                "\"$defs\": {", "\"$defs\": { \"lista_corta\": { \"properties\": { \"recursos\": { \"maxItems\": 3 } } },"),
        };

        var built = LayerValidator.TryBuild([table], [Base()], out _, out var withError);

        Assert.False(built);
        var error = Assert.Single(Assert.Single(withError).Errors);
        Assert.Equal(TableName, error.File);
        Assert.Equal(
            $"the schema of table '{TableName}' cannot be used: the list rule under '{keyword}' at the root "
            + "does not apply to layers: write it in 'properties' or under 'allOf'",
            error.Reason);
        Assert.NotNull(error.Line);
    }

    // CA-RC025-2: a rule of the list written under "allOf" always holds.
    [Fact]
    public void TryBuild_ListRuleUnderAllOfAtTheRoot_IsStillEnforced()
    {
        const string rules = """
            "allOf": [ { "properties": { "recursos": { "maxItems": 2 } } } ]
            """;

        var (_, withError) = BuildWith(
            WithRootRules(rules), Base(), Layer(ModA, LayerOperation.Add, """[ { "id": "mijo", "masa_g": 4 } ]"""));

        Assert.Equal([TableName], Assert.Single(withError).Errors.Select(error => error.Key));
    }

    private static LayeredTable WithEntryRules(string rules)
    {
        const string place = "\"required\": [\"id\", \"masa_g\"],";
        return new LayeredTable(TableName, Schema.Replace(place, $"{rules.Trim()}, {place}"), TypedTable);
    }

    private static LayeredTable WithRootRules(string rules)
    {
        const string place = "\"required\": [\"$schema\", \"version_esquema\", \"recursos\", \"ajuste\"],";
        var schema = Schema
            .Replace(place, $"{rules.Trim()}, {place}")
            .Replace("\"$defs\": {", "\"$defs\": { \"raiz\": { \"required\": [\"ajuste\"] },");
        return new LayeredTable(TableName, schema, TypedTable);
    }

    private static (ContentSet Content, IReadOnlyList<LayerWithError> WithError) Build(params SourcedLayer[] layers) =>
        BuildWith(Table(), layers);

    private static (ContentSet Content, IReadOnlyList<LayerWithError> WithError) BuildWith(
        LayeredTable table, params SourcedLayer[] layers)
    {
        var built = LayerValidator.TryBuild([table], layers, out var content, out var withError);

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
