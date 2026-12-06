using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class LayerValidationTests
{
    private const string BaseOrigin = "base";
    private const string ModA = "mod_a";
    private const string ModB = "mod_b";
    private const string TableName = "resources";

    private const string Schema = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "type": "object",
          "required": ["$schema", "schema_version", "resources", "adjustment"],
          "additionalProperties": false,
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "adjustment": { "type": "integer" },
            "resources": { "type": "array", "minItems": 2, "maxItems": 4, "items": { "$ref": "#/$defs/resource" } }
          },
          "$defs": {
            "resource": {
              "type": "object",
              "required": ["id", "mass_g"],
              "additionalProperties": false,
              "properties": {
                "id": { "type": "string" },
                "mass_g": { "type": "integer", "minimum": 1 },
                "use": {
                  "type": "object",
                  "required": ["heat"],
                  "properties": { "heat": { "type": "integer" }, "smoke": { "type": "integer" } }
                },
                "parts": {
                  "type": "array",
                  "items": { "type": "object", "required": ["weight_g"], "properties": { "weight_g": { "type": "integer" } } }
                }
              }
            }
          }
        }
        """;

    private const string BaseEntries = """
        [
          { "id": "firewood", "mass_g": 5, "use": { "heat": 3, "smoke": 1 } },
          { "id": "water", "mass_g": 7 }
        ]
        """;

    private static readonly ConditionalWeakTable<object, string[]> IdsOfTables = [];

    // CA-RC009-1
    [Fact]
    public void TryBuild_LayerWithAnInvalidEntry_ReportsItsFileAndLine()
    {
        var bad = Layer(ModA, LayerOperation.Add, """
            [
              { "id": "stone",
                "mass_g": 0 }
            ]
            """);

        var (_, withError) = Build(Base(), bad);

        var layer = Assert.Single(withError);
        Assert.Equal(ModA, layer.Origin);
        var error = Assert.Single(layer.Errors);
        Assert.StartsWith("mod_a.jsonc:3 [resources.stone.mass_g] value below the minimum", error.ToString());
    }

    // CA-RC009-1
    [Fact]
    public void TryBuild_LayerWithAnInvalidEntry_AppliesNoneOfItAndAllTheOthers()
    {
        var bad = Layer(ModA, LayerOperation.Add, """
            [ { "id": "mud", "mass_g": 2 }, { "id": "stone", "mass_g": 0 } ]
            """);
        var good = Layer(ModB, LayerOperation.Add, """[ { "id": "millet", "mass_g": 4 } ]""");

        var (content, withError) = Build(Base(), bad, good);

        Assert.Equal(["firewood", "millet", "water"], Ids(content));
        Assert.Equal([ModA], withError.Select(layer => layer.Origin));
    }

    // CA-RC009-1: every error of the layer in one pass.
    [Fact]
    public void TryBuild_LayerWithSeveralInvalidEntries_ReportsThemAll()
    {
        var bad = Layer(ModA, LayerOperation.Add, """
            [
              { "id": "mud" },
              { "id": "stone", "mass_g": 0 }
            ]
            """);

        var (_, withError) = Build(Base(), bad);

        Assert.Equal(
            ["2 resources.mud.mass_g", "3 resources.stone.mass_g"],
            Assert.Single(withError).Errors.Select(error => $"{error.Line} {error.Key}"));
    }

    // CA-RC009-1: a patch is partial, but what it does say must fit.
    [Theory]
    [InlineData("""[ { "id": "firewood", "mass_g": "much" } ]""", "resources.firewood.mass_g")]
    [InlineData("""[ { "id": "firewood", "color": 1 } ]""", "resources.firewood.color")]
    [InlineData("""[ { "id": "firewood", "use": { "smoke": "little" } } ]""", "resources.firewood.use.smoke")]
    [InlineData("""[ { "id": "firewood", "parts": [ { } ] } ]""", "resources.firewood.parts.0.weight_g")]
    [InlineData("""[ { "mass_g": 3 } ]""", "resources.0.id")]
    public void TryBuild_InvalidPatch_ReportsItsLine(string entries, string key)
    {
        var (_, withError) = Build(Base(), Layer(ModA, LayerOperation.Patch, entries));

        var error = Assert.Single(Assert.Single(withError).Errors);
        Assert.Equal($"{ModA}.jsonc", error.File);
        Assert.Equal(1, error.Line);
        Assert.Equal(key, error.Key);
    }

    [Theory]
    [InlineData("""[ { "id": "firewood", "mass_g": 9 } ]""")]
    [InlineData("""[ { "id": "firewood", "use": { "smoke": 2 } } ]""")]
    [InlineData("""[ { "id": "firewood", "use": null } ]""")]
    [InlineData("""[ { "id": "firewood", "use": { "smoke": null } } ]""")]
    public void TryBuild_ValidPatch_IsApplied(string entries)
    {
        var (_, withError) = Build(Base(), Layer(ModA, LayerOperation.Patch, entries));

        Assert.Empty(withError);
    }

    // CA-RC009-1: a null removes a key only in a patch.
    [Theory]
    [InlineData(LayerOperation.Add, "mud")]
    [InlineData(LayerOperation.Replace, "firewood")]
    public void TryBuild_NullOutsideAPatch_IsAnError(LayerOperation operation, string id)
    {
        var layer = Layer(ModA, operation, $$"""[ { "id": "{{id}}", "mass_g": 3, "use": null } ]""");

        var (_, withError) = Build(Base(), layer);

        Assert.Equal($"resources.{id}.use", Assert.Single(Assert.Single(withError).Errors).Key);
    }

    // CA-RC009-1: the target of a change must exist.
    [Fact]
    public void TryBuild_ChangeToAnUnknownTable_ReportsItsLine()
    {
        var file = File(ModA, """[ { "id": "x" } ]""");
        var layer = new SourcedLayer(ModA, [new SourcedChange("crops", LayerOperation.Add, file, "/0")]);

        var (_, withError) = Build(Base(), layer);

        var error = Assert.Single(Assert.Single(withError).Errors);
        Assert.Equal(1, error.Line);
        Assert.Contains("crops", error.Reason);
    }

    // CA-RC009-2
    [Theory]
    [InlineData("""[ { "id": "firewood", "mass_g": null } ]""", "resources.firewood.mass_g")]
    [InlineData("""[ { "id": "firewood", "use": { "heat": null } } ]""", "resources.firewood.use.heat")]
    [InlineData("""[ { "id": "water", "use": { "smoke": 2 } } ]""", "resources.water.use.heat")]
    public void TryBuild_ValidPatchWithAnInvalidResult_NamesTheOriginWithoutALine(string entries, string key)
    {
        var (content, withError) = Build(Base(), Layer(ModA, LayerOperation.Patch, entries));

        var layer = Assert.Single(withError);
        Assert.Equal(ModA, layer.Origin);
        var error = Assert.Single(layer.Errors);
        Assert.Equal(ModA, error.File);
        Assert.Null(error.Line);
        Assert.Equal(key, error.Key);
        Assert.Equal(["firewood", "water"], Ids(content));
    }

    // CA-RC009-2: a rule of the whole list is only known once composed.
    [Fact]
    public void TryBuild_LayerThatOverflowsTheList_NamesTheOriginWithoutALine()
    {
        var first = Layer(ModA, LayerOperation.Add, """[ { "id": "a", "mass_g": 1 }, { "id": "b", "mass_g": 1 } ]""");
        var second = Layer(ModB, LayerOperation.Add, """[ { "id": "c", "mass_g": 1 } ]""");

        var (content, withError) = Build(Base(), first, second);

        var layer = Assert.Single(withError);
        Assert.Equal(ModB, layer.Origin);
        var error = Assert.Single(layer.Errors);
        Assert.Null(error.Line);
        Assert.Equal(TableName, error.Key);
        Assert.Equal(["a", "b", "firewood", "water"], Ids(content));
    }

    // CA-RC009-2: the layer that breaks the entry is blamed, not a later one that also touches it.
    [Fact]
    public void TryBuild_LaterLayerOnABrokenEntry_BlamesOnlyTheOneThatBrokeIt()
    {
        var breaks = Layer(ModA, LayerOperation.Patch, """[ { "id": "firewood", "mass_g": null } ]""");
        var innocent = Layer(ModB, LayerOperation.Patch, """[ { "id": "firewood", "use": { "smoke": 2 } } ]""");

        var (_, withError) = Build(Base(), breaks, innocent);

        Assert.Equal([ModA], withError.Select(layer => layer.Origin));
    }

    // CA-RC009-1: a change that does not fit leaves its layer out, and so what depended on it.
    [Fact]
    public void TryBuild_LayerThatDependsOnARejectedOne_IsRejectedToo()
    {
        var rejected = Layer(ModA, LayerOperation.Add, """[ { "id": "mud", "mass_g": 2 }, { "id": "x" } ]""");
        var dependent = Layer(ModB, LayerOperation.Patch, """[ { "id": "mud", "mass_g": 3 } ]""");

        var (content, withError) = Build(Base(), rejected, dependent);

        Assert.Equal([ModA, ModB], withError.Select(layer => layer.Origin));
        Assert.Null(withError[1].Errors[0].Line);
        Assert.Equal(["firewood", "water"], Ids(content));
    }

    // CA-RC009-1: the layer is left out of every table, not only of the one that fails.
    [Fact]
    public void TryBuild_LayerThatFailsInOneTable_IsNotAppliedToTheOthersEither()
    {
        const string Other = "crops";
        LayeredTable[] tables = [Table(), new(Other, Schema.Replace(TableName, Other), TypedTable)];
        var baseGame = Merge(Base(), Layer(BaseOrigin, LayerOperation.Add, BaseEntries, Other));
        var half = Merge(
            Layer(ModA, LayerOperation.Add, """[ { "id": "millet", "mass_g": 4 } ]"""),
            Layer(ModA, LayerOperation.Patch, """[ { "id": "firewood", "mass_g": null } ]""", Other));

        Assert.True(LayerValidator.TryBuild(tables, [baseGame, half], out var content, out var withError));

        Assert.Equal([ModA], withError.Select(layer => layer.Origin));
        Assert.Equal(["firewood", "water"], Ids(content));
    }

    // Layers are made of entries: what the schema asks of the header of a file does not reach them.
    [Theory]
    [InlineData("""
        "schema_version": { "const": 3 }
        """)]
    [InlineData("""
        "schema_version": { "type": "integer", "minimum": 2 }
        """)]
    public void TryBuild_SchemaThatConstrainsTheHeader_StillTakesTheEntries(string version)
    {
        var schema = Schema.Replace("\"schema_version\": { \"type\": \"integer\" }", version.Trim());

        var built = LayerValidator.TryBuild(
            [new LayeredTable(TableName, schema, TypedTable)], [Base()], out _, out var withError);

        Assert.True(built, string.Join('\n', Describe(withError)));
    }

    // CA-RC009-3
    [Theory]
    [InlineData(LayerOperation.Add, """[ { "id": "water", "mass_g": 0 }, { "id": "firewood", "mass_g": 1 } ]""")]
    [InlineData(LayerOperation.Add, """[ { "id": "water", "mass_g": 1 } ]""")]
    [InlineData(LayerOperation.Replace, """[ { "id": "water", "mass_g": 1 } ]""")]
    public void TryBuild_InvalidBaseGame_GivesNoContent(LayerOperation operation, string entries)
    {
        var good = Layer(ModA, LayerOperation.Add, """[ { "id": "millet", "mass_g": 4 } ]""");

        var built = LayerValidator.TryBuild(
            [Table()], [Layer(BaseOrigin, operation, entries), good], out var content, out var withError);

        Assert.False(built);
        Assert.Null(content);
        Assert.Equal([BaseOrigin], withError.Select(layer => layer.Origin));
        Assert.NotEmpty(withError[0].Errors);
    }

    // CA-RC009-4
    [Theory]
    [InlineData("firewood", "firewood")]
    [InlineData("firewood", "water")]
    public void TryBuild_SameLayersInAnotherOrder_GivesAnotherHash(string firstId, string secondId)
    {
        var first = Layer(ModA, LayerOperation.Patch, $$"""[ { "id": "{{firstId}}", "mass_g": 10 } ]""");
        var second = Layer(ModB, LayerOperation.Patch, $$"""[ { "id": "{{secondId}}", "mass_g": 20 } ]""");

        var (forward, _) = Build(Base(), first, second);
        var (backward, _) = Build(Base(), second, first);

        Assert.NotEqual(forward.Hash, backward.Hash);
    }

    // CA-RC009-4: a layer with errors is not loaded, so it is not part of the load order.
    [Fact]
    public void TryBuild_LayerWithErrors_StaysOutOfTheHash()
    {
        var bad = Layer(ModA, LayerOperation.Add, """[ { "id": "stone" } ]""");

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
            Layer(ModA, LayerOperation.Add, """[ { "id": "b" }, { "id": "a", "mass_g": 0, "z": 1 } ]"""),
            Layer(ModB, LayerOperation.Patch, """[ { "id": "firewood", "mass_g": 8 } ]"""),
        ];

        var (first, firstErrors) = Build(layers);
        var (second, secondErrors) = Build(layers);

        Assert.Equal(Describe(firstErrors), Describe(secondErrors));
        Assert.Equal(first.Hash, second.Hash);
    }

    // Rules of an entry that a patch, read on its own, seems to break. The base game meets them all.
    private const string MinimumOfNames = """
        "allOf": [ { "properties": { "use": { "minProperties": 2 } } } ]
        """;

    private const string NamesThatGoTogether = """
        "allOf": [ { "properties": { "use": { "dependentRequired": { "smoke": ["heat"] } } } } ]
        """;

    private const string Conditional = """
        "if": { "properties": { "use": false } },
        "then": { "properties": { "mass_g": { "minimum": 6 } } }
        """;

    private const string Alternatives = """
        "oneOf": [
          { "required": ["use"], "properties": { "use": { "properties": { "heat": { "const": 3 } } } } },
          { "properties": { "use": { "properties": { "heat": { "const": 0 } } } } }
        ]
        """;

    // CA-RC025-1 (TD-106)
    [Theory]
    [InlineData(MinimumOfNames, """[ { "id": "firewood", "use": { "smoke": 2 } } ]""", "\"smoke\":2")]
    [InlineData(NamesThatGoTogether, """[ { "id": "firewood", "use": { "smoke": 2 } } ]""", "\"smoke\":2")]
    [InlineData(Conditional, """[ { "id": "firewood", "mass_g": 4 } ]""", "\"mass_g\":4")]
    [InlineData(Alternatives, """[ { "id": "firewood", "use": { "smoke": 2 } } ]""", "\"smoke\":2")]
    public void TryBuild_ValidPatchUnderRulesOfTheWholeEntry_IsApplied(string rules, string entries, string patched)
    {
        var (content, withError) = BuildWith(WithEntryRules(rules), Base(), Layer(ModA, LayerOperation.Patch, entries));

        Assert.Empty(Describe(withError));
        var resources = Assert.IsType<ContentTable<Resource>>(content.Tables[TableName]);
        Assert.Contains(patched, resources.Get(resources.IdOf("firewood")).Json);
    }

    // CA-RC025-1: what is really wrong keeps its line, and nothing else is blamed.
    [Fact]
    public void TryBuild_InvalidPatchUnderRulesOfTheWholeEntry_ReportsOnlyWhatIsWrong()
    {
        var patch = Layer(ModA, LayerOperation.Patch, """[ { "id": "firewood", "mass_g": "much", "use": { "smoke": 2 } } ]""");

        var (_, withError) = BuildWith(WithEntryRules(NamesThatGoTogether), Base(), patch);

        var error = Assert.Single(Assert.Single(withError).Errors);
        Assert.Equal((1, "resources.firewood.mass_g"), (error.Line, error.Key));
    }

    // CA-RC025-1: an invalid entry elsewhere in the layer does not bring the valid patch down with it.
    [Fact]
    public void TryBuild_ValidPatchNextToAnInvalidEntry_IsNotReported()
    {
        var layer = Merge(
            Layer(ModA, LayerOperation.Patch, """[ { "id": "firewood", "use": { "smoke": 2 } } ]"""),
            Layer(ModA, LayerOperation.Add, """[ { "id": "mud", "mass_g": 0 } ]"""));

        var (_, withError) = BuildWith(WithEntryRules(NamesThatGoTogether), Base(), layer);

        Assert.Equal(["resources.mud.mass_g"], Assert.Single(withError).Errors.Select(error => error.Key));
    }

    // CA-RC025-1: if the layer cannot be composed, the reason is told.
    [Fact]
    public void TryBuild_PatchUnderRulesOfTheWholeEntryNextToAnAbsentId_NamesTheAbsentId()
    {
        var layer = Layer(ModA, LayerOperation.Patch, """
            [ { "id": "firewood", "use": { "smoke": 2 } }, { "id": "nothing" } ]
            """);

        var (_, withError) = BuildWith(WithEntryRules(NamesThatGoTogether), Base(), layer);

        Assert.Contains(Assert.Single(withError).Errors, error => error.Key == "nothing");
    }

    // CA-RC025-2 (TD-107)
    [Theory]
    [InlineData("""{ "type": "object" }""")]
    [InlineData("""{ "properties": { } }""")]
    [InlineData("""{ "properties": { "resources": { "type": "array" } } }""")]
    [InlineData("""{ "properties": { "resources": { "$ref": "#/$defs/list" } }, "$defs": { "list": { "items": { } } } }""")]
    [InlineData("""{ "properties": [ ] }""")]
    [InlineData("""[ ]""")]
    [InlineData("""{ "properties": """)]
    [InlineData("""{ "properties": { "resources": { "items": { "type": 3 } } } }""")]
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
        var schema = Schema.Replace("\"smoke\": { \"type\": \"integer\" }", "\"smoke\": { \"patternProperties\": { \"(\": { } } }");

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
        var schema = Schema.Replace(dialect, $"{dialect} \"$id\": \"https://thegrass.test/resources\",");
        var table = new LayeredTable(TableName, schema, TypedTable);

        var (_, first) = BuildWith(table, Base());
        var (_, second) = BuildWith(table, Base());

        Assert.Empty(Describe(first.Concat(second)));
    }

    // CA-RC025-2: a schema that does not ask for objects still cannot let anything else into a table.
    [Fact]
    public void TryBuild_EntryThatIsNoObject_ReportsItsLine()
    {
        const string schema = """{ "properties": { "resources": { "items": { } } } }""";

        var built = LayerValidator.TryBuild(
            [new LayeredTable(TableName, schema, TypedTable)],
            [Layer(BaseOrigin, LayerOperation.Add, """[ "firewood" ]""")],
            out _,
            out var withError);

        Assert.False(built);
        Assert.Equal(1, Assert.Single(Assert.Single(withError).Errors).Line);
    }

    // CA-RC025-2: what the root asks of a file, however it is written, is not asked of a layer.
    [Theory]
    [InlineData("""
        "allOf": [ { "required": ["adjustment"] } ]
        """)]
    [InlineData("""
        "if": { "required": ["schema_version"] }, "then": { "required": ["adjustment"] }
        """)]
    [InlineData("""
        "anyOf": [ { "required": ["adjustment"] }, { "patternProperties": { "^aju": { "type": "integer" } } } ]
        """)]
    [InlineData("""
        "oneOf": [ { "properties": { "adjustment": { "const": 1 } } }, { "properties": { "adjustment": { "const": 2 } } } ]
        """)]
    [InlineData("""
        "not": { "properties": { "adjustment": { "const": 1 } } }
        """)]
    [InlineData("""
        "$ref": "#/$defs/root"
        """)]
    [InlineData("""
        "minProperties": 4, "dependentRequired": { "resources": ["adjustment"] }
        """)]
    [InlineData("""
        "dependentSchemas": { "resources": { "required": ["adjustment"] } }
        """)]
    // TD-119: these say nothing of the list. It was already there to close, or never reaches "unevaluated".
    [InlineData("""
        "anyOf": [ { "required": ["adjustment"] }, { "unevaluatedProperties": false } ]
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
        "if": { "required": ["adjustment"] }, "then": { "properties": { "resources": { "minItems": 9 } } }
        """, "then")]
    [InlineData("""
        "if": { "required": ["adjustment"] }, "else": { "properties": { "resources": { "minItems": 9 } } }
        """, "else")]
    [InlineData("""
        "if": { "properties": { "resources": { "minItems": 3 } } }, "then": { "required": ["adjustment"] }
        """, "if")]
    [InlineData("""
        "anyOf": [ { "required": ["adjustment"] }, { "properties": { "resources": { "minItems": 9 } } } ]
        """, "anyOf")]
    [InlineData("""
        "oneOf": [ { "properties": { "resources": { "maxItems": 3 } } } ]
        """, "oneOf")]
    [InlineData("""
        "not": { "properties": { "resources": { "minItems": 3 } } }
        """, "not")]
    [InlineData("""
        "dependentSchemas": { "adjustment": { "properties": { "resources": { "maxItems": 3 } } } }
        """, "dependentSchemas")]
    [InlineData("""
        "allOf": [ { "anyOf": [ { "properties": { "resources": { "maxItems": 3 } } } ] } ]
        """, "anyOf")]
    [InlineData("""
        "anyOf": [ { "allOf": [ { "not": { "properties": { "resources": { "maxItems": 1 } } } } ] } ]
        """, "anyOf")]
    [InlineData("""
        "not": { "if": { "properties": { "resources": { "maxItems": 1 } } }, "then": false }
        """, "not")]
    [InlineData("""
        "anyOf": [ { "$ref": "#/$defs/list_short" } ]
        """, "anyOf")]
    [InlineData("""
        "anyOf": [ { "patternProperties": { "^res": { "maxItems": 3 } } } ]
        """, "anyOf")]
    [InlineData("""
        "anyOf": [ { "properties": { "resources": false } }, { "required": ["adjustment"] } ]
        """, "anyOf")]
    [InlineData("""
        "oneOf": [ { "additionalProperties": { "maxItems": 3 } } ]
        """, "oneOf")]
    [InlineData("""
        "anyOf": [ { "unevaluatedProperties": { "maxItems": 3 } }, { "required": ["adjustment"] } ]
        """, "anyOf")]
    [InlineData("""
        "if": { "required": ["adjustment"] }, "then": { "allOf": [ { "unevaluatedProperties": { "maxItems": 3 } } ] }
        """, "then")]
    public void TryBuild_ListRuleUnderARootCondition_IsAnErrorOfTheSchema(string rules, string keyword)
    {
        var table = WithRootRules(rules);
        table = table with
        {
            SchemaText = table.SchemaText.Replace(
                "\"$defs\": {", "\"$defs\": { \"list_short\": { \"properties\": { \"resources\": { \"maxItems\": 3 } } },"),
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
            "allOf": [ { "properties": { "resources": { "maxItems": 2 } } } ]
            """;

        var (_, withError) = BuildWith(
            WithRootRules(rules), Base(), Layer(ModA, LayerOperation.Add, """[ { "id": "millet", "mass_g": 4 } ]"""));

        Assert.Equal([TableName], Assert.Single(withError).Errors.Select(error => error.Key));
    }

    private static LayeredTable WithEntryRules(string rules)
    {
        const string place = "\"required\": [\"id\", \"mass_g\"],";
        return new LayeredTable(TableName, Schema.Replace(place, $"{rules.Trim()}, {place}"), TypedTable);
    }

    private static LayeredTable WithRootRules(string rules)
    {
        const string place = "\"required\": [\"$schema\", \"schema_version\", \"resources\", \"adjustment\"],";
        var schema = Schema
            .Replace(place, $"{rules.Trim()}, {place}")
            .Replace("\"$defs\": {", "\"$defs\": { \"root\": { \"required\": [\"adjustment\"] },");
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
