using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class ParameterOwnershipTests
{
    private const string NeedsSchema = """
        {
          "x-owner": "needs",
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "workday_max_h": { "type": "integer", "x-class": "natural" }
          }
        }
        """;

    // Quoted keys only: the in-memory example of the story, not a schema of the game.
    private const string WorkSchema = """
        {
          "x-owner": "work",
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "workday_ref": { "type": "string", "x-cites": true },
            "trades": { "type": "array", "items": { "$ref": "#/$defs/trade" } }
          },
          "$defs": {
            "key": { "type": "string", "x-cites": true },
            "trade": {
              "type": "object",
              "properties": {
                "id": { "type": "string" },
                "limits": { "type": "array", "items": { "$ref": "#/$defs/key" } },
                "per_shift": { "type": "object", "additionalProperties": { "$ref": "#/$defs/key" } },
                "per_month": { "type": "object", "patternProperties": { "^month_": { "$ref": "#/$defs/key" } } },
                "pair": { "type": "array", "prefixItems": [{ "type": "string" }, { "$ref": "#/$defs/key" }] },
                "optional": { "anyOf": [{ "type": "null" }, { "$ref": "#/$defs/key" }] },
                "note": { "type": "string" }
              }
            }
          }
        }
        """;

    // CA-RC005-2: two schemas.
    [Fact]
    public void Check_SameKeyInTwoSchemas_NamesTheKeyAndBothPlaces()
    {
        var other = Read("work.schema.json", "{\n \"x-owner\": \"work\",\n \"properties\": {\n \"workday_max_h\": {} } }");

        var report = Check([other, Read("needs.schema.json", NeedsSchema)]);

        Assert.Equal(
            ["work.schema.json:4 [workday_max_h] repeated parameter: already in needs.schema.json:6"],
            Texts(report));
    }

    // CA-RC005-2: two data files.
    [Fact]
    public void Check_SameKeyInTwoDataFiles_NamesTheKeyAndBothPlaces()
    {
        var needs = Read("needs.schema.json", NeedsSchema);
        var first = Data("a.jsonc", "{\n \"$schema\": \"n\", \"schema_version\": 1,\n \"workday_max_h\": 10 }", needs);
        var second = Data("b.jsonc", "{\n \"$schema\": \"n\", \"schema_version\": 1,\n\n \"workday_max_h\": 10 }", needs);

        var report = Check([needs], second, first);

        Assert.Equal(["b.jsonc:4 [workday_max_h] repeated parameter: already in a.jsonc:3"], Texts(report));
    }

    // The entries of a table have fields, not parameters.
    [Fact]
    public void Check_SameFieldInsideEntriesOfTwoSchemas_Passes()
    {
        const string Table = "{{ \"x-owner\": \"{0}\", \"properties\": {{ \"{0}\": {{ \"items\": {{ \"properties\": {{ \"id\": {{}} }} }} }} }} }}";
        var report = Check(
        [
            Read("a.schema.json", string.Format(System.Globalization.CultureInfo.InvariantCulture, Table, "resources")),
            Read("b.schema.json", string.Format(System.Globalization.CultureInfo.InvariantCulture, Table, "trades")),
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
    [InlineData("\"workday_ref\": \"needs.workday_max_h\"")]
    [InlineData("\"trades\": [{ \"id\": \"woodcutter\", \"limits\": [\"needs.workday_max_h\"], \"note\": \"needs.absent\" }]")]
    public void Check_CitationOfAnExistingKey_Passes(string member)
    {
        Assert.Empty(Texts(CheckWork(member)));
    }

    // CA-RC005-3: it does not.
    [Theory]
    [InlineData("\"workday_ref\": \"needs.workday_min_h\"", "workday_ref", "needs.workday_min_h")]
    [InlineData("\"workday_ref\": \"work.workday_max_h\"", "workday_ref", "work.workday_max_h")]
    [InlineData("\"workday_ref\": \"workday_max_h\"", "workday_ref", "workday_max_h")]
    [InlineData("\"workday_ref\": \"needs.schema_version\"", "workday_ref", "needs.schema_version")]
    [InlineData("\"trades\": [{ \"id\": \"woodcutter\", \"limits\": [\"x.y\"] }]", "trades.woodcutter.limits.0", "x.y")]
    [InlineData("\"trades\": [{ \"per_shift\": { \"night\": \"x.y\" } }]", "trades.0.per_shift.night", "x.y")]
    [InlineData("\"trades\": [{ \"per_month\": { \"month_1\": \"x.y\", \"other\": \"x.z\" } }]", "trades.0.per_month.month_1", "x.y")]
    [InlineData("\"trades\": [{ \"pair\": [\"x.z\", \"x.y\"] }]", "trades.0.pair.1", "x.y")]
    [InlineData("\"trades\": [{ \"optional\": \"x.y\" }]", "trades.0.optional", "x.y")]
    public void Check_CitationOfAnAbsentKey_FailsNamingFileAndKey(string member, string field, string cited)
    {
        var report = CheckWork(member);

        Assert.Equal([$"trades.jsonc:2 [{field}] the cited key '{cited}' does not exist"], Texts(report));
    }

    // CA-RC005-4
    [Fact]
    public void Check_CorrectSet_PassesAndTellsHowManySchemasItWalked()
    {
        var report = CheckWork("\"workday_ref\": \"needs.workday_max_h\"");

        Assert.True(report.Passed);
        Assert.Equal(2, report.SchemasChecked);
    }

    // Determinism: stable order by file and key, whatever the order of the input.
    [Fact]
    public void Check_SeveralErrorsInAnyOrder_OrdersThemByFileAndKey()
    {
        var work = Read("work.schema.json", WorkSchema);
        var late = Data("z.jsonc", "{ \"workday_ref\": \"x.y\" }", work);
        var early = Data("a.jsonc", "{ \"trades\": [{ \"optional\": \"x.y\", \"limits\": [\"x.y\"] }] }", work);

        var report = Check([Read("b.schema.json", "{}"), work, Read("a.schema.json", "{}")], late, early);

        Assert.Equal(
            ["a.jsonc:trades.0.limits.0", "a.jsonc:trades.0.optional", "a.schema.json:x-owner", "b.schema.json:x-owner", "z.jsonc:workday_ref"],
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
    [InlineData("""{ "type": "array", "prefixItems": [{ "type": "string" }], "unevaluatedItems": { "type": "string", "x-cites": true } }""", """["free", "x.y"]""", "k.1")]
    [InlineData("""{ "type": "object", "properties": { "note": {} }, "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "note": "free", "a": "x.y" }""", "k.a")]
    [InlineData("""{ "type": "object", "propertyNames": { "type": "string", "x-cites": true } }""", """{ "x.y": 1 }""", "k.x.y")]
    public void Check_CitationInsideAListOrAMap_IsVerified(string field, string value, string key)
    {
        var report = CheckField(field, value);

        Assert.Equal([$"a.jsonc:1 [{key}] the cited key 'x.y' does not exist"], Texts(report));
    }

    // TD-108: the boundary. What the schema evaluates elsewhere, or does not match "contains", is no citation.
    [Theory]
    [InlineData("""{ "type": "array", "contains": { "type": "string", "pattern": "^a[.]", "x-cites": true } }""", """["a.k", "free"]""")]
    [InlineData("""{ "type": "array", "items": { "type": "string" }, "unevaluatedItems": { "type": "string", "x-cites": true } }""", """["free"]""")]
    [InlineData("""{ "type": "array", "contains": { "const": "free" }, "unevaluatedItems": { "type": "string", "x-cites": true } }""", """["free", "a.k"]""")]
    [InlineData("""{ "type": "object", "allOf": [{ "properties": { "note": {} } }], "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "note": "free" }""")]
    [InlineData("""{ "type": "object", "if": { "properties": { "note": {} } }, "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "note": "free" }""")]
    [InlineData("""{ "type": "object", "allOf": [{ "unevaluatedProperties": {} }], "unevaluatedProperties": { "type": "string", "x-cites": true } }""", """{ "note": "free" }""")]
    public void Check_TextThatNoCitationMarkReaches_Passes(string field, string value)
    {
        Assert.Empty(Texts(CheckField(field, value)));
    }

    // TD-109
    [Theory]
    [InlineData("""{ "anyOf": [{ "type": "string", "x-cites": true }, { "const": "none" }] }""", "\"none\"")]
    [InlineData("""{ "oneOf": [{ "type": "string", "pattern": "[.]", "x-cites": true }, { "type": "string", "pattern": "^[a-z]+$" }] }""", "\"free\"")]
    [InlineData("""{ "type": "string", "if": { "const": "none" }, "else": { "x-cites": true } }""", "\"none\"")]
    [InlineData("""{ "type": "string", "if": { "pattern": "[.]" }, "then": { "x-cites": true } }""", "\"free\"")]
    [InlineData("""{ "type": "object", "dependentSchemas": { "es_cite": { "properties": { "v": { "type": "string", "x-cites": true } } } } }""", """{ "v": "free" }""")]
    [InlineData("""{ "type": "object", "anyOf": [{ "properties": { "v": { "type": "string", "x-cites": true } } }, { "properties": { "v": { "const": "none" } } }] }""", """{ "v": "none" }""")]
    [InlineData("""{ "type": "object", "propertyNames": { "anyOf": [{ "type": "string", "x-cites": true }, { "const": "none" }] } }""", """{ "none": 1 }""")]
    [InlineData("""{ "type": "object", "patternProperties": { "^(v|w)\\d?$": { "anyOf": [{ "type": "string", "x-cites": true }, { "const": "a/b~c" }] } } }""", """{ "v1": "a/b~c" }""")]
    public void Check_CitationMarkOfABranchThatTheValueDoesNotNeed_IsNotApplied(string field, string value)
    {
        Assert.Empty(Texts(CheckField(field, value)));
    }

    // TD-109: the boundary. The branch holds and nothing else accepts the value.
    [Theory]
    [InlineData("""{ "anyOf": [{ "type": "string", "x-cites": true }, { "const": "none" }] }""", "\"x.y\"", "k")]
    [InlineData("""{ "type": "string", "if": { "const": "none" }, "else": { "x-cites": true } }""", "\"x.y\"", "k")]
    [InlineData("""{ "type": "string", "if": { "pattern": "[.]" }, "then": { "x-cites": true } }""", "\"x.y\"", "k")]
    [InlineData("""{ "type": "object", "dependentSchemas": { "es_cite": { "properties": { "v": { "type": "string", "x-cites": true } } } } }""", """{ "es_cite": 1, "v": "x.y" }""", "k.v")]
    // A valid branch that says nothing about the member does not excuse it.
    [InlineData("""{ "type": "object", "anyOf": [{ "properties": { "v": { "type": "string", "x-cites": true } } }, { "required": ["v"] }] }""", """{ "v": "x.y" }""", "k.v")]
    [InlineData("""{ "type": "object", "patternProperties": { "^(v|w)\\d?$": { "anyOf": [{ "type": "string", "x-cites": true }, { "const": "a/b~c" }] } } }""", """{ "v1": "x.y" }""", "k.v1")]
    // A branch that cannot be judged keeps its mark.
    [InlineData("""{ "anyOf": [{ "$ref": "#/$defs/absent", "type": "string", "x-cites": true }, { "const": "x.y" }] }""", "\"x.y\"", "k")]
    public void Check_CitationMarkOfABranchThatTheValueNeeds_IsApplied(string field, string value, string key)
    {
        var report = CheckField(field, value);

        Assert.Equal([$"a.jsonc:1 [{key}] the cited key 'x.y' does not exist"], Texts(report));
    }

    // A boolean subschema describes its member or element as much as an object does.
    [Theory]
    [InlineData("""{ "type": "object", "properties": { "note": true }, "additionalProperties": { "type": "string", "x-cites": true } }""", """{ "note": "free" }""")]
    [InlineData("""{ "type": "object", "patternProperties": { "^n": true }, "additionalProperties": { "type": "string", "x-cites": true } }""", """{ "note": "free" }""")]
    [InlineData("""{ "type": "array", "prefixItems": [true, { "type": "string", "x-cites": true }] }""", """["free"]""")]
    public void Check_TextDescribedByABooleanSubschema_TakesNoMarkFromElsewhere(string field, string value)
    {
        Assert.Empty(Texts(CheckField(field, value)));
    }

    [Fact]
    public void Check_ElementAfterABooleanPrefixItem_KeepsItsOwnMark()
    {
        var report = CheckField("""{ "type": "array", "prefixItems": [true, { "type": "string", "x-cites": true }] }""", """["free", "x.y"]""");

        Assert.Equal(["a.jsonc:1 [k.1] the cited key 'x.y' does not exist"], Texts(report));
    }

    // TD-109: the branch is judged with the references of its own file, whatever "$id" the file takes.
    [Theory]
    [InlineData("")]
    [InlineData("\"$id\": \"https://example.invalid/a.schema.json\", ")]
    public void Check_BranchThatRefersWithinItsFile_IsJudged(string id)
    {
        var schema = Read("a.schema.json", $$"""
            { {{id}} "x-owner": "a", "properties": { "k": { "anyOf": [ { "$ref": "#/$defs/cite" }, { "$ref": "#/$defs/nothing" } ] } },
              "$defs": { "cite": { "type": "string", "x-cites": true }, "nothing": { "const": "none" } } }
            """);

        Assert.Empty(Texts(Check([schema], Data("a.jsonc", "{ \"k\": \"none\" }", schema))));
        Assert.Single(Texts(Check([schema], Data("b.jsonc", "{ \"k\": \"x.y\" }", schema))));
    }

    // A branch that refers only to itself cannot be judged: it must neither hang nor drop the other marks.
    [Fact]
    public void Check_BranchThatOnlyRefersToItself_DoesNotHang()
    {
        var schema = Read("a.schema.json", """
            { "x-owner": "a", "properties": { "k": { "anyOf": [ { "$ref": "#/$defs/cycle" }, { "type": "string", "x-cites": true } ] } },
              "$defs": { "cycle": { "$ref": "#/$defs/cycle" } } }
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
        var work = Read("work.schema.json", WorkSchema);
        var data = Data("trades.jsonc", $"{{ \"$schema\": \"work.schema.json\", \"schema_version\": 1,\n {member} }}", work);
        return Check([work, Read("needs.schema.json", NeedsSchema)], data);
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
