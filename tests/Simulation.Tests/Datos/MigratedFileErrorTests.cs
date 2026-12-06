using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

/// <summary>What the loader says of the errors it finds in a file after migrating it (TD-073).</summary>
public sealed class MigratedFileErrorTests : IDisposable
{
    private const string Resources = "recursos";
    private const string Tools = "herramientas";
    private const string ResourceData = "recursos/recursos.jsonc";
    private const string ToolData = "recursos/herramientas.jsonc";
    private const int CurrentVersion = 3;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-migrated-");

    public MigratedFileErrorTests()
    {
        Write("recursos/recursos.schema.json", Schema(Resources));
        Write("recursos/herramientas.schema.json", Schema(Tools));
        Write(ToolData, Data(Tools, CurrentVersion, """{ "id": "azada", "masa_kg": 2 }"""));
    }

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-RC022-3: whichever step finds the error, and the line and key stay those of before.
    [Theory]
    [InlineData("\"mucha\"", "invalid type")]
    [InlineData("0.0005", "not a multiple of the minimum unit")]
    [InlineData("999", TooHeavy.Reason)]
    public void Load_ErrorInAMigratedFile_SaysTheVersionItWasMigratedFrom(string weight, string found)
    {
        Write(ResourceData, Data(Resources, 1, $$"""{ "id": "lena", "peso_kg": {{weight}} }"""));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((ResourceData, 3, "recursos.lena.masa_kg"), (error.File, error.Line, error.Key));
        Assert.StartsWith(found, error.Reason, StringComparison.Ordinal);
        Assert.EndsWith("; the file was migrated from 'version_esquema' 1", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC022-3: the version is that of the file, not that of the last step.
    [Fact]
    public void Load_ErrorInAFileMigratedFromALaterVersion_SaysThatVersion()
    {
        Write(ResourceData, Data(Resources, 2, """{ "id": "lena", "masa_kg": "mucha" }"""));

        var error = Assert.Single(Failure().Errors);

        Assert.EndsWith("; the file was migrated from 'version_esquema' 2", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC022-3: only the errors of the migrated file say so.
    [Fact]
    public void Load_ErrorsInAMigratedAndACurrentFile_OnlyMarksTheMigratedOne()
    {
        Write(ResourceData, Data(Resources, 1, """{ "id": "lena", "peso_kg": "mucha" }"""));
        Write(ToolData, Data(Tools, CurrentVersion, """{ "id": "azada", "masa_kg": "poca" }"""));

        var errors = Failure().Errors;

        Assert.Equal([ToolData, ResourceData], errors.Select(error => error.File).Order(StringComparer.Ordinal));
        Assert.DoesNotContain("migr", errors.Single(error => error.File == ToolData).Reason, StringComparison.Ordinal);
        Assert.Contains("was migrated from", errors.Single(error => error.File == ResourceData).Reason, StringComparison.Ordinal);
    }

    // CA-RC022-3: nothing forbids two tables to be lists of one file.
    [Fact]
    public void Load_ErrorInAMigratedFileOfTwoTables_SaysTheVersionItWasMigratedFrom()
    {
        // Both tables come from one file here: the one the constructor writes would be left unclaimed.
        File.Delete(Path.Combine(_folder.FullName, ToolData));
        Write("recursos/todo.schema.json", """
            { "type": "object", "properties": {
              "recursos": { "type": "array", "items": { "properties": { "masa_kg": { "type": "number" } } } },
              "herramientas": { "type": "array" } } }
            """);
        Write("recursos/todo.jsonc", """
            { "$schema": "todo.schema.json", "version_esquema": 1,
              "recursos": [ { "id": "lena", "peso_kg": "mucha" } ],
              "herramientas": [ { "id": "azada", "masa_kg": 2 } ] }
            """);

        var errors = Failure("recursos/todo.jsonc", "recursos/todo.jsonc").Errors;

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.EndsWith(
            "; the file was migrated from 'version_esquema' 1", error.Reason, StringComparison.Ordinal));
    }

    // CA-RC022-3: the line of the file an error cites is that of its migrated tree too.
    [Theory]
    [InlineData(1, "repeated parameter: already in a.jsonc:2, which was migrated from 'version_esquema' 1")]
    [InlineData(CurrentVersion, "repeated parameter: already in a.jsonc:2")]
    public void Check_ParameterRepeatedFromAMigratedFile_SaysThatOneWasMigrated(int firstVersion, string expected)
    {
        var first = Parameters("a.jsonc", firstVersion);
        var second = Parameters("b.jsonc", CurrentVersion);

        var report = ParameterOwnership.Check([], [first, second]);

        var error = Assert.Single(report.Errors);
        Assert.Equal(("b.jsonc", expected), (error.File, error.Reason));
    }

    private static DataFile Parameters(string file, int version)
    {
        var text = $$"""
            { "$schema": "x.schema.json", "version_esquema": {{version}},
              "jornada_max_h": 8 }
            """;
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        var migrations = new SchemaMigrations(CurrentVersion);
        migrations.Register(1, _ => { });
        migrations.Register(2, _ => { });
        Assert.True(migrations.TryMigrate(file, document, out var migrated, out error), error?.ToString());
        Assert.True(JsoncReader.TryRead("x.schema.json", "{}", out var schema, out error), error?.ToString());
        return new DataFile(new ContentFile(file, migrated), new ContentFile("x.schema.json", schema));
    }

    private ContentLoadException Failure(string resourceData = ResourceData, string toolData = ToolData)
    {
        TableBinding[] tables =
        [
            TableBinding.Of(Resources, resourceData, Migrations(), BuildRecord),
            TableBinding.Of(Tools, toolData, Migrations(), BuildRecord),
        ];
        var loader = new ContentLoader(_folder.FullName, tables, [new TooHeavy()]);

        return Assert.Throws<ContentLoadException>(() => loader.Load());
    }

    // Version 1 called the mass 'peso_kg'; version 2 differs from the current one in nothing else.
    private static SchemaMigrations Migrations()
    {
        var migrations = new SchemaMigrations(CurrentVersion);
        migrations.Register(1, root =>
        {
            foreach (var entry in root[Resources]!.AsArray().Select(node => node!.AsObject()))
            {
                var mass = entry["peso_kg"]!;
                entry.Remove("peso_kg");
                entry["masa_kg"] = mass;
            }
        });
        migrations.Register(2, _ => { });
        return migrations;
    }

    private static MassRecord BuildRecord(SourceEntry entry, ICollection<ContentError> errors)
    {
        // The renamed key keeps no line of its own: the entry is written in one line.
        if (!entry.Quantities.TryMass($"{entry.EntryPointer}/masa_kg", out var mass, out var error))
        {
            errors.Add(error);
        }

        return new MassRecord(mass);
    }

    private static string Schema(string table) =>
        $$"""
        {
          "type": "object",
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "{{table}}": { "type": "array", "items": {
              "type": "object", "additionalProperties": false,
              "properties": { "id": { "type": "string" }, "masa_kg": { "type": "number" } } } }
          }
        }
        """;

    private static string Data(string table, int version, string entry) =>
        $$"""
        { "$schema": "{{table}}.schema.json", "version_esquema": {{version}},
          "{{table}}": [
            {{entry}}
          ] }
        """;

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private sealed record MassRecord(Mass Mass) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(Mass.Grams);
    }

    /// <summary>A cross check that builds its errors itself, as that of a system may.</summary>
    private sealed class TooHeavy : ICrossValidator
    {
        public const string Reason = "demasiado pesado";

        private const double MaximumKilograms = 100;

        public string Id => "masa_maxima";

        public IReadOnlyList<string> Reads => [Resources];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[Resources];
            var list = data.Document.Root![Resources]!.AsArray();
            return from index in Enumerable.Range(0, list.Count)
                   where list[index]!["masa_kg"] is JsonValue value
                       && value.TryGetValue<double>(out var kilograms)
                       && kilograms > MaximumKilograms
                   let line = data.Document.LineOf($"/{Resources}/{index}/masa_kg")
                   select new ContentError(data.File, line, "recursos.lena.masa_kg", Reason);
        }
    }
}
