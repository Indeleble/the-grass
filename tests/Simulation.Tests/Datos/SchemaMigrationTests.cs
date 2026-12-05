using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class SchemaMigrationTests
{
    private const string File = "recursos.jsonc";

    // Version 1 called the mass «peso_g» and had no unit.
    private const string Version1 = """
        {
          "$schema": "recursos.schema.json",
          "version_esquema": 1,
          // comments do not travel to the tree
          "recursos": [
            { "id": "lena", "peso_g": 500 },
            { "id": "adobe", "peso_g": 900 }
          ]
        }
        """;

    private const string Version2 = """
        {
          "$schema": "recursos.schema.json",
          "version_esquema": 2,
          "recursos": [
            { "id": "lena", "unidad": "kg", "masa_g": 500 },
            { "id": "adobe", "unidad": "kg", "masa_g": 900 }
          ]
        }
        """;

    // CA-RC007-1
    [Fact]
    public void TryMigrate_Version1File_GivesTheSameTreeAsItsVersion2Equivalent()
    {
        var migrated = Migrate(ToVersion2(), Version1);

        Assert.True(JsonNode.DeepEquals(Read(Version2).Root, migrated.Root), migrated.Root!.ToJsonString());
    }

    // CA-RC007-1
    [Fact]
    public void TryMigrate_Version1File_GivesTheSameModelHashAsItsVersion2Equivalent()
    {
        var migrated = Migrate(ToVersion2(), Version1);

        Assert.Equal(ModelHash(Read(Version2)), ModelHash(migrated));
    }

    // CA-RC007-2
    [Theory]
    [InlineData(1, "1>2 2>3")]
    [InlineData(2, "2>3")]
    [InlineData(3, "")]
    public void TryMigrate_TwoSteps_AppliesThoseTheFileLacksInVersionOrder(int fileVersion, string expected)
    {
        var applied = new List<string>();
        var migrations = new SchemaMigrations(3);
        migrations.Register(2, _ => applied.Add("2>3"));
        migrations.Register(1, _ => applied.Add("1>2"));

        var migrated = Migrate(migrations, WithVersion(fileVersion));

        Assert.Equal(expected, string.Join(' ', applied));
        Assert.Equal(3, (long)migrated.Root!["version_esquema"]!);
    }

    // CA-RC007-2
    [Fact]
    public void TryMigrate_EachStep_SeesTheVersionLeftByThePreviousOne()
    {
        var seen = new List<long>();
        var migrations = new SchemaMigrations(3);
        migrations.Register(1, root => seen.Add((long)root["version_esquema"]!));
        migrations.Register(2, root => seen.Add((long)root["version_esquema"]!));

        Migrate(migrations, WithVersion(1));

        Assert.Equal([1L, 2L], seen);
    }

    // CA-RC007-2: nothing is written back; what was read from the file stays as it was.
    [Fact]
    public void TryMigrate_StepsThatChangeTheTree_LeaveTheDocumentReadFromTheFileUntouched()
    {
        var original = Read(Version1);
        var before = original.Root!.ToJsonString();

        Assert.True(ToVersion2().TryMigrate(File, original, out var migrated, out _));

        Assert.Equal(before, original.Root.ToJsonString());
        Assert.NotEqual(before, migrated.Root!.ToJsonString());
        Assert.Equal(6, original.LineOf("/recursos/0/peso_g"));
    }

    // CA-RC007-3
    [Theory]
    [InlineData(4, "«version_esquema» 4 es posterior a la conocida: se espera la 3")]
    [InlineData(9999999999, "«version_esquema» 9999999999 es posterior a la conocida: se espera la 3")]
    [InlineData(1, "no hay migración desde «version_esquema» 1: se espera la 3")]
    [InlineData(0, "no hay migración desde «version_esquema» 0: se espera la 3")]
    [InlineData(-1, "no hay migración desde «version_esquema» -1: se espera la 3")]
    public void TryMigrate_VersionThatCannotReachTheCurrentOne_FailsNamingFileAndBothVersions(
        long fileVersion, string reason)
    {
        var migrations = new SchemaMigrations(3);
        migrations.Register(2, _ => { });

        var succeeded = migrations.TryMigrate(File, Read(WithVersion(fileVersion)), out var migrated, out var error);

        Assert.False(succeeded);
        Assert.Null(migrated);
        Assert.Equal(new ContentError(File, 2, "version_esquema", reason), error);
    }

    // CA-RC007-3
    [Fact]
    public void TryMigrate_GapAfterTheFirstStep_FailsWithoutApplyingAny()
    {
        var applied = 0;
        var migrations = new SchemaMigrations(3);
        migrations.Register(1, _ => applied++);

        var succeeded = migrations.TryMigrate(File, Read(WithVersion(1)), out _, out var error);

        Assert.False(succeeded);
        Assert.Equal("no hay migración desde «version_esquema» 1: se espera la 3", error!.Reason);
        Assert.Equal(0, applied);
    }

    // A broken header is an error of the schema step, which reports it with every other one.
    [Theory]
    [InlineData("[1]")]
    [InlineData("null")]
    [InlineData("{ \"a\": 1 }")]
    [InlineData("{ \"version_esquema\": \"1\" }")]
    [InlineData("{ \"version_esquema\": 1.0 }")]
    [InlineData("{ \"version_esquema\": null }")]
    public void TryMigrate_FileWithoutAReadableVersion_PassesItOnToValidationUnchanged(string text)
    {
        var document = Read(text);

        Assert.True(ToVersion2().TryMigrate(File, document, out var migrated, out _));

        Assert.Same(document, migrated);
    }

    // CA-RC007-1: the amounts a step writes convert like those written in a version 2 file.
    [Fact]
    public void TryMigrate_NumbersWrittenByAStep_ConvertToExactAmounts()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root =>
        {
            root["masa_kg"] = 2;
            root["volumen_m3"] = 0.5;
        });

        var converter = new QuantityConverter(File, Migrate(migrations, WithVersion(1)));

        Assert.True(converter.TryMass("/masa_kg", out var mass, out var massError), massError?.ToString());
        Assert.True(converter.TryVolume("/volumen_m3", out var volume, out var volumeError), volumeError?.ToString());
        Assert.Equal((2_000L, 500_000L), (mass.Grams, volume.CubicCentimetres));
    }

    // Determinism
    [Fact]
    public void TryMigrate_SameInputTwice_GivesTheSameTree()
    {
        var first = Migrate(ToVersion2(), Version1);
        var second = Migrate(ToVersion2(), Version1);

        Assert.Equal(first.Root!.ToJsonString(), second.Root!.ToJsonString());
    }

    // TD-027
    [Fact]
    public void Validate_MigratedTreeWithAddedAndMovedNodes_ReportsEveryErrorWithALine()
    {
        const string text = """
            {
              "$schema": "recursos.schema.json",
              "version_esquema": 1,
              "recursos": [
                { "id": "vieja" },
                { "id": "lena",
                  "peso_g": "mucha",
                  "nota": null }
              ]
            }
            """;
        const string schema = """
            {
              "properties": {
                "materiales": { "items": { "properties": {
                  "masa": { "properties": { "g": { "type": "integer" } } },
                  "nota": { "type": "string" },
                  "unidad": { "enum": ["kg"] }
                } } },
                "extra": { "items": { "type": "integer" } }
              }
            }
            """;
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root =>
        {
            var list = root["recursos"]!.AsArray();
            root.Remove("recursos");
            list.RemoveAt(0);
            var entry = list[0]!.AsObject();
            var weight = entry["peso_g"]!;
            entry.Remove("peso_g");
            entry["masa"] = new JsonObject { ["g"] = weight };
            entry["unidad"] = "libra";
            root["materiales"] = list;
            root["extra"] = new JsonArray("x");
        });

        var errors = new SchemaValidator(schema).Validate(File, Migrate(migrations, text));

        // Moved nodes keep their line; new ones take that of the node that holds them.
        Assert.Equal(
            [
                (1, "extra.0"),
                (6, "materiales.lena.unidad"),
                (7, "materiales.lena.masa.g"),
                (8, "materiales.lena.nota"),
            ],
            errors.Select(error => (error.Line!.Value, error.Key)));
    }

    // TD-027
    [Fact]
    public void LineOf_NodesOfAMigratedTree_FollowTheNodeOrItsHolder()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root =>
        {
            var list = root["recursos"]!.AsArray();
            list.RemoveAt(0);
            list.Add(new JsonObject { ["id"] = "nuevo/~" });
        });

        var migrated = Migrate(migrations, Version1);

        Assert.Equal(7, migrated.LineOf("/recursos/0"));
        Assert.Equal(7, migrated.LineOf("/recursos/0/peso_g"));
        Assert.Equal(5, migrated.LineOf("/recursos/1"));
        Assert.Equal(5, migrated.LineOf("/recursos/1/id"));
    }

    // TD-027: an error on a rewritten value, such as the version itself, points where the key is written.
    [Fact]
    public void LineOf_ValueRewrittenUnderTheSameName_KeepsItsLine()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root => root["recursos"]![0]!["peso_g"] = null);

        var migrated = Migrate(migrations, Version1);

        Assert.Equal(3, migrated.LineOf("/version_esquema"));
        Assert.Equal(6, migrated.LineOf("/recursos/0/peso_g"));
    }

    // CA-RC018-1: the reason names the version of the file, not that of the step that failed.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TryMigrate_StepThatThrows_FailsNamingFileAndStartingVersion(int fileVersion)
    {
        var migrations = new SchemaMigrations(3);
        migrations.Register(1, _ => { });
        migrations.Register(2, _ => throw new InvalidOperationException("boom"));

        var succeeded = migrations.TryMigrate(File, Read(WithVersion(fileVersion)), out var migrated, out var error);

        Assert.False(succeeded);
        Assert.Null(migrated);
        Assert.Equal(
            new ContentError(
                File,
                2,
                "version_esquema",
                $"la migración desde «version_esquema» {fileVersion} ha fallado en el paso 2→3 (InvalidOperationException: boom)"),
            error);
    }

    // CA-RC018-1: what a step does with a file that lacks, or gives another shape to, what it expects.
    [Theory]
    [InlineData("{ \"version_esquema\": 1 }")]
    [InlineData("{ \"version_esquema\": 1, \"recursos\": 7 }")]
    [InlineData("{ \"version_esquema\": 1, \"recursos\": [ null ] }")]
    [InlineData("{ \"version_esquema\": 1, \"recursos\": [ {} ], \"extra\": 0 }")]
    public void TryMigrate_StepOverAMalformedFile_ReturnsAnErrorWithTheFile(string text)
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root =>
        {
            var entry = root["recursos"]!.AsArray()[0]!.AsObject();
            entry["masa_g"] = (long)entry["peso_g"]!;
        });

        var succeeded = migrations.TryMigrate(File, Read(text), out var migrated, out var error);

        Assert.False(succeeded);
        Assert.Null(migrated);
        Assert.Equal((File, 1, "version_esquema"), (error!.File, error.Line!.Value, error.Key));
        Assert.StartsWith("la migración desde «version_esquema» 1 ha fallado en el paso 1→2 (", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC018-1: a value that cannot be written only fails once the step has returned, so no step is blamed.
    [Fact]
    public void TryMigrate_StepThatWritesAValueWithoutJsonForm_ReturnsAnErrorWithTheFile()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root => root["masa_kg"] = double.NaN);

        var succeeded = migrations.TryMigrate(File, Read(WithVersion(1)), out var migrated, out var error);

        Assert.False(succeeded);
        Assert.Null(migrated);
        Assert.Equal(File, error!.File);
        Assert.StartsWith("la migración desde «version_esquema» 1 ha fallado (", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC018-1: an error is one line, even when the message of the exception is not.
    [Fact]
    public void TryMigrate_StepThatThrowsWithAMessageOfSeveralLines_GivesAReasonOfOneLine()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, _ => throw new InvalidOperationException("uno\r\ndos\ntres"));

        Assert.False(migrations.TryMigrate(File, Read(WithVersion(1)), out _, out var error));

        Assert.Equal("la migración desde «version_esquema» 1 ha fallado en el paso 1→2 (InvalidOperationException: uno dos tres)", error.Reason);
    }

    // CA-RC018-2
    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(int.MaxValue)]
    public void Register_StepThatCouldNeverRun_IsRejected(int fromVersion)
    {
        var migrations = new SchemaMigrations(3);

        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => migrations.Register(fromVersion, _ => { }));

        Assert.Equal("fromVersion", thrown.ParamName);
    }

    // CA-RC018-2: both ends of the accepted range.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Register_StepBelowTheCurrentVersion_IsAccepted(int fromVersion)
    {
        var migrations = new SchemaMigrations(3);

        var thrown = Record.Exception(() => migrations.Register(fromVersion, _ => { }));

        Assert.Null(thrown);
    }

    private static SchemaMigrations ToVersion2()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root =>
        {
            foreach (var entry in root["recursos"]!.AsArray().Select(node => node!.AsObject()))
            {
                var mass = entry["peso_g"]!;
                entry.Remove("peso_g");
                entry["masa_g"] = mass;
                entry["unidad"] = "kg";
            }
        });
        return migrations;
    }

    private static string WithVersion(long version) =>
        $$"""
        {
          "version_esquema": {{version}}
        }
        """;

    private static JsoncDocument Read(string text)
    {
        Assert.True(JsoncReader.TryRead(File, text, out var document, out var error), error?.ToString());
        return document;
    }

    private static JsoncDocument Migrate(SchemaMigrations migrations, string text)
    {
        Assert.True(migrations.TryMigrate(File, Read(text), out var migrated, out var error), error?.ToString());
        return migrated;
    }

    private static string ModelHash(JsoncDocument document)
    {
        var entries = document.Root!["recursos"]!.AsArray().Select(node => new ContentEntry<MassDef>(
            (string)node!["id"]!, new MassDef((string)node["unidad"]!, (long)node["masa_g"]!), "base"));
        var tables = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["recursos"] = new ContentTable<MassDef>(entries),
        };
        return ContentSet.Create(tables).Hash;
    }

    private sealed record MassDef(string Unit, long Grams) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
            writer.WriteText(Unit);
            writer.WriteInteger(Grams);
        }
    }
}
