using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class SchemaValidatorTests
{
    private const string SchemaFile = "a.schema.json";

    // CA-RC004-1
    [Fact]
    public void Validate_FileWithTenErrors_ReportsAllOfThemWithFileLineKeyAndReason()
    {
        var errors = Validate(SchemaFixtures.Schema, SchemaFixtures.TenErrors);

        Assert.Equal(SchemaFixtures.TenErrorsExpected, errors.Select(WithoutTechnicalText));
    }

    // CA-RC004-2
    [Theory]
    [InlineData("{ \"type\": \"object\", \"required\": [\"masa_g\"] }", "{}", "falta la clave obligatoria", "masa_g")]
    [InlineData("{ \"properties\": { \"a\": { \"type\": \"string\" } } }", "{ \"a\": 1 }", "tipo no válido", "\"string\"")]
    [InlineData("{ \"properties\": { \"a\": { \"enum\": [\"kg\"] } } }", "{ \"a\": \"l\" }", "valor fuera del conjunto permitido", "enum")]
    [InlineData("{ \"properties\": { \"a\": { \"minimum\": 3 } } }", "{ \"a\": 2 }", "valor menor que el mínimo", "at least 3")]
    [InlineData("{ \"properties\": { \"$schema\": {}, \"version_esquema\": {} }, \"additionalProperties\": false }", "{ \"a\": 2 }", "clave no permitida", "false schema")]
    [InlineData("{ \"properties\": { \"a\": { \"minLength\": 3 } } }", "{ \"a\": \"x\" }", "no cumple la regla «minLength» del esquema", "3")]
    public void Validate_SchemaKeywordFails_GivesSpanishReasonAndKeepsTechnicalText(
        string schema, string members, string reason, string technicalFragment)
    {
        var error = Assert.Single(Validate(schema, WithHeader(members)));

        Assert.StartsWith($"{reason} (", error.Reason, StringComparison.Ordinal);
        Assert.EndsWith(")", error.Reason, StringComparison.Ordinal);
        Assert.Contains(technicalFragment, error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_SeveralRequiredKeysAbsent_GivesOneErrorForEach()
    {
        var errors = Validate("{ \"required\": [\"b\", \"a\"] }", WithHeader("{}"));

        Assert.Equal(["a", "b"], errors.Select(error => error.Key));
    }

    [Fact]
    public void Validate_TwoKeywordsFailOnOneValue_ReportsBoth()
    {
        var errors = Validate("{ \"properties\": { \"a\": { \"type\": \"integer\", \"minimum\": 1 } } }", WithHeader("{ \"a\": 0.5 }"));

        Assert.Equal(["tipo no válido", "valor menor que el mínimo"], errors.Select(ReasonWithoutTechnicalText));
    }

    // Branches that do not apply are not errors of the file (SP-5, first pass).
    [Theory]
    [InlineData("{ \"if\": { \"required\": [\"x\"] }, \"else\": { \"required\": [\"b\"] } }", "b")]
    [InlineData("{ \"required\": [\"b\"], \"properties\": { \"a\": { \"anyOf\": [{ \"type\": \"string\" }, { \"type\": \"integer\" }] } } }", "b")]
    [InlineData("{ \"required\": [\"b\"], \"anyOf\": [{ \"required\": [\"x\"] }, { \"required\": [\"a\"] }] }", "b")]
    [InlineData("{ \"required\": [\"b\"], \"oneOf\": [{ \"required\": [\"x\"] }, { \"required\": [\"a\"] }] }", "b")]
    public void Validate_BranchThatDoesNotApply_IsNotReported(string schema, string onlyKey)
    {
        var error = Assert.Single(Validate(schema, WithHeader("{ \"a\": 1 }")));

        Assert.Equal(onlyKey, error.Key);
    }

    [Fact]
    public void Validate_FailureWithoutATextOfTheLibrary_IsStillReported()
    {
        var error = Assert.Single(Validate("{ \"properties\": { \"a\": { \"not\": { \"type\": \"integer\" } } } }", WithHeader("{ \"a\": 1 }")));

        Assert.Equal("a", error.Key);
        Assert.Equal("no cumple el esquema (/properties/a)", error.Reason);
    }

    [Fact]
    public void Validate_KeysThatNeedEscaping_AreLocated()
    {
        var errors = Validate(
            "{ \"properties\": { \"$schema\": {}, \"version_esquema\": {} }, \"additionalProperties\": false }",
            WithHeader("{\n\"a/b~c\": 1,\n\"ñandú %\": 2 }"));

        Assert.Equal(["a/b~c", "ñandú %"], errors.Select(error => error.Key));
        Assert.Equal([2, 3], errors.Select(error => error.Line!.Value));
    }

    // CA-RC004-3: required of every file, whatever its schema says.
    [Theory]
    [InlineData("{\n \"version_esquema\": 1 }", "recursos.jsonc:1 [$schema] falta «$schema»")]
    [InlineData("{\n \"$schema\": 3, \"version_esquema\": 1 }", "recursos.jsonc:2 [$schema] «$schema» debe ser un texto no vacío")]
    [InlineData("{\n \"$schema\": \"\", \"version_esquema\": 1 }", "recursos.jsonc:2 [$schema] «$schema» debe ser un texto no vacío")]
    [InlineData("{\n \"$schema\": \"s\" }", "recursos.jsonc:1 [version_esquema] falta «version_esquema», un número entero")]
    [InlineData("{ \"$schema\": \"s\",\n \"version_esquema\": \"1\" }", "recursos.jsonc:2 [version_esquema] «version_esquema» debe ser un número entero")]
    [InlineData("{ \"$schema\": \"s\",\n \"version_esquema\": 1.5 }", "recursos.jsonc:2 [version_esquema] «version_esquema» debe ser un número entero")]
    [InlineData("{ \"$schema\": \"s\",\n \"version_esquema\": 1.0 }", "recursos.jsonc:2 [version_esquema] «version_esquema» debe ser un número entero")]
    [InlineData("{ \"$schema\": \"s\",\n \"version_esquema\": null }", "recursos.jsonc:2 [version_esquema] «version_esquema» debe ser un número entero")]
    [InlineData("\n[]", "recursos.jsonc:2 [$] el archivo debe ser un objeto con «$schema» y «version_esquema»")]
    [InlineData("null", "recursos.jsonc:1 [$] el archivo debe ser un objeto con «$schema» y «version_esquema»")]
    public void Validate_HeaderMissingOrWrong_IsAnError(string text, string expected)
    {
        var error = Assert.Single(Validate("{}", text));

        Assert.Equal(expected, error.ToString());
    }

    [Fact]
    public void Validate_HeaderAlsoRejectedByTheSchema_ReportsEachKeyOnce()
    {
        var errors = Validate(SchemaFixtures.Schema, "{ \"version_esquema\": \"1\", \"recursos\": [] }");

        Assert.Equal(["$schema", "version_esquema"], errors.Select(error => error.Key));
    }

    // CA-RC004-4
    [Fact]
    public void Validate_ValidFile_HasNoErrors()
    {
        Assert.Empty(Validate(SchemaFixtures.Schema, SchemaFixtures.Valid));
    }

    // Determinism: line first, then key, whatever the order of the schema.
    [Fact]
    public void Validate_Errors_ComeOrderedByLineAndThenKey()
    {
        const string Schema = "{ \"properties\": { \"z\": { \"type\": \"string\" }, \"b\": { \"type\": \"string\" }, \"a\": { \"type\": \"string\" } } }";

        var errors = Validate(Schema, WithHeader("{\n\"z\": 1,\n\"b\": 1, \"a\": 1 }"));

        Assert.Equal(["2 z", "3 a", "3 b"], errors.Select(error => $"{error.Line} {error.Key}"));
    }

    // CA-RC019-5: whether or not the data walks through the broken pattern.
    [Theory]
    [InlineData("{ \"k\": { \"ab\": 1 } }")]
    [InlineData("{}")]
    public void Validate_InvalidPatternInPatternProperties_GivesAnErrorOfTheSchemaInsteadOfThrowing(string members)
    {
        const string Schema = "{ \"properties\": { \"k\": { \"patternProperties\": {\n \"(\": {} } } } }";

        var error = Assert.Single(Validate(Schema, WithHeader(members), SchemaFile));

        Assert.Equal("a.schema.json:2 [k] expresión no válida en «patternProperties» («(»)", error.ToString());
    }

    // CA-RC019-5: in places the walk of the schema does not enter, the validator is the one that finds it.
    [Theory]
    [InlineData("{ \"not\": { \"patternProperties\": { \"(\": {} } } }")]
    [InlineData("{ \"if\": { \"patternProperties\": { \"(\": {} } } }")]
    [InlineData("{ \"properties\": { \"a\": { \"pattern\": \"(\" } } }")]
    public void Validate_InvalidExpressionElsewhereInTheSchema_GivesAnErrorOfTheSchemaInsteadOfThrowing(string schema)
    {
        var error = Assert.Single(Validate(schema, WithHeader("{ \"a\": \"x\" }"), SchemaFile));

        Assert.Equal((SchemaFile, "$"), (error.File, error.Key));
        Assert.StartsWith("expresión no válida en el esquema (", error.Reason, StringComparison.Ordinal);
    }

    // Without the name of the schema file, the file says which one it follows.
    [Fact]
    public void Validate_InvalidPatternOfAnUnnamedSchema_NamesItAsTheFileRefersToIt()
    {
        var error = Assert.Single(Validate("{ \"patternProperties\": { \"(\": {} } }", WithHeader("{}")));

        Assert.Equal("s", error.File);
    }

    private static IReadOnlyList<ContentError> Validate(string schema, string text, string? schemaFile = null)
    {
        Assert.True(JsoncReader.TryRead(SchemaFixtures.File, text, out var document, out var error), error?.ToString());
        return new SchemaValidator(schema, schemaFile).Validate(SchemaFixtures.File, document);
    }

    /// <summary>Adds the mandatory header on the first line of an object.</summary>
    private static string WithHeader(string members)
    {
        var rest = members[1..];
        var separator = rest.Trim() == "}" ? string.Empty : ",";
        return $"{{ \"$schema\": \"s\", \"version_esquema\": 1{separator}{rest}";
    }

    private static string ReasonWithoutTechnicalText(ContentError error) =>
        error.Reason[..error.Reason.IndexOf(" (", StringComparison.Ordinal)];

    private static string WithoutTechnicalText(ContentError error) =>
        (error with { Reason = ReasonWithoutTechnicalText(error) }).ToString();
}
