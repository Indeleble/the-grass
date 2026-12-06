using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

/// <summary>"$ref" from one schema file to another of the same content folder (story 028).</summary>
public sealed class SchemaReferenceTests : IDisposable
{
    private const string Mod = "mod_a";
    private const string Resources = "recursos";
    private const string ResourceData = "recursos/recursos.jsonc";
    private const string ResourceSchema = "recursos/recursos.schema.json";
    private const string Time = "tiempo";
    private const string TimeData = "partida/tiempo.jsonc";
    private const string TimeSchema = "partida/tiempo.schema.json";
    private const string Shared = "comun/medidas.schema.json";
    private const string Other = "comun/otras.schema.json";
    private const string ToShared = "../comun/medidas.schema.json";

    // The line numbers matter: tests assert them.
    private const string SharedDefinitions = """
        {
          "$defs": {
            "paso": { "type": "integer", "minimum": 1 }
          }
        }
        """;

    private const string BaseResources = """
        { "$schema": "recursos.schema.json", "version_esquema": 1,
          "recursos": [ { "id": "agua" } ] }
        """;

    private const string ResourceItems = """{ "type": "object", "properties": { "id": { "type": "string" } } }""";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("thegrass-references-");

    public SchemaReferenceTests()
    {
        Write(ResourceData, BaseResources);
        Write(ResourceSchema, TableSchema(ResourceItems));
        Write(Shared, SharedDefinitions);
        WriteTime($$"""{ "$ref": "{{ToShared}}#/$defs/paso" }""", "1");
    }

    public void Dispose() => _root.Delete(recursive: true);

    // CA-RC028-1
    [Fact]
    public void Load_ReferenceToADefinitionOfAnotherFile_AcceptsValidData() =>
        Assert.Contains(Time, Loader().Load().Tables.Keys);

    // CA-RC028-1: the boundary of the definition brought from the other file.
    [Fact]
    public void Load_DataAgainstADefinitionOfAnotherFile_IsAnErrorOfTheData()
    {
        WriteData("0");

        Assert.Equal([$"{TimeData}:2 extra"], Places(Failure()));
    }

    // CA-RC028-1: the whole file, without a pointer.
    [Fact]
    public void Load_ReferenceToAWholeFile_ValidatesTheData()
    {
        Write(Shared, """{ "type": "integer", "minimum": 1 }""");
        WriteTime($$"""{ "$ref": "{{ToShared}}" }""", "0");

        Assert.Equal([$"{TimeData}:2 extra"], Places(Failure()));
    }

    // CA-RC028-1: a local reference of the other file is followed inside that file, and its references
    // to a third one from its own folder. The root has a definition of the same name that must not win.
    [Theory]
    [InlineData("1", false)]
    [InlineData("0", true)]
    public void Load_ReferencesThroughSeveralFiles_AreFollowedFromEachFile(string value, bool fails)
    {
        Write(Shared, """
            { "$defs": {
              "paso": { "allOf": [ { "$ref": "#/$defs/interno" }, { "$ref": "otras.schema.json#/$defs/positivo" } ] },
              "interno": { "type": "integer" } } }
            """);
        Write(Other, """{ "$defs": { "positivo": { "minimum": 1 } } }""");
        WriteTime($$"""{ "$ref": "{{ToShared}}#/$defs/paso" }""", value, """ "interno": { "type": "string" } """);

        if (fails)
        {
            Assert.Equal([$"{TimeData}:2 extra"], Places(Failure()));
        }
        else
        {
            Assert.Contains(Time, Loader().Load().Tables.Keys);
        }
    }

    // CA-RC028-1: a file may name itself; that is no cycle between files.
    [Fact]
    public void Load_ReferenceThatNamesItsOwnFile_IsFollowed()
    {
        WriteTime("""{ "$ref": "tiempo.schema.json#/$defs/paso" }""", "1", """ "paso": { "type": "integer" } """);

        Assert.Contains(Time, Loader().Load().Tables.Keys);
    }

