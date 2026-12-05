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
            "jornada_max_h": { "type": "integer", "x-clase": "natural", "x-flujo": false },
            // «mundo» inside a name is only a suffix when it closes it
            "paso_mundo_s": { "type": "integer", "x-clase": "natural", "x-flujo": false },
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
    // CA-RC019-3
    [InlineData("\"n_s\": { \"dependentSchemas\": { \"a\": { \"type\": \"integer\" } } }")]
    [InlineData("\"n_s\": { \"type\": \"array\", \"contains\": { \"type\": \"integer\" } }")]
    [InlineData("\"n_s\": { \"type\": \"object\", \"unevaluatedProperties\": { \"type\": \"integer\" } }")]
    [InlineData("\"n_s\": { \"type\": \"object\", \"propertyNames\": { \"const\": 3 } }")]
    [InlineData("\"n_s\": { \"type\": \"array\", \"unevaluatedItems\": { \"type\": \"integer\" } }")]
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
    // CA-RC019-3
    [InlineData("{ \"dependentSchemas\": { \"a\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } }", "n_s")]
    [InlineData("{ \"properties\": { \"a\": { \"contains\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } } }", "a.n_s")]
    [InlineData("{ \"properties\": { \"a\": { \"unevaluatedProperties\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } } }", "a.n_s")]
    [InlineData("{ \"properties\": { \"a\": { \"propertyNames\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } } }", "a.n_s")]
    public void Check_NestedNumericField_IsNamedByItsPath(string schema, string key)
    {
        var report = Check(Schema("a.schema.json", schema));

        Assert.Equal([$"a.schema.json:1 [{key}] {NoClass}"], Texts(report));
    }

    // TD-108: a block outside "$defs" is only reached through "$ref", and what it nests counts too.
    [Theory]
    [InlineData("{ \"properties\": { \"a\": { \"$ref\": \"#/definitions/d\" } }, \"definitions\": { \"d\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } }", "definitions.d.n_s")]
    [InlineData("{ \"properties\": { \"a\": { \"$ref\": \"#/piezas/uno\" } }, \"piezas\": { \"uno\": { \"items\": { \"$ref\": \"#/piezas/dos\" } }, \"dos\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } }", "piezas.dos.n_s")]
    [InlineData("{ \"$defs\": { \"d\": { \"$ref\": \"#/definitions/e\" } }, \"definitions\": { \"e\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } }", "definitions.e.n_s")]
    public void Check_NumberInABlockOutsideDefs_IsReported(string schema, string key)
    {
        var report = Check(Schema("a.schema.json", schema));

        Assert.Equal([$"a.schema.json:1 [{key}] {NoClass}"], Texts(report));
    }

    // TD-108: the boundary. A block reached twice, or from inside itself, is walked once.
    [Fact]
    public void Check_RecursiveBlockOutsideDefs_IsWalkedOnce()
    {
        const string Recursive = "{ \"properties\": { \"a\": { \"$ref\": \"#/definitions/d\" }, \"b\": { \"$ref\": \"#/definitions/d\" } }, "
            + "\"definitions\": { \"d\": { \"properties\": { \"n_s\": { \"type\": \"integer\" }, \"hijo\": { \"$ref\": \"#/definitions/d\" } } } } }";

        var report = Check(Schema("a.schema.json", Recursive));

        Assert.Equal([$"a.schema.json:1 [definitions.d.n_s] {NoClass}"], Texts(report));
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

    // CA-RC019-1: wherever the flow mark and the class are written.
    [Theory]
    [InlineData("{ \"properties\": { \"n_m3_h_mundo\": { \"type\": \"number\", \"x-clase\": \"mundo\", \"x-flujo\": true } } }")]
    [InlineData("{ \"properties\": { \"n_m3_h\": { \"type\": \"number\", \"x-clase\": \"mundo\", \"x-flujo\": true } } }")]
    [InlineData("{ \"properties\": { \"n_m3_h_mundo\": { \"$ref\": \"#/$defs/d\" } }, \"$defs\": { \"d\": { \"type\": \"number\", \"x-clase\": \"mundo\", \"x-flujo\": true } } }")]
    [InlineData("{ \"properties\": { \"n_m3_h_mundo\": { \"type\": \"array\", \"x-clase\": \"mundo\", \"items\": { \"type\": \"number\", \"x-flujo\": true } } } }")]
    [InlineData("{ \"properties\": { \"n_m3_h_mundo\": { \"type\": \"number\", \"x-clase\": \"mundo\" } }, \"then\": { \"properties\": { \"n_m3_h_mundo\": { \"x-flujo\": true } } } }")]
    [InlineData("{ \"properties\": { \"n_m3_h_mundo\": { \"type\": \"number\", \"x-flujo\": true } }, \"allOf\": [{ \"properties\": { \"n_m3_h_mundo\": { \"x-clase\": \"mundo\" } } }] }")]
    public void Check_FlowOfWorldClass_IsReported(string schema)
    {
        var errors = Check(Schema("a.schema.json", schema)).Errors;

        // Mark and class written in two parts that always apply are named at both places.
        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Equal(
            "un flujo («x-flujo») va en unidades naturales: «x-clase» debe ser «natural»", error.Reason));
    }

    // CA-RC019-1: the boundary.
    [Theory]
    [InlineData("\"n_m3_h\": { \"type\": \"number\", \"x-clase\": \"natural\", \"x-flujo\": true }")]
    [InlineData("\"n_m3_mundo\": { \"type\": \"number\", \"x-clase\": \"mundo\", \"x-flujo\": false }")]
    public void Check_NaturalFlowOrWorldAmount_Passes(string field)
    {
        Assert.Empty(Texts(Check(Schema("a.schema.json", $"{{ \"properties\": {{ {field} }} }}"))));
    }

    // A mark written as anything but true or false would be ignored in silence.
    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    public void Check_FlowMarkThatIsNotBoolean_IsReported(string mark)
    {
        var report = Check(Schema("a.schema.json", $"{{ \"properties\": {{ \"n_s\": {{ \"type\": \"integer\", \"x-clase\": \"natural\", \"x-flujo\": {mark} }} }} }}"));

        Assert.Equal(["a.schema.json:1 [n_s] «x-flujo» debe ser true o false"], Texts(report));
    }

    // CA-RC019-6
    [Theory]
    [InlineData("\"allOf\": [{ \"properties\": { \"n_s\": { \"type\": \"integer\", \"minimum\": 1 } } }]")]
    [InlineData("\"anyOf\": [{ \"properties\": { \"n_s\": { \"const\": 1 } } }]")]
    [InlineData("\"oneOf\": [{ \"properties\": { \"n_s\": { \"enum\": [1, 2] } } }]")]
    [InlineData("\"then\": { \"properties\": { \"n_s\": { \"const\": 1 } } }")]
    [InlineData("\"else\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } }")]
    [InlineData("\"dependentSchemas\": { \"a\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } }")]
    [InlineData("\"then\": { \"allOf\": [{ \"properties\": { \"n_s\": { \"type\": \"integer\" } } }] }")]
    [InlineData("\"then\": { \"properties\": { \"o\": { \"properties\": { \"m_s\": { \"const\": 1 } } } } }")]
    [InlineData("\"then\": { \"properties\": { \"l\": { \"items\": { \"properties\": { \"m_s\": { \"const\": 1 } } } } } }")]
    [InlineData("\"then\": { \"properties\": { \"r\": { \"const\": 1 } } }")]
    public void Check_BranchRefiningAClassifiedField_Passes(string branch)
    {
        const string Classified = "{ \"type\": \"integer\", \"x-clase\": \"natural\", \"x-flujo\": false }";
        var properties = $"\"n_s\": {Classified}, \"o\": {{ \"properties\": {{ \"m_s\": {Classified} }} }}, "
            + $"\"l\": {{ \"items\": {{ \"properties\": {{ \"m_s\": {Classified} }} }} }}, \"r\": {{ \"$ref\": \"#/$defs/d\" }}";

        var report = Check(Schema("a.schema.json", $"{{ \"properties\": {{ {properties} }}, \"$defs\": {{ \"d\": {Classified} }}, {branch} }}"));

        Assert.Empty(Texts(report));
    }

    // CA-RC019-6: the class may come from a part that always applies, such as "$ref" or "allOf".
    [Theory]
    [InlineData("{ \"$ref\": \"#/$defs/d\", \"then\": { \"properties\": { \"n_s\": { \"const\": 1 } } }, \"$defs\": { \"d\": { \"properties\": { \"n_s\": { \"type\": \"integer\", \"x-clase\": \"natural\", \"x-flujo\": false } } } } }")]
    [InlineData("{ \"properties\": { \"n_s\": { \"type\": \"integer\" } }, \"allOf\": [{ \"properties\": { \"n_s\": { \"x-clase\": \"natural\", \"x-flujo\": false } } }] }")]
    public void Check_FieldClassifiedByAPartThatAlwaysApplies_Passes(string schema)
    {
        Assert.Empty(Texts(Check(Schema("a.schema.json", schema))));
    }

    // CA-RC019-6: the boundary. What one condition classifies does not cover what applies without it.
    [Theory]
    [InlineData("{ \"then\": { \"properties\": { \"n_s\": { \"type\": \"integer\", \"x-clase\": \"natural\", \"x-flujo\": false } } }, \"else\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } }", "n_s")]
    [InlineData("{ \"properties\": { \"n_s\": { \"type\": \"integer\" } }, \"then\": { \"properties\": { \"n_s\": { \"x-clase\": \"natural\", \"x-flujo\": false } } } }", "n_s")]
    [InlineData("{ \"properties\": { \"n_s\": { \"type\": \"integer\", \"x-clase\": \"natural\", \"x-flujo\": false } }, \"then\": { \"properties\": { \"m_s\": { \"type\": \"integer\" } } } }", "m_s")]
    [InlineData("{ \"properties\": { \"n_s\": { \"type\": \"integer\", \"x-clase\": \"natural\", \"x-flujo\": false } }, \"then\": { \"properties\": { \"o\": { \"properties\": { \"n_s\": { \"type\": \"integer\" } } } } } }", "o.n_s")]
    public void Check_BranchFieldNotClassifiedAround_IsReported(string schema, string key)
    {
        var report = Check(Schema("a.schema.json", schema));

        Assert.Equal([$"a.schema.json:1 [{key}] {NoClass}"], Texts(report));
    }

    // CA-RC019-6: a branch may not change the class.
    [Theory]
    [InlineData("{ \"type\": \"integer\", \"x-clase\": \"mundo\" }")]
    [InlineData("{ \"x-clase\": \"mundo\" }")]
    public void Check_BranchRefiningWithAnotherClass_IsReported(string refinement)
    {
        const string Base = "\"properties\": { \"n_s\": { \"type\": \"integer\", \"x-clase\": \"natural\", \"x-flujo\": false } }";

        var report = Check(Schema("a.schema.json", $"{{ {Base}, \"then\": {{ \"properties\": {{ \"n_s\": {refinement} }} }} }}"));

        Assert.Equal(["a.schema.json:1 [n_s] «x-clase» es «mundo»: el nombre debe acabar en «_mundo»"], Texts(report));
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
