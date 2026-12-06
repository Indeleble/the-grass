using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class ParameterOwnershipTests
{
    private const string NeedsSchema = """
        {
          "x-owner": "necesidades",
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "jornada_max_h": { "type": "integer", "x-class": "natural" }
          }
        }
        """;

    // Quoted keys only: the in-memory example of the story, not a schema of the game.
    private const string WorkSchema = """
        {
          "x-owner": "trabajo",
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "jornada_ref": { "type": "string", "x-cites": true },
            "oficios": { "type": "array", "items": { "$ref": "#/$defs/oficio" } }
          },
          "$defs": {
            "clave": { "type": "string", "x-cites": true },
            "oficio": {
              "type": "object",
              "properties": {
                "id": { "type": "string" },
                "limites": { "type": "array", "items": { "$ref": "#/$defs/clave" } },
                "por_turno": { "type": "object", "additionalProperties": { "$ref": "#/$defs/clave" } },
                "por_mes": { "type": "object", "patternProperties": { "^mes_": { "$ref": "#/$defs/clave" } } },
                "par": { "type": "array", "prefixItems": [{ "type": "string" }, { "$ref": "#/$defs/clave" }] },
                "opcional": { "anyOf": [{ "type": "null" }, { "$ref": "#/$defs/clave" }] },
                "nota": { "type": "string" }
              }
            }
          }
        }
        """;

    // CA-RC005-2: two schemas.
    [Fact]
    public void Check_SameKeyInTwoSchemas_NamesTheKeyAndBothPlaces()
    {
        var other = Read("trabajo.schema.json", "{\n \"x-owner\": \"trabajo\",\n \"properties\": {\n \"jornada_max_h\": {} } }");

        var report = Check([other, Read("necesidades.schema.json", NeedsSchema)]);

        Assert.Equal(
            ["trabajo.schema.json:4 [jornada_max_h] repeated parameter: already in necesidades.schema.json:6"],
            Texts(report));
    }

    // CA-RC005-2: two data files.
    [Fact]
    public void Check_SameKeyInTwoDataFiles_NamesTheKeyAndBothPlaces()
    {
        var needs = Read("necesidades.schema.json", NeedsSchema);
        var first = Data("a.jsonc", "{\n \"$schema\": \"n\", \"schema_version\": 1,\n \"jornada_max_h\": 10 }", needs);
        var second = Data("b.jsonc", "{\n \"$schema\": \"n\", \"schema_version\": 1,\n\n \"jornada_max_h\": 10 }", needs);

        var report = Check([needs], second, first);

        Assert.Equal(["b.jsonc:4 [jornada_max_h] repeated parameter: already in a.jsonc:3"], Texts(report));
    }

    // The entries of a table have fields, not parameters.
    [Fact]
    public void Check_SameFieldInsideEntriesOfTwoSchemas_Passes()
    {
        const string Table = "{{ \"x-owner\": \"{0}\", \"properties\": {{ \"{0}\": {{ \"items\": {{ \"properties\": {{ \"id\": {{}} }} }} }} }} }}";
        var report = Check(
        [
            Read("a.schema.json", string.Format(System.Globalization.CultureInfo.InvariantCulture, Table, "recursos")),
            Read("b.schema.json", string.Format(System.Globalization.CultureInfo.InvariantCulture, Table, "oficios")),
        ]);

        Assert.Empty(Texts(report));
    }

    // A parameter repeated by the branches of its own schema is one definition.
    [Fact]
    public void Check_KeyRefinedByABranchOfItsOwnSchema_Passes()
    {
        var schema = Read("a.schema.json", "{ \"x-owner\": \"a\", \"properties\": { \"k\": {} }, \"allOf\": [{ \"properties\": { \"k\": {} } }] }");

        Assert.Empty(Texts(Check([schema])));
    }

    // CA-RC005-2: no owner.
    [Theory]
    [InlineData("{ }")]
    [InlineData("{ \"x-owner\": \"\" }")]
    [InlineData("{ \"x-owner\": 3 }")]
    public void Check_SchemaWithoutOwner_Fails(string schema)
    {
        var report = Check([Read("a.schema.json", schema)]);

        Assert.Equal(["a.schema.json:1 [x-owner] the schema does not declare its owner system"], Texts(report));
    }

    // CA-RC005-3: the cited key exists.
    [Theory]
    [InlineData("\"jornada_ref\": \"necesidades.jornada_max_h\"")]
    [InlineData("\"oficios\": [{ \"id\": \"lenador\", \"limites\": [\"necesidades.jornada_max_h\"], \"nota\": \"necesidades.ausente\" }]")]
    public void Check_CitationOfAnExistingKey_Passes(string member)
    {
        Assert.Empty(Texts(CheckWork(member)));
    }

    // CA-RC005-3: it does not.
    [Theory]
    [InlineData("\"jornada_ref\": \"necesidades.jornada_min_h\"", "jornada_ref", "necesidades.jornada_min_h")]
    [InlineData("\"jornada_ref\": \"trabajo.jornada_max_h\"", "jornada_ref", "trabajo.jornada_max_h")]
    [InlineData("\"jornada_ref\": \"jornada_max_h\"", "jornada_ref", "jornada_max_h")]
    [InlineData("\"jornada_ref\": \"necesidades.schema_version\"", "jornada_ref", "necesidades.schema_version")]
    [InlineData("\"oficios\": [{ \"id\": \"lenador\", \"limites\": [\"x.y\"] }]", "oficios.lenador.limites.0", "x.y")]
    [InlineData("\"oficios\": [{ \"por_turno\": { \"noche\": \"x.y\" } }]", "oficios.0.por_turno.noche", "x.y")]
    [InlineData("\"oficios\": [{ \"por_mes\": { \"mes_1\": \"x.y\", \"otro\": \"x.z\" } }]", "oficios.0.por_mes.mes_1", "x.y")]
    [InlineData("\"oficios\": [{ \"par\": [\"x.z\", \"x.y\"] }]", "oficios.0.par.1", "x.y")]
    [InlineData("\"oficios\": [{ \"opcional\": \"x.y\" }]", "oficios.0.opcional", "x.y")]
    public void Check_CitationOfAnAbsentKey_FailsNamingFileAndKey(string member, string field, string cited)
    {
        var report = CheckWork(member);

        Assert.Equal([$"oficios.jsonc:2 [{field}] the cited key '{cited}' does not exist"], Texts(report));
    }

    // CA-RC005-4
    [Fact]
    public void Check_CorrectSet_PassesAndTellsHowManySchemasItWalked()
    {
        var report = CheckWork("\"jornada_ref\": \"necesidades.jornada_max_h\"");

        Assert.True(report.Passed);
        Assert.Equal(2, report.SchemasChecked);
    }

    // Determinism: stable order by file and key, whatever the order of the input.
    [Fact]
    public void Check_SeveralErrorsInAnyOrder_OrdersThemByFileAndKey()
    {
        var work = Read("trabajo.schema.json", WorkSchema);
        var late = Data("z.jsonc", "{ \"jornada_ref\": \"x.y\" }", work);
        var early = Data("a.jsonc", "{ \"oficios\": [{ \"opcional\": \"x.y\", \"limites\": [\"x.y\"] }] }", work);

        var report = Check([Read("b.schema.json", "{}"), work, Read("a.schema.json", "{}")], late, early);

        Assert.Equal(
            ["a.jsonc:oficios.0.limites.0", "a.jsonc:oficios.0.opcional", "a.schema.json:x-owner", "b.schema.json:x-owner", "z.jsonc:jornada_ref"],
            report.Errors.Select(error => $"{error.File}:{error.Key}"));
    }

    // CA-RC019-4
    [Theory]
    [InlineData("\"properties\": { \"k\": { \"type\": \"integer\", \"x-cites\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"type\": \"array\", \"items\": { \"type\": \"string\" }, \"x-cites\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"x-cites\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"type\": [\"string\", \"null\"], \"x-cites\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"anyOf\": [{ \"type\": \"null\" }, { \"type\": \"string\" }], \"x-cites\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"items\": { \"type\": \"object\", \"x-cites\": true } } }", "k")]
    [InlineData("\"$defs\": { \"d\": { \"type\": \"number\", \"x-cites\": true } }", "$defs.d")]
    [InlineData("\"type\": \"object\", \"x-cites\": true", "$")]
    public void Check_CitationMarkOnSomethingThatIsNotText_IsRejected(string members, string key)
    {
        var report = Check([Read("a.schema.json", $"{{ \"x-owner\": \"a\", {members} }}")]);

        Assert.Equal([$"a.schema.json:1 [{key}] 'x-cites' only applies to a field of type 'string'"], Texts(report));
    }

    // CA-RC019-4: the boundary. The type may be written in another part that always applies.
    [Theory]
    [InlineData("\"properties\": { \"k\": { \"$ref\": \"#/$defs/d\", \"x-cites\": true } }, \"$defs\": { \"d\": { \"type\": \"string\" } }")]
    [InlineData("\"properties\": { \"k\": { \"type\": \"string\" } }, \"then\": { \"properties\": { \"k\": { \"x-cites\": true } } }")]
    [InlineData("\"properties\": { \"k\": { \"type\": \"integer\", \"x-cites\": false } }")]
    public void Check_CitationMarkOnText_Passes(string members)
    {
        Assert.Empty(Texts(Check([Read("a.schema.json", $"{{ \"x-owner\": \"a\", {members} }}")])));
    }

    // A mark written as anything but true or false would be ignored in silence.
    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    public void Check_CitationMarkThatIsNotBoolean_IsReported(string mark)
    {
        var report = Check([Read("a.schema.json", $"{{ \"x-owner\": \"a\", \"properties\": {{ \"k\": {{ \"type\": \"string\", \"x-cites\": {mark} }} }} }}")]);

        Assert.Equal(["a.schema.json:1 [k] 'x-cites' must be true or false"], Texts(report));
    }

    // CA-RC019-5: the data walks through the broken pattern, which is where it used to throw.
    [Fact]
    public void Check_InvalidPatternInPatternProperties_GivesAnErrorInsteadOfThrowing()
    {
        var schema = Read("a.schema.json", "{ \"x-owner\": \"a\", \"properties\": { \"k\": { \"patternProperties\": {\n \"(\": {},\n \"^a\": { \"type\": \"string\", \"x-cites\": true } } } } }");

        var report = Check([schema], Data("a.jsonc", "{ \"k\": { \"ab\": \"x.y\" } }", schema));

        Assert.Equal(
            [
                "a.jsonc:1 [k.ab] the cited key 'x.y' does not exist",
                "a.schema.json:2 [k] invalid expression in 'patternProperties' ('(')",
            ],
            Texts(report));
    }

    // CA-RC019-5: also where no data walks.
    [Fact]
    public void Check_InvalidPatternInADefinition_IsReported()
    {
        var report = Check([Read("a.schema.json", "{ \"x-owner\": \"a\", \"$defs\": { \"d\": { \"patternProperties\": { \"[\": {} } } } }")]);

        Assert.Equal(["a.schema.json:1 [$defs.d] invalid expression in 'patternProperties' ('[')"], Texts(report));
    }

    // TD-108
    [Theory]
    [InlineData("""{ "type": "array", "contains": { "type": "string", "x-cites": true } }""", """["x.y"]""", "k.0")]
    [InlineData("""{ "type": "array", "prefixItems": [{ "type": "string" }], "unevaluatedItems": { "type": "string", "x-cites": true } }""", """["libre", "x.y"]""", "k.1")]
    [InlineData("""{ "type": "object", "properties": { "nota": {} }, "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "nota": "libre", "a": "x.y" }""", "k.a")]
    [InlineData("""{ "type": "object", "propertyNames": { "type": "string", "x-cites": true } }""", """{ "x.y": 1 }""", "k.x.y")]
    public void Check_CitationInsideAListOrAMap_IsVerified(string field, string value, string key)
    {
        var report = CheckField(field, value);

        Assert.Equal([$"a.jsonc:1 [{key}] the cited key 'x.y' does not exist"], Texts(report));
    }

    // TD-108: the boundary. What the schema evaluates elsewhere, or does not match "contains", is no citation.
    [Theory]
    [InlineData("""{ "type": "array", "contains": { "type": "string", "pattern": "^a[.]", "x-cites": true } }""", """["a.k", "libre"]""")]
    [InlineData("""{ "type": "array", "items": { "type": "string" }, "unevaluatedItems": { "type": "string", "x-cites": true } }""", """["libre"]""")]
    [InlineData("""{ "type": "array", "contains": { "const": "libre" }, "unevaluatedItems": { "type": "string", "x-cites": true } }""", """["libre", "a.k"]""")]
    [InlineData("""{ "type": "object", "allOf": [{ "properties": { "nota": {} } }], "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "nota": "libre" }""")]
    [InlineData("""{ "type": "object", "if": { "properties": { "nota": {} } }, "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "nota": "libre" }""")]
    [InlineData("""{ "type": "object", "allOf": [{ "unevaluatedProperties": {} }], "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "nota": "libre" }""")]
    public void Check_TextThatNoCitationMarkReaches_Passes(string field, string value)
    {
        Assert.Empty(Texts(CheckField(field, value)));
    }

    // TD-109
    [Theory]
    [InlineData("""{ "anyOf": [{ "type": "string", "x-cites": true }, { "const": "ninguno" }] }""", "\"ninguno\"")]
    [InlineData("""{ "oneOf": [{ "type": "string", "pattern": "[.]", "x-cites": true }, { "type": "string", "pattern": "^[a-z]+$" }] }""", "\"libre\"")]
    [InlineData("""{ "type": "string", "if": { "const": "ninguno" }, "else": { "x-cites": true } }""", "\"ninguno\"")]
    [InlineData("""{ "type": "string", "if": { "pattern": "[.]" }, "then": { "x-cites": true } }""", "\"libre\"")]
    [InlineData("""{ "type": "object", "dependentSchemas": { "es_cita": { "properties": { "v": { "type": "string", "x-cites": true } } } } }""", """{ "v": "libre" }""")]
    [InlineData("""{ "type": "object", "anyOf": [{ "properties": { "v": { "type": "string", "x-cites": true } } }, { "properties": { "v": { "const": "ninguno" } } }] }""", """{ "v": "ninguno" }""")]
    [InlineData("""{ "type": "object", "propertyNames": { "anyOf": [{ "type": "string", "x-cites": true }, { "const": "ninguno" }] } }""", """{ "ninguno": 1 }""")]
    [InlineData("""{ "type": "object", "patternProperties": { "^(v|w)\\d?$": { "anyOf": [{ "type": "string", "x-cites": true }, { "const": "a/b~c" }] } } }""", """{ "v1": "a/b~c" }""")]
    public void Check_CitationMarkOfABranchThatTheValueDoesNotNeed_IsNotApplied(string field, string value)
    {
        Assert.Empty(Texts(CheckField(field, value)));
    }

    // TD-109: the boundary. The branch holds and nothing else accepts the value.
    [Theory]
    [InlineData("""{ "anyOf": [{ "type": "string", "x-cites": true }, { "const": "ninguno" }] }""", "\"x.y\"", "k")]
    [InlineData("""{ "type": "string", "if": { "const": "ninguno" }, "else": { "x-cites": true } }""", "\"x.y\"", "k")]
    [InlineData("""{ "type": "string", "if": { "pattern": "[.]" }, "then": { "x-cites": true } }""", "\"x.y\"", "k")]
    [InlineData("""{ "type": "object", "dependentSchemas": { "es_cita": { "properties": { "v": { "type": "string", "x-cites": true } } } } }""", """{ "es_cita": 1, "v": "x.y" }""", "k.v")]
    // A valid branch that says nothing about the member does not excuse it.
    [InlineData("""{ "type": "object", "anyOf": [{ "properties": { "v": { "type": "string", "x-cites": true } } }, { "required": ["v"] }] }""", """{ "v": "x.y" }""", "k.v")]
    [InlineData("""{ "type": "object", "patternProperties": { "^(v|w)\\d?$": { "anyOf": [{ "type": "string", "x-cites": true }, { "const": "a/b~c" }] } } }""", """{ "v1": "x.y" }""", "k.v1")]
    // A branch that cannot be judged keeps its mark.
    [InlineData("""{ "anyOf": [{ "$ref": "#/$defs/ausente", "type": "string", "x-cites": true }, { "const": "x.y" }] }""", "\"x.y\"", "k")]
    public void Check_CitationMarkOfABranchThatTheValueNeeds_IsApplied(string field, string value, string key)
    {
        var report = CheckField(field, value);

        Assert.Equal([$"a.jsonc:1 [{key}] the cited key 'x.y' does not exist"], Texts(report));
    }

    // A boolean subschema describes its member or element as much as an object does.
    [Theory]
    [InlineData("""{ "type": "object", "properties": { "nota": true }, "additionalProperties": { "type": "string", "x-cites": true } }""", """{ "nota": "libre" }""")]
    [InlineData("""{ "type": "object", "patternProperties": { "^n": true }, "additionalProperties": { "type": "string", "x-cites": true } }""", """{ "nota": "libre" }""")]
    [InlineData("""{ "type": "array", "prefixItems": [true, { "type": "string", "x-cites": true }] }""", """["libre"]""")]
    public void Check_TextDescribedByABooleanSubschema_TakesNoMarkFromElsewhere(string field, string value)
    {
        Assert.Empty(Texts(CheckField(field, value)));
    }

    [Fact]
    public void Check_ElementAfterABooleanPrefixItem_KeepsItsOwnMark()
    {
        var report = CheckField("""{ "type": "array", "prefixItems": [true, { "type": "string", "x-cites": true }] }""", """["libre", "x.y"]""");

        Assert.Equal(["a.jsonc:1 [k.1] the cited key 'x.y' does not exist"], Texts(report));
    }

    // TD-109: the branch is judged with the references of its own file, whatever "$id" the file takes.
    [Theory]
    [InlineData("")]
    [InlineData("\"$id\": \"https://example.invalid/a.schema.json\", ")]
    public void Check_BranchThatRefersWithinItsFile_IsJudged(string id)
    {
        var schema = Read("a.schema.json", $$"""
            { {{id}} "x-owner": "a", "properties": { "k": { "anyOf": [ { "$ref": "#/$defs/cita" }, { "$ref": "#/$defs/nada" } ] } },
              "$defs": { "cita": { "type": "string", "x-cites": true }, "nada": { "const": "ninguno" } } }
            """);

        Assert.Empty(Texts(Check([schema], Data("a.jsonc", "{ \"k\": \"ninguno\" }", schema))));
        Assert.Single(Texts(Check([schema], Data("b.jsonc", "{ \"k\": \"x.y\" }", schema))));
    }

    // A branch that refers only to itself cannot be judged: it must neither hang nor drop the other marks.
    [Fact]
    public void Check_BranchThatOnlyRefersToItself_DoesNotHang()
    {
        var schema = Read("a.schema.json", """
            { "x-owner": "a", "properties": { "k": { "anyOf": [ { "$ref": "#/$defs/ciclo" }, { "type": "string", "x-cites": true } ] } },
              "$defs": { "ciclo": { "$ref": "#/$defs/ciclo" } } }
            """);

        Assert.Single(Texts(Check([schema], Data("a.jsonc", "{ \"k\": \"x.y\" }", schema))));
    }

    private static ConventionReport CheckField(string field, string value)
    {
        var schema = Read("a.schema.json", $$"""{ "x-owner": "a", "properties": { "k": {{field}} } }""");
        return Check([schema], Data("a.jsonc", $$"""{ "k": {{value}} }""", schema));
    }

    private static ConventionReport CheckWork(string member)
    {
        var work = Read("trabajo.schema.json", WorkSchema);
        var data = Data("oficios.jsonc", $"{{ \"$schema\": \"trabajo.schema.json\", \"schema_version\": 1,\n {member} }}", work);
        return Check([work, Read("necesidades.schema.json", NeedsSchema)], data);
    }

    private static ConventionReport Check(IReadOnlyList<ContentFile> schemas, params DataFile[] data) =>
        ParameterOwnership.Check(schemas, data);

    private static ContentFile Read(string file, string text)
    {
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        return new ContentFile(file, document!);
    }

    private static DataFile Data(string file, string text, ContentFile schema) => new(Read(file, text), schema);

    private static IEnumerable<string> Texts(ConventionReport report) =>
        report.Errors.Select(error => error.ToString() ?? string.Empty);
}