    // CA-RC028-1: the entries of mods are held to the definition too.
    [Theory]
    [InlineData("1", 0)]
    [InlineData("0", 1)]
    public void LoadWithMods_EntryOfATableDescribedInAnotherFile_IsValidatedAgainstIt(string size, int rejected)
    {
        Write(Shared, """
            { "$defs": { "recurso": { "type": "object", "properties": {
              "id": { "type": "string" }, "talla": { "type": "integer", "minimum": 1 } } } } }
            """);
        Write(ResourceSchema, TableSchema($$"""{ "$ref": "{{ToShared}}#/$defs/recurso" }"""));
        WriteTime("""{ "type": "integer" }""", "1");
        var mod = ModThatAdds($$"""{ "id": "mijo", "talla": {{size}} }""");

        var loaded = Loader(mod).LoadWithMods();

        Assert.Equal(rejected, loaded.WithError.Count);
    }

    // CA-RC028-2: guards that already held while no reference between files was followed.
    [Theory]
    [InlineData("ausente.schema.json#/$defs/paso")]
    [InlineData("../comun/medidas.schema.json#/$defs/ausente")]
    [InlineData("../comun/medidas.schema.json#ancla")]
    [InlineData("../comun/MEDIDAS.schema.json#/$defs/paso")]
    [InlineData("..\\\\comun\\\\medidas.schema.json#/$defs/paso")]
    [InlineData("/comun/medidas.schema.json#/$defs/paso")]
    [InlineData("../../fuera.schema.json#/$defs/paso")]
    [InlineData("../../data/comun/medidas.schema.json#/$defs/paso")]
    [InlineData("file:///comun/medidas.schema.json#/$defs/paso")]
    [InlineData("https://example.invalid/paso.schema.json")]
    [InlineData("//example.invalid/paso.schema.json")]
    [InlineData("../comun/a<b.schema.json")]
    public void Load_ReferenceThatCannotBeFollowed_IsAnErrorOfItsSchema(string reference)
    {
        // Next to the content folder: there to be found by whoever leaves it.
        File.WriteAllText(Path.Combine(_root.FullName, "fuera.schema.json"), SharedDefinitions);
        WriteTime($$"""{ "$ref": "{{reference}}" }""", "1");

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((TimeSchema, "extra"), (error.File, error.Key));
        Assert.Equal(
            $"no se puede seguir «$ref» dentro del esquema ({reference.Replace("\\\\", "\\", StringComparison.Ordinal)})",
            error.Reason);
        Assert.NotNull(error.Line);
    }

    // CA-RC028-2: a broken reference written in the other file is an error of that file, used or not.
    [Theory]
    [InlineData("ausente.schema.json")]
    [InlineData("#/$defs/paso_ausente")]
    public void Load_BrokenReferenceInTheOtherFile_IsAnErrorOfThatFile(string reference)
    {
        Write(Shared, $$"""
            { "$defs": {
              "paso": { "type": "integer" },
              "sin_uso": { "$ref": "{{reference}}" } } }
            """);

        var error = Assert.Single(Failure().Errors);

        Assert.Equal($"{Shared}:3 $defs.sin_uso", $"{error.File}:{error.Line} {error.Key}");
        Assert.Contains(reference, error.Reason, StringComparison.Ordinal);
    }

