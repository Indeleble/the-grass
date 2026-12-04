using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class SchemaConventionsTests
{
    private const string NoClass = "falta «x-clase» («natural» o «mundo») en un campo numérico";

    private const string FourViolations = """
        {
          "x-duena": "necesidades",
          "properties": {
            "consumo_m3_dia": { "type": "number", "x-flujo": true },
            "limite_lena_m3": { "type": "integer", "x-clase": "mundo" },
            "lena_inicial_m3_mundo": { "type": "integer", "x-clase": "natural" },
            "reserva_mundo_m3": { "type": "integer", "x-clase": "mundo" }
          }
        }
        """;

    private const string Correct = """
        {
          "x-duena": "necesidades",
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "jornada_max_h": { "type": "integer", "x-clase": "natural" },
            // «mundo» inside a name is only a suffix when it closes it
            "paso_mundo_s": { "type": "integer", "x-clase": "natural" },
            "limite_lena_m3_mundo": { "type": "number", "x-clase": "mundo" },
            "plantas_max_mundo": { "$ref": "#/$defs/recuento" },
            "nombre": { "type": "string" },
            "activo": { "type": "boolean" },
            "unidad": { "enum": ["kg", "l"] },
            "recursos": { "type": "array", "items": { "$ref": "#/$defs/recurso" } }
          },
          "$defs": {
            "recuento": { "type": "integer", "x-clase": "mundo" },
            // A recursive definition must not hang the check
            "recurso": {
              "type": "object",
              "properties": {
                "masa_g": { "type": "integer", "x-clase": "natural" },
                "partes": { "type": "array", "items": { "$ref": "#/$defs/recurso" } },
                "arbol": { "$ref": "#/$defs/arbol" }
              }
            },
            "arbol": { "type": "array", "items": { "$ref": "#/$defs/arbol" } }
          },
          "if": { "properties": { "jornada_max_h": { "const": 8 } } },
          "then": { "properties": { "nombre": { "minLength": 1 } } }
        }
        """;

    // CA-RC005-1
    [Fact]
    public void Check_FourViolations_NamesTheFourWithFileLineAndKey()
    {
        var report = Check(Schema("a.schema.json", FourViolations));

        Assert.False(report.Passed);
        Assert.Equal(
            [
                $"a.schema.json:4 [consumo_m3_dia] {NoClass}",
                "a.schema.json:6 [lena_inicial_m3_mundo] el nombre acaba en «_mundo» pero «x-clase» es «natural»",
                "a.schema.json:5 [limite_lena_m3] «x-clase» es «mundo»: el nombre debe acabar en «_mundo»",
                "a.schema.json:7 [reserva_mundo_m3] «_mundo» va al final, tras la unidad",
            ],
            Texts(report));
    }

    // CA-RC005-1: every way a schema can declare a number.
    [Theory]
    [InlineData("\"n_s\": { \"type\": \"integer\" }")]
    [InlineData("\"n_s\": { \"type\": [\"null\", \"number\"] }")]
    [InlineData("\"n_s\": { \"const\": 3 }")]
    [InlineData("\"n_s\": { \"enum\": [\"nada\", 2] }")]
    [InlineData("\"n_s\": { \"anyOf\": [{ \"type\": \"null\" }, { \"type\": \"integer\" }] }")]
    [InlineData("\"n_s\": { \"type\": \"array\", \"items\": { \"type\": \"integer\" } }")]
    [InlineData("\"n_s\": { \"type\": \"array\", \"prefixItems\": [{ \"type\": \"integer\" }] }")]
    [InlineData("\"n_s\": { \"type\": \"object\", \"additionalProperties\": { \"type\": \"integer\" } }")]
    [InlineData("\"n_s\": { \"type\": \"object\", \"patternProperties\": { \"^a\": { \"type\": \"integer\" } } }")]
    public void Check_NumericFieldWithoutClass_IsReported(string field)
    {
        var report = Check(Schema("a.schema.json", $"{{ \"properties\": {{ {field} }} }}"));

        Assert.Equal([$"a.schema.json:1 [n_s] {NoClass}"], Texts(report));
    }

    [Theory]
    [InlineData("{ \"properties\": { \"a\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } }", "a.n_s")]
    [InlineData("{ \"properties\": { \"a\": { \"items\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } } }", "a.n_s")]
    [InlineData("{ \"$defs\": { \"d\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } }", "$defs.d.n_s")]
    [InlineData("{ \"allOf\": [{ \"properties\": { \"n_s\": { \"type\": \"integer\" } } }] }", "n_s")]
    [InlineData("{ \"else\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } }", "n_s")]
    [InlineData("{ \"properties\": { \"n_s\": { \"$ref\": \"#/$defs/d\" } }, \"$defs\": { \"d\": { \"type\": \"integer\" } } }", "n_s")]
    public void Check_NestedNumericField_IsNamedByItsPath(string schema, string key)
    {
        var report = Check(Schema("a.schema.json", schema));

        Assert.Equal([$"a.schema.json:1 [{key}] {NoClass}"], Texts(report));
    }

    [Fact]
    public void Check_UnknownClass_IsReported()
    {
        var report = Check(Schema("a.schema.json", "{ \"properties\": { \"n_s\": { \"type\": \"integer\", \"x-clase\": \"otra\" } } }"));

        Assert.Equal(["a.schema.json:1 [n_s] «x-clase» debe ser «natural» o «mundo»"], Texts(report));
    }

    // A reference that cannot be followed would let a number go unchecked.
    [Theory]
    [InlineData("otro.schema.json#/$defs/d")]
    [InlineData("#/$defs/ausente")]
    public void Check_ReferenceThatCannotBeFollowed_IsReported(string reference)
    {
        var report = Check(Schema("a.schema.json", $"{{ \"properties\": {{ \"n\": {{ \"$ref\": \"{reference}\" }} }} }}"));

        Assert.Equal([$"a.schema.json:1 [n] no se puede seguir «$ref» dentro del esquema ({reference})"], Texts(report));
    }

    // CA-RC005-4
    [Fact]
    public void Check_CorrectSchemas_PassesAndTellsHowManyItWalked()
    {
        var report = Check(Schema("a.schema.json", Correct), Schema("b.schema.json", "{ \"x-duena\": \"trabajo\" }"));

        Assert.Empty(Texts(report));
        Assert.True(report.Passed);
        Assert.Equal(2, report.SchemasChecked);
    }

    // Determinism: stable order by file and key, whatever the order of the input.
    [Fact]
    public void Check_SeveralFilesInAnyOrder_OrdersErrorsByFileAndKey()
    {
        const string TwoFields = "{ \"properties\": {\n \"z_s\": { \"type\": \"integer\" },\n \"b_s\": { \"type\": \"integer\" } } }";

        var report = Check(Schema("b.schema.json", TwoFields), Schema("a.schema.json", TwoFields));

        Assert.Equal(
            ["a.schema.json:b_s", "a.schema.json:z_s", "b.schema.json:b_s", "b.schema.json:z_s"],
            report.Errors.Select(error => $"{error.File}:{error.Key}"));
    }

    private static ConventionReport Check(params ContentFile[] schemas) => SchemaConventions.Check(schemas);

    private static ContentFile Schema(string file, string text)
    {
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        return new ContentFile(file, document!);
    }

    private static IEnumerable<string> Texts(ConventionReport report) =>
        report.Errors.Select(error => error.ToString() ?? string.Empty);
}
