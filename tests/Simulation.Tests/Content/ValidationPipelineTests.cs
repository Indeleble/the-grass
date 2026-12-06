using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class ValidationPipelineTests
{
    private const string Resources = "resources";
    private const string Recipes = "recipes";
    private const string Buildings = "buildings";
    private const string Trades = "trades";

    private const string ValidResources = """[ { "id": "firewood" }, { "id": "water" } ]""";
    private const string BrokenResources = """[ { "id": "firewood", "color": 1 } ]""";

    // CA-RC010-1
    [Fact]
    public void Validate_ReferenceToAnAbsentId_NamesFileLineKeyAndId()
    {
        var recipes = Table(Recipes, Reference("input", Resources), """
            [
              { "id": "bread",
                "input": "wheat" }
            ]
            """);

        var error = Assert.Single(Validate(ResourceTable(), recipes));

        Assert.Equal(
            "recipes.jsonc:5 [recipes.bread.input] the ID 'wheat' does not exist in the table 'resources'", error.ToString());
    }

    // CA-RC010-1
    [Fact]
    public void Validate_ReferencesToExistingIds_GivesNoErrors()
    {
        var recipes = Table(Recipes, Reference("input", Resources), """[ { "id": "bread", "input": "water" } ]""");

        Assert.Empty(Validate(ResourceTable(), recipes));
    }

    // CA-RC010-1: ids are compared exactly.
    [Theory]
    [InlineData("Water")]
    [InlineData("agu")]
    [InlineData("")]
    public void Validate_ReferenceThatAlmostMatches_IsAnError(string id)
    {
        var recipes = Table(Recipes, Reference("input", Resources), $$"""[ { "id": "bread", "input": "{{id}}" } ]""");

        Assert.Equal(["recipes.bread.input"], Keys(Validate(ResourceTable(), recipes)));
    }

    // CA-RC010-1
    [Fact]
    public void Validate_BrokenReferencesInListsAndNestedObjects_AreAllReported()
    {
        const string Fields = """
            "outputs": { "type": "array", "items": { "type": "string", "x-ref": "resources" } },
            "cost": { "type": "object", "properties": { "de": { "$ref": "#/$defs/resource" } } }
            """;
        const string Definitions = """ "resource": { "type": "string", "x-ref": "resources" } """;
        var recipes = Table(Recipes, Fields, """
            [
              { "id": "bread", "outputs": [ "firewood", "crumb" ] },
              { "id": "soup", "cost": { "de": "salt" } }
            ]
            """, Definitions);

        Assert.Equal(
            ["4 recipes.bread.outputs.1", "5 recipes.soup.cost.de"],
            Validate(ResourceTable(), recipes).Select(error => $"{error.Line} {error.Key}"));
    }

    // CA-RC010-1: the names of a map may be references too.
    [Theory]
    [InlineData("""{ "type": "string", "x-ref": "resources" }""")]
    [InlineData("""{ "$ref": "#/$defs/resource" }""")]
    public void Validate_ReferenceInTheNamesOfAMap_IsChecked(string names)
    {
        const string Definitions = """ "resource": { "type": "string", "x-ref": "resources" } """;
        var recipes = Table(Recipes, $$""" "cost": { "type": "object", "propertyNames": {{names}} } """, """
            [ { "id": "bread",
                "cost": { "firewood": 1,
                           "wheat": 2 } } ]
            """, Definitions);

        Assert.Equal(
            ["5 recipes.bread.cost.wheat"],
            Validate(ResourceTable(), recipes).Select(error => $"{error.Line} {error.Key}"));
    }

    // CA-RC010-1: a table may point to itself.
    [Fact]
    public void Validate_ReferenceWithinTheSameTable_IsChecked()
    {
        var recipes = Table(Recipes, Reference("before", Recipes), """
            [ { "id": "bread" }, { "id": "soup", "before": "bread" }, { "id": "porridge", "before": "mass" } ]
            """);

        Assert.Equal(["recipes.porridge.before"], Keys(Validate(recipes)));
    }

    // CA-RC010-1: where several targets are written for one value, one of them must have the id.
    [Theory]
    [InlineData("firewood", 0)]
    [InlineData("house", 0)]
    [InlineData("nothing", 1)]
    public void Validate_ReferenceWithAlternativeTargets_AcceptsAnIdOfAnyOfThem(string id, int errors)
    {
        const string Field = """
            "use": { "anyOf": [
              { "type": "string", "x-ref": "resources" },
              { "type": "string", "x-ref": "buildings" } ] }
            """;
        var recipes = Table(Recipes, Field, $$"""[ { "id": "bread", "use": "{{id}}" } ]""");
        var buildings = Table(Buildings, string.Empty, """[ { "id": "house" } ]""");

        var found = Validate(ResourceTable(), buildings, recipes);

        Assert.Equal(errors, found.Count);
        Assert.All(found, error => Assert.Contains("'buildings', 'resources'", error.Reason, StringComparison.Ordinal));
    }

    // TD-108
    [Theory]
    [InlineData("""{ "type": "array", "contains": { "type": "string", "x-ref": "resources" } }""", """["nothing"]""", "recipes.bread.use.0")]
    [InlineData("""{ "type": "array", "prefixItems": [{ "type": "string" }], "unevaluatedItems": { "type": "string", "x-ref": "resources" } }""", """["free", "nothing"]""", "recipes.bread.use.1")]
    [InlineData("""{ "type": "object", "unevaluatedProperties": { "type": "string", "x-ref": "resources" } }""", """{ "a": "nothing" }""", "recipes.bread.use.a")]
    public void Validate_ReferenceInsideAListOrAMap_IsChecked(string field, string value, string key)
    {
        var recipes = Table(Recipes, $"\"use\": {field}", $$"""[ { "id": "bread", "use": {{value}} } ]""");

        Assert.Equal([key], Keys(Validate(ResourceTable(), recipes)));
    }

    // TD-109
    [Theory]
    [InlineData("\"none\"", 0)]
    [InlineData("\"firewood\"", 0)]
    [InlineData("\"nothing\"", 1)]
    public void Validate_ReferenceOfAnAlternative_IsNotAskedOfAValueOfAnother(string value, int errors)
    {
        const string Field = """
            "use": { "anyOf": [ { "type": "string", "x-ref": "resources" }, { "const": "none" } ] }
            """;
        var recipes = Table(Recipes, Field, $$"""[ { "id": "bread", "use": {{value}} } ]""");

        Assert.Equal(errors, Validate(ResourceTable(), recipes).Count);
    }

    // TD-109: only the branch that holds for the entry says what its field refers to.
    [Theory]
    [InlineData("resource", "firewood", 0)]
    [InlineData("resource", "house", 1)]
    [InlineData("building", "house", 0)]
    [InlineData("building", "firewood", 1)]
    [InlineData("free", "nothing", 0)]
    public void Validate_ReferenceOfADiscriminatedBranch_FollowsTheBranchThatHolds(string kind, string id, int errors)
    {
        const string Field = """
            "use": { "type": "object", "oneOf": [
              { "properties": { "type": { "const": "resource" }, "de": { "type": "string", "x-ref": "resources" } } },
              { "properties": { "type": { "const": "building" }, "de": { "type": "string", "x-ref": "buildings" } } },
              { "properties": { "type": { "const": "free" }, "de": { "type": "string" } } } ] }
            """;
        var recipes = Table(Recipes, Field, $$"""[ { "id": "bread", "use": { "type": "{{kind}}", "de": "{{id}}" } } ]""");
        var buildings = Table(Buildings, string.Empty, """[ { "id": "house" } ]""");

        Assert.Equal(errors, Validate(ResourceTable(), buildings, recipes).Count);
    }

    // CA-RC010-3: a reference to a table that does not exist is a fault of the schema.
    [Theory]
    [InlineData("""{ "type": "string", "x-ref": "resourcess" }""", "the table 'resourcess' does not exist")]
    [InlineData("""{ "type": "string", "x-ref": 3 }""", "'x-ref' must be the name of a table")]
    [InlineData("""{ "type": "string", "x-ref": "" }""", "'x-ref' must be the name of a table")]
    [InlineData("""{ "type": "array", "x-ref": "resources" }""", "'x-ref' only applies to a field of type 'string'")]
    public void Validate_MalformedReferenceMark_IsAnErrorOfTheSchema(string field, string reason)
    {
        var recipes = Table(Recipes, $"\"input\": {field}", """[ { "id": "bread" } ]""");

        var error = Assert.Single(Validate(ResourceTable(), recipes));

        Assert.Equal(("recipes.schema.json", "recipes.input", reason), (error.File, error.Key, error.Reason));
        Assert.NotNull(error.Line);
    }

    // CA-RC010-2
    [Theory]
    [InlineData(0, 1, 2, 3)]
    [InlineData(3, 2, 1, 0)]
    [InlineData(1, 3, 0, 2)]
    [InlineData(2, 0, 3, 1)]
    public void Validate_ValidatorsRegisteredInAnyOrder_RunInTheSameTopologicalOrder(int a, int b, int c, int d)
    {
        var run = new List<string>();
        ICrossValidator[] validators =
        [
            new Probe("zeta", run),
            new Probe("beta", run, after: ["zeta"]),
            new Probe("alpha", run),
            new Probe("Omega", run),
        ];

        ValidationPipeline.Validate([ResourceTable()], [validators[a], validators[b], validators[c], validators[d]]);

        // Ties are broken by the ordinal order of the ids: capitals first.
        Assert.Equal(["Omega", "alpha", "zeta", "beta"], run);
    }

    // CA-RC010-2
    [Fact]
    public void Validate_ValidatorFreedByAnother_TakesItsPlaceAmongThoseReady()
    {
        var run = new List<string>();

        ValidationPipeline.Validate(
            [ResourceTable()],
            [new Probe("c", run), new Probe("b", run, after: ["a"]), new Probe("a", run), new Probe("d", run)]);

        Assert.Equal(["a", "b", "c", "d"], run);
    }

    // CA-RC010-2: the errors come out in the order the validators run.
    [Fact]
    public void Validate_ErrorsOfSeveralValidators_FollowTheRunningOrder()
    {
        var run = new List<string>();

        var errors = ValidationPipeline.Validate(
            [ResourceTable()],
            [new Probe("b", run, fails: true), new Probe("a", run, fails: true)]);

        Assert.Equal(["a", "b"], Keys(errors));
    }

    // CA-RC010-3
    [Fact]
    public void Validate_CycleOfValidators_FailsNamingOnlyThoseInIt()
    {
        var run = new List<string>();

        var failure = Assert.Throws<InvalidOperationException>(() => ValidationPipeline.Validate(
            [ResourceTable()],
            [
                new Probe("free", run),
                new Probe("one", run, after: ["two"]),
                new Probe("two", run, after: ["three"]),
                new Probe("three", run, after: ["one"]),
                new Probe("behind", run, after: ["one"]),
            ]));

        Assert.Equal("cycle between validators: 'one' -> 'two' -> 'three' -> 'one'", failure.Message);
        Assert.Empty(run);
    }

    // CA-RC010-3
    [Fact]
    public void Validate_ValidatorAfterItself_IsACycle()
    {
        var failure = Assert.Throws<InvalidOperationException>(
            () => ValidationPipeline.Validate([ResourceTable()], [new Probe("one", [], after: ["one"])]));

        Assert.Equal("cycle between validators: 'one' -> 'one'", failure.Message);
    }

    // CA-RC010-3
    [Fact]
    public void Validate_ValidatorThatReadsAnUnknownTable_FailsNamingBoth()
    {
        var run = new List<string>();

        var failure = Assert.Throws<InvalidOperationException>(() => ValidationPipeline.Validate(
            [ResourceTable()], [new Probe("a", run), new Probe("posts", run, reads: [Resources, "atributos"])]));

        Assert.Equal("the validator 'posts' reads the table 'atributos', which does not exist", failure.Message);
        Assert.Empty(run);
    }

    // CA-RC010-3
    [Fact]
    public void Validate_ValidatorAfterAnUnknownOne_FailsNamingBoth()
    {
        var failure = Assert.Throws<InvalidOperationException>(
            () => ValidationPipeline.Validate([ResourceTable()], [new Probe("a", [], after: ["nobody"])]));

        Assert.Equal("the validator 'a' goes after 'nobody', which does not exist", failure.Message);
    }

    // CA-RC010-3: without unique ids there is no order to give.
    [Fact]
    public void Validate_RepeatedValidatorId_FailsNamingIt()
    {
        var failure = Assert.Throws<InvalidOperationException>(
            () => ValidationPipeline.Validate([ResourceTable()], [new Probe("a", []), new Probe("a", [])]));

        Assert.Equal("there are two validators with the ID 'a'", failure.Message);
    }

    // CA-RC010-4
    [Fact]
    public void Validate_TableWithSchemaErrors_StopsWhatReadsItAndNothingElse()
    {
        var run = new List<string>();
        var resources = Table(Resources, string.Empty, BrokenResources);
        var recipes = Table(Recipes, Reference("input", Resources), """[ { "id": "bread", "input": "nothing" } ]""");
        var buildings = Table(Buildings, Reference("trade", Trades), """[ { "id": "house", "trade": "nobody" } ]""");
        var trades = Table(Trades, string.Empty, """[ { "id": "weaver" } ]""");

        var errors = ValidationPipeline.Validate(
            [resources, recipes, buildings, trades],
            [
                new Probe("de_resources", run, reads: [Resources]),
                new Probe("de_both", run, reads: [Recipes, Resources]),
                new Probe("de_recipes", run, reads: [Recipes]),
                new Probe("de_trades", run, reads: [Trades], after: ["de_resources"]),
            ]);

        // The broken reference of 'edificios' is reported, and its being broken stops nobody here.
        Assert.Equal(["resources.firewood.color", "buildings.house.trade"], Keys(errors));
        Assert.Equal(["de_recipes", "de_trades"], run);
    }

    // CA-RC010-4
    [Fact]
    public void Validate_SchemaErrorsInTheTableThatRefers_LeaveItsReferencesUnchecked()
    {
        var recipes = Table(
            Recipes, Reference("input", Resources), """[ { "id": "bread", "input": "nothing", "color": 1 } ]""");

        Assert.Equal(["recipes.bread.color"], Keys(Validate(ResourceTable(), recipes)));
    }

    // CA-RC010-4: a table with broken references is not fit for the cross checks either.
    [Fact]
    public void Validate_TableWithABrokenReference_StopsTheCrossChecksThatReadIt()
    {
        var run = new List<string>();
        var recipes = Table(Recipes, Reference("input", Resources), """[ { "id": "bread", "input": "nothing" } ]""");

        ValidationPipeline.Validate(
            [ResourceTable(), recipes],
            [new Probe("de_recipes", run, reads: [Recipes]), new Probe("de_resources", run, reads: [Resources])]);

        Assert.Equal(["de_resources"], run);
    }

    // CA-RC010-4
    [Fact]
    public void Validate_SchemaThatCannotBeRead_IsAnErrorOfItsTableOnly()
    {
        var run = new List<string>();
        var recipes = Table(Recipes, string.Empty, "[]") with { SchemaText = "{" };

        var errors = ValidationPipeline.Validate(
            [ResourceTable(), recipes],
            [new Probe("de_recipes", run, reads: [Recipes]), new Probe("de_resources", run, reads: [Resources])]);

        Assert.Equal("recipes.schema.json", Assert.Single(errors).File);
        Assert.Equal(["de_resources"], run);
    }

    [Fact]
    public void Validate_Validator_ReceivesTheTablesItDeclaresAndNoOther()
    {
        var probe = new Probe("a", [], reads: [Resources]);
        var recipes = Table(Recipes, string.Empty, "[]");
        var resources = ResourceTable();

        ValidationPipeline.Validate([recipes, resources], [probe]);

        var received = Assert.Single(probe.Received!);
        Assert.Equal(Resources, received.Key);
        Assert.Same(resources.Data, received.Value);
    }

    // Determinism
    [Fact]
    public void Validate_SameInputInAnotherOrder_GivesTheSameErrorsInTheSameOrder()
    {
        var recipes = Table(Recipes, Reference("input", Resources), """[ { "id": "bread", "input": "nothing" } ]""");
        var buildings = Table(Buildings, Reference("trade", Trades), """[ { "id": "house", "trade": "nobody" } ]""");
        var trades = Table(Trades, string.Empty, """[ { "id": "weaver", "color": 1 } ]""");
        var resources = ResourceTable();
        Probe[] validators = [new("b", [], fails: true), new("a", [], fails: true)];

        var first = ValidationPipeline.Validate([resources, recipes, buildings, trades], validators);
        var second = ValidationPipeline.Validate([trades, buildings, recipes, resources], validators.Reverse().ToArray());

        // Schema errors first, then references, each by table name; the cross checks last.
        Assert.Equal(["trades.weaver.color", "recipes.bread.input", "a", "b"], Keys(first));
        Assert.Equal(first.Select(error => error.ToString()), second.Select(error => error.ToString()));
    }

    private static IReadOnlyList<ContentError> Validate(params TableSource[] tables) =>
        ValidationPipeline.Validate(tables, []);

    private static IEnumerable<string> Keys(IEnumerable<ContentError> errors) => errors.Select(error => error.Key);

    private static string Reference(string field, string table) =>
        $$"""
        "{{field}}": { "type": "string", "x-ref": "{{table}}" }
        """;

    private static TableSource ResourceTable() => Table(Resources, string.Empty, ValidResources);

    // The entries start on line 3 of the data file, so their second line is line 4.
    private static TableSource Table(string name, string fields, string entries, string definitions = "")
    {
        var more = fields.Length == 0 ? string.Empty : $", {fields}";
        var schema = $$"""
            {
              "type": "object",
              "properties": {
                "$schema": { "type": "string" },
                "schema_version": { "type": "integer" },
                "{{name}}": { "type": "array", "items": {
                  "type": "object", "additionalProperties": false,
                  "properties": { "id": { "type": "string" }{{more}} } } }
              },
              "$defs": { {{definitions}} }
            }
            """;
        var data = $$"""
            { "$schema": "{{name}}.schema.json", "schema_version": 1,
              "{{name}}":
            {{entries}}
            }
            """;
        Assert.True(JsoncReader.TryRead($"{name}.jsonc", data, out var document, out var error), error?.ToString());
        return new TableSource(name, new ContentFile($"{name}.jsonc", document), $"{name}.schema.json", schema);
    }

    /// <summary>A validator that records that it ran and, if asked to, reports one error with its id as key.</summary>
    private sealed class Probe(
        string id, List<string> run, string[]? reads = null, string[]? after = null, bool fails = false)
        : ICrossValidator
    {
        public string Id => id;

        public IReadOnlyList<string> Reads => reads ?? [];

        public IReadOnlyList<string> RunsAfter => after ?? [];

        public IReadOnlyDictionary<string, ContentFile>? Received { get; private set; }

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            Received = tables;
            run.Add(id);
            return fails ? [new ContentError("test", null, id, "fault")] : [];
        }
    }
}
