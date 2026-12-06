using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class ValidationPipelineTests
{
    private const string Resources = "recursos";
    private const string Recipes = "recetas";
    private const string Buildings = "edificios";
    private const string Trades = "oficios";

    private const string ValidResources = """[ { "id": "lena" }, { "id": "agua" } ]""";
    private const string BrokenResources = """[ { "id": "lena", "color": 1 } ]""";

    // CA-RC010-1
    [Fact]
    public void Validate_ReferenceToAnAbsentId_NamesFileLineKeyAndId()
    {
        var recipes = Table(Recipes, Reference("insumo", Resources), """
            [
              { "id": "pan",
                "insumo": "trigo" }
            ]
            """);

        var error = Assert.Single(Validate(ResourceTable(), recipes));

        Assert.Equal(
            "recetas.jsonc:5 [recetas.pan.insumo] the ID 'trigo' does not exist in the table 'recursos'", error.ToString());
    }

    // CA-RC010-1
    [Fact]
    public void Validate_ReferencesToExistingIds_GivesNoErrors()
    {
        var recipes = Table(Recipes, Reference("insumo", Resources), """[ { "id": "pan", "insumo": "agua" } ]""");

        Assert.Empty(Validate(ResourceTable(), recipes));
    }

    // CA-RC010-1: ids are compared exactly.
    [Theory]
    [InlineData("Agua")]
    [InlineData("agu")]
    [InlineData("")]
    public void Validate_ReferenceThatAlmostMatches_IsAnError(string id)
    {
        var recipes = Table(Recipes, Reference("insumo", Resources), $$"""[ { "id": "pan", "insumo": "{{id}}" } ]""");

        Assert.Equal(["recetas.pan.insumo"], Keys(Validate(ResourceTable(), recipes)));
    }

    // CA-RC010-1
    [Fact]
    public void Validate_BrokenReferencesInListsAndNestedObjects_AreAllReported()
    {
        const string Fields = """
            "salidas": { "type": "array", "items": { "type": "string", "x-ref": "recursos" } },
            "coste": { "type": "object", "properties": { "de": { "$ref": "#/$defs/recurso" } } }
            """;
        const string Definitions = """ "recurso": { "type": "string", "x-ref": "recursos" } """;
        var recipes = Table(Recipes, Fields, """
            [
              { "id": "pan", "salidas": [ "lena", "miga" ] },
              { "id": "sopa", "coste": { "de": "sal" } }
            ]
            """, Definitions);

        Assert.Equal(
            ["4 recetas.pan.salidas.1", "5 recetas.sopa.coste.de"],
            Validate(ResourceTable(), recipes).Select(error => $"{error.Line} {error.Key}"));
    }

    // CA-RC010-1: the names of a map may be references too.
    [Theory]
    [InlineData("""{ "type": "string", "x-ref": "recursos" }""")]
    [InlineData("""{ "$ref": "#/$defs/recurso" }""")]
    public void Validate_ReferenceInTheNamesOfAMap_IsChecked(string names)
    {
        const string Definitions = """ "recurso": { "type": "string", "x-ref": "recursos" } """;
        var recipes = Table(Recipes, $$""" "coste": { "type": "object", "propertyNames": {{names}} } """, """
            [ { "id": "pan",
                "coste": { "lena": 1,
                           "trigo": 2 } } ]
            """, Definitions);

        Assert.Equal(
            ["5 recetas.pan.coste.trigo"],
            Validate(ResourceTable(), recipes).Select(error => $"{error.Line} {error.Key}"));
    }

    // CA-RC010-1: a table may point to itself.
    [Fact]
    public void Validate_ReferenceWithinTheSameTable_IsChecked()
    {
        var recipes = Table(Recipes, Reference("antes", Recipes), """
            [ { "id": "pan" }, { "id": "sopa", "antes": "pan" }, { "id": "gachas", "antes": "masa" } ]
            """);

        Assert.Equal(["recetas.gachas.antes"], Keys(Validate(recipes)));
    }

    // CA-RC010-1: where several targets are written for one value, one of them must have the id.
    [Theory]
    [InlineData("lena", 0)]
    [InlineData("casa", 0)]
    [InlineData("nada", 1)]
    public void Validate_ReferenceWithAlternativeTargets_AcceptsAnIdOfAnyOfThem(string id, int errors)
    {
        const string Field = """
            "uso": { "anyOf": [
              { "type": "string", "x-ref": "recursos" },
              { "type": "string", "x-ref": "edificios" } ] }
            """;
        var recipes = Table(Recipes, Field, $$"""[ { "id": "pan", "uso": "{{id}}" } ]""");
        var buildings = Table(Buildings, string.Empty, """[ { "id": "casa" } ]""");

        var found = Validate(ResourceTable(), buildings, recipes);

        Assert.Equal(errors, found.Count);
        Assert.All(found, error => Assert.Contains("'edificios', 'recursos'", error.Reason, StringComparison.Ordinal));
    }

    // TD-108
    [Theory]
    [InlineData("""{ "type": "array", "contains": { "type": "string", "x-ref": "recursos" } }""", """["nada"]""", "recetas.pan.uso.0")]
    [InlineData("""{ "type": "array", "prefixItems": [{ "type": "string" }], "unevaluatedItems": { "type": "string", "x-ref": "recursos" } }""", """["libre", "nada"]""", "recetas.pan.uso.1")]
    [InlineData("""{ "type": "object", "unevaluatedProperties": { "type": "string", "x-ref": "recursos" } }""", """{ "a": "nada" }""", "recetas.pan.uso.a")]
    public void Validate_ReferenceInsideAListOrAMap_IsChecked(string field, string value, string key)
    {
        var recipes = Table(Recipes, $"\"uso\": {field}", $$"""[ { "id": "pan", "uso": {{value}} } ]""");

        Assert.Equal([key], Keys(Validate(ResourceTable(), recipes)));
    }

    // TD-109
    [Theory]
    [InlineData("\"ninguno\"", 0)]
    [InlineData("\"lena\"", 0)]
    [InlineData("\"nada\"", 1)]
    public void Validate_ReferenceOfAnAlternative_IsNotAskedOfAValueOfAnother(string value, int errors)
    {
        const string Field = """
            "uso": { "anyOf": [ { "type": "string", "x-ref": "recursos" }, { "const": "ninguno" } ] }
            """;
        var recipes = Table(Recipes, Field, $$"""[ { "id": "pan", "uso": {{value}} } ]""");

        Assert.Equal(errors, Validate(ResourceTable(), recipes).Count);
    }

    // TD-109: only the branch that holds for the entry says what its field refers to.
    [Theory]
    [InlineData("recurso", "lena", 0)]
    [InlineData("recurso", "casa", 1)]
    [InlineData("edificio", "casa", 0)]
    [InlineData("edificio", "lena", 1)]
    [InlineData("libre", "nada", 0)]
    public void Validate_ReferenceOfADiscriminatedBranch_FollowsTheBranchThatHolds(string kind, string id, int errors)
    {
        const string Field = """
            "uso": { "type": "object", "oneOf": [
              { "properties": { "tipo": { "const": "recurso" }, "de": { "type": "string", "x-ref": "recursos" } } },
              { "properties": { "tipo": { "const": "edificio" }, "de": { "type": "string", "x-ref": "edificios" } } },
              { "properties": { "tipo": { "const": "libre" }, "de": { "type": "string" } } } ] }
            """;
        var recipes = Table(Recipes, Field, $$"""[ { "id": "pan", "uso": { "tipo": "{{kind}}", "de": "{{id}}" } } ]""");
        var buildings = Table(Buildings, string.Empty, """[ { "id": "casa" } ]""");

        Assert.Equal(errors, Validate(ResourceTable(), buildings, recipes).Count);
    }

    // CA-RC010-3: a reference to a table that does not exist is a fault of the schema.
    [Theory]
    [InlineData("""{ "type": "string", "x-ref": "recursoss" }""", "the table 'recursoss' does not exist")]
    [InlineData("""{ "type": "string", "x-ref": 3 }""", "'x-ref' must be the name of a table")]
    [InlineData("""{ "type": "string", "x-ref": "" }""", "'x-ref' must be the name of a table")]
    [InlineData("""{ "type": "array", "x-ref": "recursos" }""", "'x-ref' only applies to a field of type 'string'")]
    public void Validate_MalformedReferenceMark_IsAnErrorOfTheSchema(string field, string reason)
    {
        var recipes = Table(Recipes, $"\"insumo\": {field}", """[ { "id": "pan" } ]""");

        var error = Assert.Single(Validate(ResourceTable(), recipes));

        Assert.Equal(("recetas.schema.json", "recetas.insumo", reason), (error.File, error.Key, error.Reason));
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
            new Probe("alfa", run),
            new Probe("Omega", run),
        ];

        ValidationPipeline.Validate([ResourceTable()], [validators[a], validators[b], validators[c], validators[d]]);

        // Ties are broken by the ordinal order of the ids: capitals first.
        Assert.Equal(["Omega", "alfa", "zeta", "beta"], run);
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
                new Probe("libre", run),
                new Probe("uno", run, after: ["dos"]),
                new Probe("dos", run, after: ["tres"]),
                new Probe("tres", run, after: ["uno"]),
                new Probe("detras", run, after: ["uno"]),
            ]));

        Assert.Equal("cycle between validators: 'dos' -> 'tres' -> 'uno' -> 'dos'", failure.Message);
        Assert.Empty(run);
    }

    // CA-RC010-3
    [Fact]
    public void Validate_ValidatorAfterItself_IsACycle()
    {
        var failure = Assert.Throws<InvalidOperationException>(
            () => ValidationPipeline.Validate([ResourceTable()], [new Probe("uno", [], after: ["uno"])]));

        Assert.Equal("cycle between validators: 'uno' -> 'uno'", failure.Message);
    }

    // CA-RC010-3
    [Fact]
    public void Validate_ValidatorThatReadsAnUnknownTable_FailsNamingBoth()
    {
        var run = new List<string>();

        var failure = Assert.Throws<InvalidOperationException>(() => ValidationPipeline.Validate(
            [ResourceTable()], [new Probe("a", run), new Probe("puestos", run, reads: [Resources, "atributos"])]));

        Assert.Equal("the validator 'puestos' reads the table 'atributos', which does not exist", failure.Message);
        Assert.Empty(run);
    }

    // CA-RC010-3
    [Fact]
    public void Validate_ValidatorAfterAnUnknownOne_FailsNamingBoth()
    {
        var failure = Assert.Throws<InvalidOperationException>(
            () => ValidationPipeline.Validate([ResourceTable()], [new Probe("a", [], after: ["nadie"])]));

        Assert.Equal("the validator 'a' goes after 'nadie', which does not exist", failure.Message);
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
        var recipes = Table(Recipes, Reference("insumo", Resources), """[ { "id": "pan", "insumo": "nada" } ]""");
        var buildings = Table(Buildings, Reference("oficio", Trades), """[ { "id": "casa", "oficio": "nadie" } ]""");
        var trades = Table(Trades, string.Empty, """[ { "id": "tejedor" } ]""");

        var errors = ValidationPipeline.Validate(
            [resources, recipes, buildings, trades],
            [
                new Probe("de_recursos", run, reads: [Resources]),
                new Probe("de_ambos", run, reads: [Recipes, Resources]),
                new Probe("de_recetas", run, reads: [Recipes]),
                new Probe("de_oficios", run, reads: [Trades], after: ["de_recursos"]),
            ]);

        // The broken reference of 'edificios' is reported, and its being broken stops nobody here.
        Assert.Equal(["recursos.lena.color", "edificios.casa.oficio"], Keys(errors));
        Assert.Equal(["de_recetas", "de_oficios"], run);
    }

    // CA-RC010-4
    [Fact]
    public void Validate_SchemaErrorsInTheTableThatRefers_LeaveItsReferencesUnchecked()
    {
        var recipes = Table(
            Recipes, Reference("insumo", Resources), """[ { "id": "pan", "insumo": "nada", "color": 1 } ]""");

        Assert.Equal(["recetas.pan.color"], Keys(Validate(ResourceTable(), recipes)));
    }

    // CA-RC010-4: a table with broken references is not fit for the cross checks either.
    [Fact]
    public void Validate_TableWithABrokenReference_StopsTheCrossChecksThatReadIt()
    {
        var run = new List<string>();
        var recipes = Table(Recipes, Reference("insumo", Resources), """[ { "id": "pan", "insumo": "nada" } ]""");

        ValidationPipeline.Validate(
            [ResourceTable(), recipes],
            [new Probe("de_recetas", run, reads: [Recipes]), new Probe("de_recursos", run, reads: [Resources])]);

        Assert.Equal(["de_recursos"], run);
    }

    // CA-RC010-4
    [Fact]
    public void Validate_SchemaThatCannotBeRead_IsAnErrorOfItsTableOnly()
    {
        var run = new List<string>();
        var recipes = Table(Recipes, string.Empty, "[]") with { SchemaText = "{" };

        var errors = ValidationPipeline.Validate(
            [ResourceTable(), recipes],
            [new Probe("de_recetas", run, reads: [Recipes]), new Probe("de_recursos", run, reads: [Resources])]);

        Assert.Equal("recetas.schema.json", Assert.Single(errors).File);
        Assert.Equal(["de_recursos"], run);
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
        var recipes = Table(Recipes, Reference("insumo", Resources), """[ { "id": "pan", "insumo": "nada" } ]""");
        var buildings = Table(Buildings, Reference("oficio", Trades), """[ { "id": "casa", "oficio": "nadie" } ]""");
        var trades = Table(Trades, string.Empty, """[ { "id": "tejedor", "color": 1 } ]""");
        var resources = ResourceTable();
        Probe[] validators = [new("b", [], fails: true), new("a", [], fails: true)];

        var first = ValidationPipeline.Validate([resources, recipes, buildings, trades], validators);
        var second = ValidationPipeline.Validate([trades, buildings, recipes, resources], validators.Reverse().ToArray());

        // Schema errors first, then references, each by table name; the cross checks last.
        Assert.Equal(["oficios.tejedor.color", "recetas.pan.insumo", "a", "b"], Keys(first));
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
                "version_esquema": { "type": "integer" },
                "{{name}}": { "type": "array", "items": {
                  "type": "object", "additionalProperties": false,
                  "properties": { "id": { "type": "string" }{{more}} } } }
              },
              "$defs": { {{definitions}} }
            }
            """;
        var data = $$"""
            { "$schema": "{{name}}.schema.json", "version_esquema": 1,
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
            return fails ? [new ContentError("prueba", null, id, "falla")] : [];
        }
    }
}