    // CA-RC028-2: back to the schema of the data, and between two other files.
    [Theory]
    [InlineData("../partida/tiempo.schema.json#/$defs/local", Shared)]
    [InlineData("otras.schema.json#/$defs/vuelta", Other)]
    public void Load_CycleBetweenFiles_IsAnErrorOfTheFileThatClosesIt(string next, string closing)
    {
        Write(Shared, $$"""{ "$defs": { "paso": { "type": "integer" }, "sigue": { "$ref": "{{next}}" } } }""");
        Write(Other, """{ "$defs": { "vuelta": { "$ref": "medidas.schema.json#/$defs/paso" } } }""");
        WriteTime($$"""{ "$ref": "{{ToShared}}#/$defs/paso" }""", "1", """ "local": { "type": "integer" } """);

        var error = Assert.Single(Failure().Errors);

        Assert.Equal(closing, error.File);
        Assert.Contains("$ref", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC028-2: a local reference that leads back to itself must be an error of the schema, not a
    // stack overflow (which cannot be caught) when the data walk it.
    [Theory]
    [InlineData("""{ "$ref": "#/$defs/a" }""", """ "a": { "$ref": "#/$defs/a" } """)]
    [InlineData("""{ "$ref": "#/$defs/a" }""", """ "a": { "$ref": "#/$defs/b" }, "b": { "$ref": "#/$defs/a" } """)]
    [InlineData("""{ "$ref": "#/$defs/a" }""", """ "a": { "allOf": [ { "$ref": "#/$defs/a" } ] } """)]
    public void Load_LocalReferenceThatLeadsBackToItself_IsAnErrorOfItsSchema(string extraSchema, string definitions)
    {
        WriteTime(extraSchema, "1", definitions);

        var failure = Failure();

        Assert.All(failure.Errors, error => Assert.Equal(TimeSchema, error.File));
        Assert.NotEmpty(failure.Errors);
    }

    // CA-RC028-2: the other file cannot be read as a schema.
    [Theory]
    [InlineData("{")]
    [InlineData("""{ "$defs": { "paso": { "type": 5 } } }""")]
    [InlineData("""{ "$defs": { "paso": { "patternProperties": { "(": {} } } } }""")]
    public void Load_OtherFileThatIsNoSchema_IsAnErrorOfThatFile(string text)
    {
        Write(Shared, text);

        Assert.Equal([Shared], Failure().Errors.Select(error => error.File).Distinct());
    }

    // CA-RC028-2: as with a local one, a subschema with its own "$id" accepts no reference.
    [Fact]
    public void Load_ReferenceToAnotherFileUnderItsOwnId_IsAnError()
    {
        WriteTime($$"""{ "$id": "https://example.invalid/x", "$ref": "{{ToShared}}#/$defs/paso" }""", "1");

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((TimeSchema, "extra"), (error.File, error.Key));
    }

    // CA-RC028-2: as with a local one, a pointer may not go through a position of a list: nothing
    // of the project would follow it there.
    [Fact]
    public void Load_ReferenceThroughAListOfAnotherFile_IsAnErrorOfItsSchema()
    {
        const string Reference = ToShared + "#/$defs/paso/allOf/0";
        Write(Shared, """{ "$defs": { "paso": { "allOf": [ { "type": "integer" } ] } } }""");
        WriteTime($$"""{ "$ref": "{{Reference}}" }""", "1");

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((TimeSchema, "extra"), (error.File, error.Key));
        Assert.Equal($"no se puede seguir «$ref» dentro del esquema ({Reference})", error.Reason);
    }

    // CA-RC028-2: the reason speaks of the keyword that is written.
    [Fact]
    public void Load_InvalidPatternInTheOtherFile_DoesNotBlameAnotherKeyword()
    {
        Write(Shared, """{ "$defs": { "paso": { "pattern": "(" } } }""");

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((Shared, "$defs.paso"), (error.File, error.Key));
        Assert.Equal("expresión no válida en el esquema (()", error.Reason);
    }

    // CA-RC028-3: a rule of the list that layers could not be held to, written in another file.
    [Fact]
    public void Load_ListRuleUnderAConditionInAnotherFile_IsAnErrorOfThatFile()
    {
        Write(Shared, """{ "$defs": { "regla": { "anyOf": [ { "properties": { "recursos": { "maxItems": 5 } } } ] } } }""");
        Write(ResourceSchema, $$"""
            { "type": "object", "allOf": [ { "$ref": "{{ToShared}}#/$defs/regla" } ], "properties": {
              "$schema": { "type": "string" }, "version_esquema": { "type": "integer" },
              "recursos": { "type": "array", "items": {{ResourceItems}} } } }
            """);
        WriteTime("""{ "type": "integer" }""", "1");

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((Shared, "$defs.regla.anyOf"), (error.File, error.Key));
        Assert.Null(error.Line);
    }

    // CA-RC028-3: "x-ref" brought from another file is checked against the data.
    [Fact]
    public void Load_CitationOfAnAbsentEntryDescribedInAnotherFile_IsAnError()
    {
        Write(Shared, """{ "$defs": { "recurso": { "type": "string", "x-ref": "recursos" } } }""");
        WriteTime($$"""{ "$ref": "{{ToShared}}#/$defs/recurso" }""", "\"trigo\"");

        Assert.Equal([$"{TimeData}:2 extra"], Places(Failure()));
    }

    // CA-RC028-3: a mark nothing could verify is an error where it is written, once for all who read it.
    [Fact]
    public void Load_ReferenceMarkToNoTableInAnotherFile_IsAnErrorOfThatFileOnce()
    {
        Write(Shared, """
            { "$defs": {
              "paso": { "type": "integer" },
              "cita": { "type": "string", "x-ref": "ausentes" } } }
            """);
        Write(ResourceSchema, TableSchema(
            $$"""{ "type": "object", "properties": { "talla": { "$ref": "{{ToShared}}#/$defs/paso" } } }"""));

        Assert.Equal([$"{Shared}:3 $defs.cita"], Places(Failure()));
    }

    // CA-RC028-3: "x-clase"; a field takes the class of the definition it brings from another file.
    [Theory]
    [InlineData("""{ "type": "integer", "x-clase": "natural", "x-flujo": false }""", null)]
    [InlineData("""{ "type": "integer", "x-clase": "mundo" }""", "a.schema.json:1 n_s")]
    [InlineData("""{ "type": "integer" }""", "a.schema.json:1 n_s")]
    public void CheckConventions_FieldDescribedInAnotherFile_FollowsItsClass(string definition, string? expected)
    {
        var report = SchemaConventions.Check(
        [
            Schema("a.schema.json", """{ "properties": { "n_s": { "$ref": "comun.schema.json#/$defs/n" } } }"""),
            Schema("comun.schema.json", $$"""{ "$defs": { "n": {{definition}} } }"""),
        ]);

        Assert.Equal(expected is null ? [] : [expected], Places(report));
    }

    // CA-RC028-3: a fault written in the other file is reported there, and only once.
    [Fact]
    public void CheckConventions_FieldWithoutClassInAnotherFile_IsAnErrorOfThatFileOnce()
    {
        var report = SchemaConventions.Check(
        [
            Schema("a.schema.json", """{ "properties": { "b": { "$ref": "comun.schema.json#/$defs/bloque" } } }"""),
            Schema("comun.schema.json", """
                { "$defs": {
                  "bloque": { "type": "object", "properties": {
                    "n_s": { "type": "integer" } } } } }
                """),
        ]);

        Assert.Equal(["comun.schema.json:3 $defs.bloque.n_s"], Places(report));
    }

    // CA-RC028-3: the header of a data schema stays a header when another file brings it in.
    [Fact]
    public void CheckConventions_ReferenceIntoADataSchema_AsksNoClassOfItsHeader()
    {
        var report = SchemaConventions.Check(
        [
            Schema("a.schema.json", """{ "properties": { "t": { "$ref": "b.schema.json#/$defs/texto" } } }"""),
            Schema("b.schema.json", """
                { "properties": { "version_esquema": { "type": "integer" } },
                  "$defs": { "texto": { "type": "string" } } }
                """),
        ]);

        Assert.Empty(report.Errors);
    }

    // CA-RC028-2 and 3: the checks of the schemas report a cycle too.
    [Fact]
    public void CheckConventions_CycleBetweenFiles_IsAnError()
    {
        var report = SchemaConventions.Check(Cycle());

        Assert.Equal(["a.schema.json", "b.schema.json"], report.Errors.Select(error => error.File));
    }

    // Determinism: whatever the order the schemas are given in.
    [Fact]
    public void CheckConventions_SchemasInAnyOrder_GiveTheSameErrors()
    {
        var forwards = SchemaConventions.Check(Cycle());
        var backwards = SchemaConventions.Check([.. Cycle().Reverse()]);

        Assert.Equal(forwards.Errors, backwards.Errors);
    }

    // CA-RC028-3: "x-cita" brought from another file.
    [Theory]
    [InlineData("a.paso", 0)]
    [InlineData("a.ausente", 1)]
    public void CheckOwnership_CitationDescribedInAnotherFile_IsVerified(string cited, int errors)
    {
        var schema = Schema("a.schema.json", """
            { "x-duena": "a", "properties": { "paso": { }, "k": { "$ref": "comun.schema.json#/$defs/cita" } } }
            """);
        var shared = Schema("comun.schema.json", """
            { "x-duena": "comun", "$defs": { "cita": { "type": "string", "x-cita": true } } }
            """);
        var data = new DataFile(Schema("a.jsonc", $$"""{ "k": "{{cited}}" }"""), schema);

        var report = ParameterOwnership.Check([schema, shared], [data]);

        Assert.Equal(errors, report.Errors.Count);
        Assert.All(report.Errors, error => Assert.Equal("a.jsonc", error.File));
    }

    // CA-RC028-3: a citation mark nothing could verify, written in the other file.
    [Fact]
    public void CheckOwnership_CitationMarkOutsideTextInAnotherFile_IsAnErrorOfThatFileOnce()
    {
        var report = ParameterOwnership.Check(
        [
            Schema("a.schema.json", """
                { "x-duena": "a", "properties": { "k": { "$ref": "comun.schema.json#/$defs/cita" } } }
                """),
            Schema("comun.schema.json", """
                { "x-duena": "comun",
                  "$defs": { "cita": { "type": "integer", "x-cita": true } } }
                """),
        ], []);

        Assert.Equal(["comun.schema.json:2 $defs.cita"], Places(report));
    }

    // CA-RC028-3: the owner; two systems that bring in the same parameter both declare it.
    [Fact]
    public void CheckOwnership_ParameterBroughtInByTwoSystems_IsRepeated()
    {
        const string Brings = """ "allOf": [ { "$ref": "comun.schema.json#/$defs/campos" } ] }""";
        var report = ParameterOwnership.Check(
        [
            Schema("a.schema.json", """{ "x-duena": "a",""" + Brings),
            Schema("b.schema.json", """{ "x-duena": "b",""" + Brings),
            Schema("comun.schema.json", """{ "x-duena": "comun", "$defs": { "campos": { "properties": { "paso_s": { } } } } }"""),
        ], []);

        var error = Assert.Single(report.Errors);
        Assert.Equal(("b.schema.json", "paso_s"), (error.File, error.Key));
        Assert.Contains("a.schema.json", error.Reason, StringComparison.Ordinal);
    }

    private static ContentFile[] Cycle() =>
    [
        Schema("a.schema.json", """{ "$defs": { "x": { "$ref": "b.schema.json#/$defs/y" } } }"""),
        Schema("b.schema.json", """{ "$defs": { "y": { "$ref": "a.schema.json#/$defs/x" } } }"""),
    ];

    private static ContentFile Schema(string file, string text)
    {
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        return new ContentFile(file, document);
    }

    private static IEnumerable<string> Places(ContentLoadException failure) =>
        failure.Errors.Select(error => $"{error.File}:{error.Line} {error.Key}");

    private static IEnumerable<string> Places(ConventionReport report) =>
        report.Errors.Select(error => $"{error.File}:{error.Line} {error.Key}");

    private static string TableSchema(string items) =>
        $$"""
        { "type": "object", "properties": {
          "$schema": { "type": "string" }, "version_esquema": { "type": "integer" },
          "recursos": { "type": "array", "items": {{items}} } } }
        """;

    private void WriteTime(string extraSchema, string extraValue, string definitions = "")
    {
        Write(TimeSchema, $$"""
            { "type": "object", "additionalProperties": false, "$defs": { {{definitions}} }, "properties": {
              "$schema": { "type": "string" }, "version_esquema": { "type": "integer" },
              "extra": {{extraSchema}} } }
            """);
        WriteData(extraValue);
    }

    private void WriteData(string extraValue) => Write(TimeData, $$"""
        { "$schema": "tiempo.schema.json", "version_esquema": 1,
          "extra": {{extraValue}} }
        """);

    private static SourcedLayer ModThatAdds(string entry)
    {
        var source = Schema($"{Mod}.jsonc", $$"""{ "e": {{entry}} }""");
        return new SourcedLayer(Mod, [new SourcedChange(Resources, LayerOperation.Add, source, "/e")]);
    }

    private ContentLoader Loader(params SourcedLayer[] mods) => new(
        Path.Combine(_root.FullName, "data"),
        [TableBinding.Of(Resources, ResourceData, new SchemaMigrations(1), (_, _) => new Nothing())],
        [],
        mods,
        [ParameterBinding.Of(Time, TimeData, new SchemaMigrations(1), (_, _) => new Nothing())]);

    private ContentLoadException Failure() => Assert.Throws<ContentLoadException>(() => Loader().Load());

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_root.FullName, "data", relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private sealed record Nothing : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(0);
    }
}
