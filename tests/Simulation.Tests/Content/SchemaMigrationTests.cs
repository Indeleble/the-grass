using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class SchemaMigrationTests
{
    private const string File = "resources.jsonc";

    // Version 1 called the mass 'peso_g' and had no unit.
    private const string Version1 = """
        {
          "$schema": "resources.schema.json",
          "schema_version": 1,
          // comments do not travel to the tree
          "resources": [
            { "id": "firewood", "weight_g": 500 },
            { "id": "adobe", "weight_g": 900 }
          ]
        }
        """;

    private const string Version2 = """
        {
          "$schema": "resources.schema.json",
          "schema_version": 2,
          "resources": [
            { "id": "firewood", "unit": "kg", "mass_g": 500 },
            { "id": "adobe", "unit": "kg", "mass_g": 900 }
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
        Assert.Equal(3, (long)migrated.Root!["schema_version"]!);
    }

    // CA-RC007-2
    [Fact]
    public void TryMigrate_EachStep_SeesTheVersionLeftByThePreviousOne()
    {
        var seen = new List<long>();
        var migrations = new SchemaMigrations(3);
        migrations.Register(1, root => seen.Add((long)root["schema_version"]!));
        migrations.Register(2, root => seen.Add((long)root["schema_version"]!));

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
        Assert.Equal(6, original.LineOf("/resources/0/weight_g"));
    }

    // CA-RC007-3
    [Theory]
    [InlineData(4, "'schema_version' 4 is newer than the known one: expected 3")]
    [InlineData(9999999999, "'schema_version' 9999999999 is newer than the known one: expected 3")]
    [InlineData(1, "there is no migration from 'schema_version' 1: expected 3")]
    [InlineData(0, "there is no migration from 'schema_version' 0: expected 3")]
    [InlineData(-1, "there is no migration from 'schema_version' -1: expected 3")]
    public void TryMigrate_VersionThatCannotReachTheCurrentOne_FailsNamingFileAndBothVersions(
        long fileVersion, string reason)
    {
        var migrations = new SchemaMigrations(3);
        migrations.Register(2, _ => { });

        var succeeded = migrations.TryMigrate(File, Read(WithVersion(fileVersion)), out var migrated, out var error);

        Assert.False(succeeded);
        Assert.Null(migrated);
        Assert.Equal(new ContentError(File, 2, "schema_version", reason), error);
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
        Assert.Equal("there is no migration from 'schema_version' 1: expected 3", error!.Reason);
        Assert.Equal(0, applied);
    }

    // A broken header is an error of the schema step, which reports it with every other one.
    [Theory]
    [InlineData("[1]")]
    [InlineData("null")]
    [InlineData("{ \"a\": 1 }")]
    [InlineData("{ \"schema_version\": \"1\" }")]
    [InlineData("{ \"schema_version\": 1.0 }")]
    [InlineData("{ \"schema_version\": null }")]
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
            root["mass_kg"] = 2;
            root["volume_m3"] = 0.5;
        });

        var converter = new QuantityConverter(File, Migrate(migrations, WithVersion(1)));

        Assert.True(converter.TryMass("/mass_kg", out var mass, out var massError), massError?.ToString());
        Assert.True(converter.TryVolume("/volume_m3", out var volume, out var volumeError), volumeError?.ToString());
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
              "$schema": "resources.schema.json",
              "schema_version": 1,
              "resources": [
                { "id": "old" },
                { "id": "firewood",
                  "weight_g": "much",
                  "note": null }
              ]
            }
            """;
        const string schema = """
            {
              "properties": {
                "materials": { "items": { "properties": {
                  "mass": { "properties": { "g": { "type": "integer" } } },
                  "note": { "type": "string" },
                  "unit": { "enum": ["kg"] }
                } } },
                "extra": { "items": { "type": "integer" } }
              }
            }
            """;
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root =>
        {
            var list = root["resources"]!.AsArray();
            root.Remove("resources");
            list.RemoveAt(0);
            var entry = list[0]!.AsObject();
            var weight = entry["weight_g"]!;
            entry.Remove("weight_g");
            entry["mass"] = new JsonObject { ["g"] = weight };
            entry["unit"] = "pound";
            root["materials"] = list;
            root["extra"] = new JsonArray("x");
        });

        var errors = new SchemaValidator(schema).Validate(File, Migrate(migrations, text));

        // Moved nodes keep their line; new ones take that of the node that holds them.
        Assert.Equal(
            [
                (1, "extra.0"),
                (6, "materials.firewood.unit"),
                (7, "materials.firewood.mass.g"),
                (8, "materials.firewood.note"),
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
            var list = root["resources"]!.AsArray();
            list.RemoveAt(0);
            list.Add(new JsonObject { ["id"] = "new/~" });
        });

        var migrated = Migrate(migrations, Version1);

        Assert.Equal(7, migrated.LineOf("/resources/0"));
        Assert.Equal(7, migrated.LineOf("/resources/0/weight_g"));
        Assert.Equal(5, migrated.LineOf("/resources/1"));
        Assert.Equal(5, migrated.LineOf("/resources/1/id"));
    }

    // TD-027: an error on a rewritten value, such as the version itself, points where the key is written.
    [Fact]
    public void LineOf_ValueRewrittenUnderTheSameName_KeepsItsLine()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root => root["resources"]![0]!["weight_g"] = null);

        var migrated = Migrate(migrations, Version1);

        Assert.Equal(3, migrated.LineOf("/schema_version"));
        Assert.Equal(6, migrated.LineOf("/resources/0/weight_g"));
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
                "schema_version",
                $"the migration from 'schema_version' {fileVersion} failed at step 2->3 (InvalidOperationException: boom)"),
            error);
    }

    // CA-RC018-1: what a step does with a file that lacks, or gives another shape to, what it expects.
    [Theory]
    [InlineData("{ \"schema_version\": 1 }")]
    [InlineData("{ \"schema_version\": 1, \"resources\": 7 }")]
    [InlineData("{ \"schema_version\": 1, \"resources\": [ null ] }")]
    [InlineData("{ \"schema_version\": 1, \"resources\": [ {} ], \"extra\": 0 }")]
    public void TryMigrate_StepOverAMalformedFile_ReturnsAnErrorWithTheFile(string text)
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root =>
        {
            var entry = root["resources"]!.AsArray()[0]!.AsObject();
            entry["mass_g"] = (long)entry["weight_g"]!;
        });

        var succeeded = migrations.TryMigrate(File, Read(text), out var migrated, out var error);

        Assert.False(succeeded);
        Assert.Null(migrated);
        Assert.Equal((File, 1, "schema_version"), (error!.File, error.Line!.Value, error.Key));
        Assert.StartsWith("the migration from 'schema_version' 1 failed at step 1->2 (", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC018-1: a value that cannot be written only fails once the step has returned, so no step is blamed.
    [Fact]
    public void TryMigrate_StepThatWritesAValueWithoutJsonForm_ReturnsAnErrorWithTheFile()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, root => root["mass_kg"] = double.NaN);

        var succeeded = migrations.TryMigrate(File, Read(WithVersion(1)), out var migrated, out var error);

        Assert.False(succeeded);
        Assert.Null(migrated);
        Assert.Equal(File, error!.File);
        Assert.StartsWith("the migration from 'schema_version' 1 failed (", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC018-1: an error is one line, even when the message of the exception is not.
    [Fact]
    public void TryMigrate_StepThatThrowsWithAMessageOfSeveralLines_GivesAReasonOfOneLine()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, _ => throw new InvalidOperationException("one\r\ntwo\nthree"));

        Assert.False(migrations.TryMigrate(File, Read(WithVersion(1)), out _, out var error));

        Assert.Equal("the migration from 'schema_version' 1 failed at step 1->2 (InvalidOperationException: one two three)", error.Reason);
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
            foreach (var entry in root["resources"]!.AsArray().Select(node => node!.AsObject()))
            {
                var mass = entry["weight_g"]!;
                entry.Remove("weight_g");
                entry["mass_g"] = mass;
                entry["unit"] = "kg";
            }
        });
        return migrations;
    }

    private static string WithVersion(long version) =>
        $$"""
        {
          "schema_version": {{version}}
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
        var entries = document.Root!["resources"]!.AsArray().Select(node => new ContentEntry<MassDef>(
            (string)node!["id"]!, new MassDef((string)node["unit"]!, (long)node["mass_g"]!), "base"));
        var tables = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["resources"] = new ContentTable<MassDef>(entries),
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
