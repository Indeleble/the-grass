using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class ParameterOwnershipTests
{
    private const string NeedsSchema = """
        {
          "x-duena": "necesidades",
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "jornada_max_h": { "type": "integer", "x-clase": "natural" }
          }
        }
        """;

    // Quoted keys only: the in-memory example of the story, not a schema of the game.
    private const string WorkSchema = """
        {
          "x-duena": "trabajo",
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "jornada_ref": { "type": "string", "x-cita": true },
            "oficios": { "type": "array", "items": { "$ref": "#/$defs/oficio" } }
          },
          "$defs": {
            "clave": { "type": "string", "x-cita": true },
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
        var other = Read("trabajo.schema.json", "{\n \"x-duena\": \"trabajo\",\n \"properties\": {\n \"jornada_max_h\": {} } }");

        var report = Check([other, Read("necesidades.schema.json", NeedsSchema)]);

        Assert.Equal(
            ["trabajo.schema.json:4 [jornada_max_h] parámetro repetido: ya está en necesidades.schema.json:6"],
            Texts(report));
    }

    // CA-RC005-2: two data files.
    [Fact]
    public void Check_SameKeyInTwoDataFiles_NamesTheKeyAndBothPlaces()
    {
        var needs = Read("necesidades.schema.json", NeedsSchema);
        var first = Data("a.jsonc", "{\n \"$schema\": \"n\", \"version_esquema\": 1,\n \"jornada_max_h\": 10 }", needs);
        var second = Data("b.jsonc", "{\n \"$schema\": \"n\", \"version_esquema\": 1,\n\n \"jornada_max_h\": 10 }", needs);

        var report = Check([needs], second, first);

        Assert.Equal(["b.jsonc:4 [jornada_max_h] parámetro repetido: ya está en a.jsonc:3"], Texts(report));
    }

    // The entries of a table have fields, not parameters.
    [Fact]
    public void Check_SameFieldInsideEntriesOfTwoSchemas_Passes()
    {
        const string Table = "{{ \"x-duena\": \"{0}\", \"properties\": {{ \"{0}\": {{ \"items\": {{ \"properties\": {{ \"id\": {{}} }} }} }} }} }}";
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
        var schema = Read("a.schema.json", "{ \"x-duena\": \"a\", \"properties\": { \"k\": {} }, \"allOf\": [{ \"properties\": { \"k\": {} } }] }");

        Assert.Empty(Texts(Check([schema])));
    }

    // CA-RC005-2: no owner.
    [Theory]
    [InlineData("{ }")]
    [InlineData("{ \"x-duena\": \"\" }")]
    [InlineData("{ \"x-duena\": 3 }")]
    public void Check_SchemaWithoutOwner_Fails(string schema)
    {
        var report = Check([Read("a.schema.json", schema)]);

        Assert.Equal(["a.schema.json:1 [x-duena] el esquema no declara su sistema dueño"], Texts(report));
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
    [InlineData("\"jornada_ref\": \"necesidades.version_esquema\"", "jornada_ref", "necesidades.version_esquema")]
    [InlineData("\"oficios\": [{ \"id\": \"lenador\", \"limites\": [\"x.y\"] }]", "oficios.lenador.limites.0", "x.y")]
    [InlineData("\"oficios\": [{ \"por_turno\": { \"noche\": \"x.y\" } }]", "oficios.0.por_turno.noche", "x.y")]
    [InlineData("\"oficios\": [{ \"por_mes\": { \"mes_1\": \"x.y\", \"otro\": \"x.z\" } }]", "oficios.0.por_mes.mes_1", "x.y")]
    [InlineData("\"oficios\": [{ \"par\": [\"x.z\", \"x.y\"] }]", "oficios.0.par.1", "x.y")]
    [InlineData("\"oficios\": [{ \"opcional\": \"x.y\" }]", "oficios.0.opcional", "x.y")]
    public void Check_CitationOfAnAbsentKey_FailsNamingFileAndKey(string member, string field, string cited)
    {
        var report = CheckWork(member);

        Assert.Equal([$"oficios.jsonc:2 [{field}] la clave citada «{cited}» no existe"], Texts(report));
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
            ["a.jsonc:oficios.0.limites.0", "a.jsonc:oficios.0.opcional", "a.schema.json:x-duena", "b.schema.json:x-duena", "z.jsonc:jornada_ref"],
            report.Errors.Select(error => $"{error.File}:{error.Key}"));
    }

    // CA-RC019-4
    [Theory]
    [InlineData("\"properties\": { \"k\": { \"type\": \"integer\", \"x-cita\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"type\": \"array\", \"items\": { \"type\": \"string\" }, \"x-cita\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"x-cita\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"type\": [\"string\", \"null\"], \"x-cita\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"anyOf\": [{ \"type\": \"null\" }, { \"type\": \"string\" }], \"x-cita\": true } }", "k")]
    [InlineData("\"properties\": { \"k\": { \"items\": { \"type\": \"object\", \"x-cita\": true } } }", "k")]
    [InlineData("\"$defs\": { \"d\": { \"type\": \"number\", \"x-cita\": true } }", "$defs.d")]
    [InlineData("\"type\": \"object\", \"x-cita\": true", "$")]
    public void Check_CitationMarkOnSomethingThatIsNotText_IsRejected(string members, string key)
    {
        var report = Check([Read("a.schema.json", $"{{ \"x-duena\": \"a\", {members} }}")]);

        Assert.Equal([$"a.schema.json:1 [{key}] «x-cita» solo vale en un campo de tipo «string»"], Texts(report));
    }

    // CA-RC019-4: the boundary. The type may be written in another part that always applies.
    [Theory]
    [InlineData("\"properties\": { \"k\": { \"$ref\": \"#/$defs/d\", \"x-cita\": true } }, \"$defs\": { \"d\": { \"type\": \"string\" } }")]
    [InlineData("\"properties\": { \"k\": { \"type\": \"string\" } }, \"then\": { \"properties\": { \"k\": { \"x-cita\": true } } }")]
    [InlineData("\"properties\": { \"k\": { \"type\": \"integer\", \"x-cita\": false } }")]
    public void Check_CitationMarkOnText_Passes(string members)
    {
        Assert.Empty(Texts(Check([Read("a.schema.json", $"{{ \"x-duena\": \"a\", {members} }}")])));
    }

    // A mark written as anything but true or false would be ignored in silence.
    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    public void Check_CitationMarkThatIsNotBoolean_IsReported(string mark)
    {
        var report = Check([Read("a.schema.json", $"{{ \"x-duena\": \"a\", \"properties\": {{ \"k\": {{ \"type\": \"string\", \"x-cita\": {mark} }} }} }}")]);

        Assert.Equal(["a.schema.json:1 [k] «x-cita» debe ser true o false"], Texts(report));
    }

    // CA-RC019-5: the data walks through the broken pattern, which is where it used to throw.
    [Fact]
    public void Check_InvalidPatternInPatternProperties_GivesAnErrorInsteadOfThrowing()
    {
        var schema = Read("a.schema.json", "{ \"x-duena\": \"a\", \"properties\": { \"k\": { \"patternProperties\": {\n \"(\": {},\n \"^a\": { \"type\": \"string\", \"x-cita\": true } } } } }");

        var report = Check([schema], Data("a.jsonc", "{ \"k\": { \"ab\": \"x.y\" } }", schema));

        Assert.Equal(
            [
                "a.jsonc:1 [k.ab] la clave citada «x.y» no existe",
                "a.schema.json:2 [k] expresión no válida en «patternProperties» («(»)",
            ],
            Texts(report));
    }

    // CA-RC019-5: also where no data walks.
    [Fact]
    public void Check_InvalidPatternInADefinition_IsReported()
    {
        var report = Check([Read("a.schema.json", "{ \"x-duena\": \"a\", \"$defs\": { \"d\": { \"patternProperties\": { \"[\": {} } } } }")]);

        Assert.Equal(["a.schema.json:1 [$defs.d] expresión no válida en «patternProperties» («[»)"], Texts(report));
    }

    private static ConventionReport CheckWork(string member)
    {
        var work = Read("trabajo.schema.json", WorkSchema);
        var data = Data("oficios.jsonc", $"{{ \"$schema\": \"trabajo.schema.json\", \"version_esquema\": 1,\n {member} }}", work);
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
