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

/// <summary>Files of loose parameters and the failures the loader used to let through (story 023).</summary>
public sealed class ParameterLoadingTests : IDisposable
{
    private const string Mod = "mod_a";
    private const string Resources = "recursos";
    private const string ResourceData = "recursos/recursos.jsonc";
    private const string ResourceSchema = "recursos/recursos.schema.json";
    private const string Time = "tiempo";
    private const string TimeData = "partida/tiempo.jsonc";
    private const string TimeSchema = "partida/tiempo.schema.json";

    private const string BaseResources = """
        { "$schema": "recursos.schema.json", "version_esquema": 1,
          "recursos": [ { "id": "agua", "masa_kg": 1 } ] }
        """;

    private const string BaseTime = """
        { "$schema": "tiempo.schema.json", "version_esquema": 1,
          "paso_s": 60,
          "carga_max_kg": 2.5,
          "recurso_inicial": "agua" }
        """;

    private const string ResourceFields = """ "id": { "type": "string" }, "masa_kg": { "type": "number" } """;

    private const string TimeFields = """
        "paso_s": { "type": "integer", "minimum": 1 },
        "carga_max_kg": { "type": "number" },
        "recurso_inicial": { "type": "string", "x-ref": "recursos" }
        """;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-parameters-");

    public ParameterLoadingTests()
    {
        Write(ResourceData, BaseResources);
        Write(ResourceSchema, TableSchema(ResourceFields));
        Write(TimeData, BaseTime);
        Write(TimeSchema, ParameterSchema(TimeFields));
    }

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-RC023-1
    [Fact]
    public void Load_ParameterFile_GivesItsTypedValues()
    {
        var content = Loader().Load();

        var table = Assert.IsAssignableFrom<IContentTable<TimeRecord>>(content.Tables[Time]);
        Assert.Equal(new TimeRecord(60, new Mass(2500), "agua"), table.Get(table.IdOf(Time)));
        Assert.Equal(ContentLoader.BaseOrigin, table.OriginOf(table.IdOf(Time)));
    }

    // CA-RC023-1
    [Fact]
    public void Load_ParameterFile_EntersTheCompoundHash()
    {
        var expected = ContentSet.Create(ExpectedTables(), [ContentLoader.BaseOrigin]);

        Assert.Equal(expected.Hash, Loader().Load().Hash);
    }

    // CA-RC023-1
    [Fact]
    public void Load_ChangedParameter_GivesAnotherHash()
    {
        var before = Loader().Load().Hash;
        Write(TimeData, BaseTime.Replace("60", "61", StringComparison.Ordinal));

        Assert.NotEqual(before, Loader().Load().Hash);
    }

    // CA-RC023-1: an older file is migrated before it is validated.
    [Fact]
    public void Load_ParameterFileOfAnEarlierSchemaVersion_IsMigrated()
    {
        var current = Loader().Load().Hash;
        Write(TimeData, BaseTime.Replace("paso_s", "tick_s", StringComparison.Ordinal));
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, tree =>
        {
            var step = tree["tick_s"]!.DeepClone();
            tree.Remove("tick_s");
            tree["paso_s"] = step;
        });

        Assert.Equal(current, Loader(migrations: migrations).Load().Hash);
    }

    // CA-RC023-1: schema errors, next to those of the tables.
    [Fact]
    public void Load_ParameterOutOfItsSchema_IsAnErrorAlongWithThoseOfTheTables()
    {
        Write(TimeData, BaseTime.Replace("60", "0", StringComparison.Ordinal));
        Write(ResourceData, BaseResources.Replace("1 }", "\"mucha\" }", StringComparison.Ordinal));

        // Those of schema go by the name of what they bind: «recursos» before «tiempo».
        Assert.Equal(
            [$"{ResourceData}:2 recursos.agua.masa_kg", $"{TimeData}:2 paso_s"],
            Places(Failure()));
    }

    // CA-RC023-1: what only typing finds.
    [Fact]
    public void Load_ParameterThatIsNotAnExactQuantity_IsAnError()
    {
        Write(TimeData, BaseTime.Replace("2.5", "0.0005", StringComparison.Ordinal));

        Assert.Equal([$"{TimeData}:3 carga_max_kg"], Places(Failure()));
    }

    // CA-RC023-1: the references of a parameter file are checked like any other.
    [Fact]
    public void Load_ParameterThatCitesAnAbsentEntry_IsAnError()
    {
        Write(TimeData, BaseTime.Replace("\"agua\"", "\"trigo\"", StringComparison.Ordinal));

        Assert.Equal([$"{TimeData}:4 recurso_inicial"], Places(Failure()));
    }

    // CA-RC023-1: it has no entries, so nothing can cite one of them.
    [Fact]
    public void Load_ReferenceToAParameterFile_IsAnErrorOfTheSchema()
    {
        Write(ResourceSchema, TableSchema(ResourceFields + """, "de": { "type": "string", "x-ref": "tiempo" } """));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal(ResourceSchema, error.File);
        Assert.Equal("«tiempo» es un archivo de parámetros, no una tabla", error.Reason);
    }

    // CA-RC023-1: the cross checks read it by its name.
    [Fact]
    public void Load_CrossValidatorOfAParameterFile_ReceivesIt()
    {
        Write(TimeData, BaseTime.Replace("2.5", "0.5", StringComparison.Ordinal));

        var error = Assert.Single(Failure(new WithinTheLoad()).Errors);

        Assert.Equal((ResourceData, "recursos.agua"), (error.File, error.Key));
    }

    // TD-122: whoever loads cannot forget the checks of a binding.
    [Fact]
    public void Load_ValidatorCarriedByTheBinding_RunsWithoutBeingGivenToTheLoader()
    {
        Write(TimeData, BaseTime.Replace("2.5", "0.5", StringComparison.Ordinal));
        var loader = LoaderOf(TimeBinding().CheckedBy(new WithinTheLoad()));

        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => loader.Load()).Errors);

        Assert.Equal((ResourceData, "recursos.agua"), (error.File, error.Key));
    }

    // TD-122: and it judges the mods like any other.
    [Fact]
    public void LoadWithMods_ModThatBreaksACheckOfABinding_IsLeftOut()
    {
        var mod = ModThatAdds(Resources, """{ "id": "piedra", "masa_kg": 9 }""");

        var loaded = LoaderOf(TimeBinding().CheckedBy(new WithinTheLoad()), mod).LoadWithMods();

        Assert.Equal("recursos.piedra", Assert.Single(Assert.Single(loaded.WithError).Errors).Key);
    }

    // TD-122: typing may count on the checks of its binding, so a file they could not judge is not typed.
    [Theory]
    [InlineData("{")]
    [InlineData("""{ "$schema": "recursos", "version_esquema": 1, "recursos": [ { "masa_kg": 1 } ] }""")]
    public void Load_ParameterFileWhoseCheckCannotRun_IsNotTyped(string brokenResources)
    {
        Write(ResourceData, brokenResources);
        var binding = ParameterBinding
            .Of<TimeRecord>(Time, TimeData, new SchemaMigrations(1), (_, _) => throw new InvalidOperationException("typed"))
            .CheckedBy(new WithinTheLoad());

        var errors = Assert.Throws<ContentLoadException>(() => LoaderOf(binding).Load()).Errors;

        Assert.Equal(ResourceData, Assert.Single(errors).File);
    }

    // TD-122: without checks of its own, what typing finds is still reported along with the rest.
    [Fact]
    public void Load_ParameterFileWithoutChecks_IsTypedEvenIfATableHasErrors()
    {
        Write(ResourceData, "{");
        Write(TimeData, BaseTime.Replace("2.5", "2.0000001", StringComparison.Ordinal));

        Assert.Equal([TimeData, ResourceData], Failure().Errors.Select(error => error.File).Order(StringComparer.Ordinal));
    }

    // TD-119: a file of parameters takes no layers, so its root may ask what it wants.
    [Fact]
    public void Load_ParameterSchemaWithAListRuleUnderARootCondition_IsAccepted()
    {
        Write(TimeSchema, ParameterSchema(TimeFields + """, "extra": { "type": "array", "items": {} } """)
            .Replace("\"required\"", "\"anyOf\": [ { \"properties\": { \"extra\": { \"maxItems\": 1 } } } ], \"required\"", StringComparison.Ordinal));

        Assert.Contains(Time, Loader().Load().Tables.Keys);
    }

    // CA-RC023-1
    [Fact]
    public void Load_AbsentParameterFile_IsAnError()
    {
        File.Delete(PathOf(TimeData));

        Assert.Equal($"{TimeData} [$] falta el archivo", Assert.Single(Failure().Errors).ToString());
    }

    // CA-RC023-1 with the layers of story 021.
    [Fact]
    public void LoadWithMods_ModOfATable_KeepsTheParameters()
    {
        var mod = ModThatAdds(Resources, """{ "id": "mijo", "masa_kg": 2 }""");

        var loaded = Loader(mods: [mod]).LoadWithMods();

        Assert.Empty(loaded.WithError);
        var table = Assert.IsAssignableFrom<IContentTable<TimeRecord>>(loaded.Content.Tables[Time]);
        Assert.Equal(60, table.Get(table.IdOf(Time)).StepSeconds);
        var expected = ExpectedTables(new ContentEntry<ResourceRecord>("mijo", new ResourceRecord(new Mass(2000)), Mod));
        Assert.Equal(ContentSet.Create(expected, [ContentLoader.BaseOrigin, Mod]).Hash, loaded.Content.Hash);
    }

    // CA-RC023-1 with the layers of story 021: a cross check of the parameters judges the mods too.
    [Fact]
    public void LoadWithMods_ModThatBreaksACrossCheckWithTheParameters_IsLeftOut()
    {
        var mod = ModThatAdds(Resources, """{ "id": "piedra", "masa_kg": 9 }""");

        var loaded = Loader(mods: [mod], validators: [new WithinTheLoad()]).LoadWithMods();

        var rejected = Assert.Single(loaded.WithError);
        Assert.Equal("recursos.piedra", Assert.Single(rejected.Errors).Key);
        Assert.Equal(
            ContentSet.Create(ExpectedTables(), [ContentLoader.BaseOrigin]).Hash, loaded.Content.Hash);
    }

    // Layers on parameter files are not decided: a mod cannot change them, and says so.
    [Fact]
    public void LoadWithMods_ModThatChangesAParameterFile_IsLeftOut()
    {
        var mod = ModThatAdds(Time, """{ "id": "tiempo", "paso_s": 1 }""");

        var loaded = Loader(mods: [mod]).LoadWithMods();

        Assert.Equal([Mod], loaded.WithError.Select(layer => layer.Origin));
        var table = Assert.IsAssignableFrom<IContentTable<TimeRecord>>(loaded.Content.Tables[Time]);
        Assert.Equal(60, table.Get(table.IdOf(Time)).StepSeconds);
    }

    // CA-RC023-2
    [Fact]
    public void Load_UnclaimedJsoncFiles_AreErrorsThatNameThemAlongWithTheOthers()
    {
        Write("zonas.jsonc", "{}");
        Write("partida/nueva/olvidado.JSONC", "{}");
        Write("partida/notas.md", "not content");
        Write("partida/suelto.schema.json", "{}");
        Write(TimeData, BaseTime.Replace("60", "0", StringComparison.Ordinal));

        var errors = Failure().Errors;

        Assert.Equal([TimeData, "partida/nueva/olvidado.JSONC", "zonas.jsonc"], errors.Select(error => error.File));
        Assert.Equal("zonas.jsonc [$] ningún cargador lee este archivo", errors[2].ToString());
    }

    // CA-RC023-2: looking for unclaimed files needs a folder; without it, the bound ones are just absent.
    [Fact]
    public void Load_AbsentContentFolder_OnlySaysThatTheBoundFilesAreAbsent()
    {
        _folder.Delete(recursive: true);

        var errors = Failure().Errors;
        _folder.Create(); // for Dispose

        Assert.Equal([ResourceSchema, ResourceData, TimeSchema, TimeData], errors.Select(error => error.File));
        Assert.All(errors, error => Assert.Equal("falta el archivo", error.Reason));
    }

    // CA-RC023-3
    [Theory]
    [InlineData("#/$defs/ausente")]
    [InlineData("#ancla")]
    [InlineData("otro.schema.json#/$defs/paso")]
    [InlineData("https://example.invalid/paso.schema.json")]
    public void Load_SchemaWithAReferenceThatLeadsNowhere_IsAnErrorOfItsFile(string reference)
    {
        Write(TimeSchema, ParameterSchema(TimeFields + $$""", "extra": { "$ref": "{{reference}}" }"""));
        Write(TimeData, BaseTime.Replace("\"paso_s\"", "\"extra\": 1, \"paso_s\"", StringComparison.Ordinal));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((TimeSchema, "extra"), (error.File, error.Key));
        Assert.Equal($"no se puede seguir «$ref» dentro del esquema ({reference})", error.Reason);
        Assert.NotNull(error.Line);
    }

    // CA-RC023-3: whether or not the data reaches it, and of a table too.
    [Fact]
    public void Load_ReferenceThatNoDataReaches_IsAnErrorToo()
    {
        Write(ResourceSchema, TableSchema(ResourceFields + """, "extra": { "$ref": "#/$defs/ausente" } """));

        Assert.Equal(ResourceSchema, Assert.Single(Failure().Errors).File);
    }

    // CA-RC023-3: the fault of the schema does not wait for its data file to be readable.
    [Fact]
    public void Load_BrokenReferenceAndUnreadableData_ReportsBoth()
    {
        Write(TimeSchema, ParameterSchema(TimeFields + """, "extra": { "$ref": "#/$defs/ausente" } """));
        Write(TimeData, "{");

        Assert.Equal([TimeData, TimeSchema], Failure().Errors.Select(error => error.File));
    }

    // CA-RC023-3: also where the walk of the schema does not go.
    [Theory]
    [InlineData("""{ "not": { "$ref": "#/$defs/ausente" } }""")]
    [InlineData("""{ "if": { "$ref": "#/$defs/ausente" }, "then": { } }""")]
    public void Load_BrokenReferenceInAConditionalKeyword_IsAnErrorOfItsFile(string field)
    {
        Write(TimeSchema, ParameterSchema(TimeFields + $$""", "extra": {{field}}"""));
        Write(TimeData, BaseTime.Replace("\"paso_s\"", "\"extra\": 1, \"paso_s\"", StringComparison.Ordinal));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal(TimeSchema, error.File);
        Assert.Contains("$ref", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC023-3: a subschema with its own "$id" starts its references anew, so one that the root
    // could satisfy leads nowhere from there.
    [Theory]
    [InlineData("""{ "$id": "https://example.invalid/extra", "$ref": "#/$defs/paso" }""")]
    [InlineData("""{ "$id": "https://example.invalid/extra", "allOf": [ { "$ref": "#/$defs/paso" } ] }""")]
    public void Load_ReferenceUnderASubschemaWithItsOwnId_IsAnErrorOfItsFile(string field)
    {
        Write(TimeSchema, SchemaWithADefinition(field));
        Write(TimeData, BaseTime.Replace("\"paso_s\"", "\"extra\": 1, \"paso_s\"", StringComparison.Ordinal));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((TimeSchema, "extra"), (error.File, error.Key));
        Assert.Equal("no se puede seguir «$ref» dentro del esquema (#/$defs/paso)", error.Reason);
    }

    // CA-RC023-3: the "$id" of the file itself changes nothing.
    [Fact]
    public void Load_ReferenceInASchemaWithAnId_IsFollowed()
    {
        Write(TimeSchema, SchemaWithADefinition("""{ "$ref": "#/$defs/paso" }""")
            .Replace("\"required\"", "\"$id\": \"https://example.invalid/tiempo\", \"required\"", StringComparison.Ordinal));
        Write(TimeData, BaseTime.Replace("\"paso_s\"", "\"extra\": 1, \"paso_s\"", StringComparison.Ordinal));

        Assert.Contains(Time, Loader().Load().Tables.Keys);
    }

    private static string SchemaWithADefinition(string extraField) =>
        ParameterSchema(TimeFields + $$""", "extra": {{extraField}}""")
            .Replace("\"required\"", "\"$defs\": { \"paso\": { \"type\": \"integer\" } }, \"required\"", StringComparison.Ordinal);

    private static string TableSchema(string fields) =>
        $$"""
        {
          "type": "object",
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "recursos": { "type": "array", "items": {
              "type": "object", "properties": { {{fields}} } } }
          }
        }
        """;

    private static string ParameterSchema(string fields) =>
        $$"""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["paso_s"],
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            {{fields}}
          }
        }
        """;

    private static Dictionary<string, object> ExpectedTables(params ContentEntry<ResourceRecord>[] added) => new()
    {
        [Resources] = new ContentTable<ResourceRecord>(
        [
            new ContentEntry<ResourceRecord>("agua", new ResourceRecord(new Mass(1000)), ContentLoader.BaseOrigin),
            .. added,
        ]),
        [Time] = new ContentTable<TimeRecord>(
            [new ContentEntry<TimeRecord>(Time, new TimeRecord(60, new Mass(2500), "agua"), ContentLoader.BaseOrigin)]),
    };

    private static ResourceRecord BuildResource(SourceEntry entry, ICollection<ContentError> errors) =>
        new(MassOf(entry, "masa_kg", errors));

    private static TimeRecord BuildTime(SourceEntry entry, ICollection<ContentError> errors) => new(
        entry.Value["paso_s"]!.GetValue<long>(),
        MassOf(entry, "carga_max_kg", errors),
        entry.Value["recurso_inicial"]!.GetValue<string>());

    private static Mass MassOf(SourceEntry entry, string field, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryMass($"{entry.EntryPointer}/{field}", out var mass, out var error))
        {
            errors.Add(error);
        }

        return mass;
    }

    private static SourcedLayer ModThatAdds(string table, string entry)
    {
        var text = $$"""{ "e": {{entry}} }""";
        Assert.True(JsoncReader.TryRead($"{Mod}.jsonc", text, out var document, out var error), error?.ToString());
        var source = new ContentFile($"{Mod}.jsonc", document);
        return new SourcedLayer(Mod, [new SourcedChange(table, LayerOperation.Add, source, "/e")]);
    }

    private static IEnumerable<string> Places(ContentLoadException failure) =>
        failure.Errors.Select(error => $"{error.File}:{error.Line} {error.Key}");

    private ContentLoader Loader(
        SchemaMigrations? migrations = null,
        IReadOnlyList<SourcedLayer>? mods = null,
        ICrossValidator[]? validators = null) =>
        new(_folder.FullName, Tables(), validators ?? [], mods, [TimeBinding(migrations)]);

    private ContentLoader LoaderOf(ParameterBinding time, params SourcedLayer[] mods) =>
        new(_folder.FullName, Tables(), [], mods, [time]);

    private static TableBinding[] Tables() =>
        [TableBinding.Of(Resources, ResourceData, new SchemaMigrations(1), BuildResource)];

    private static ParameterBinding TimeBinding(SchemaMigrations? migrations = null) =>
        ParameterBinding.Of(Time, TimeData, migrations ?? new SchemaMigrations(1), BuildTime);

    private ContentLoadException Failure(params ICrossValidator[] validators) =>
        Assert.Throws<ContentLoadException>(() => Loader(validators: validators).Load());

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);

    private void Write(string relative, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(relative))!);
        File.WriteAllText(PathOf(relative), text);
    }

    private sealed record ResourceRecord(Mass Mass) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(Mass.Grams);
    }

    private sealed record TimeRecord(long StepSeconds, Mass MaxLoad, string FirstResource) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
            writer.WriteInteger(StepSeconds);
            writer.WriteInteger(MaxLoad.Grams);
            writer.WriteText(FirstResource);
        }
    }

    /// <summary>No resource weighs more than the load a parameter allows.</summary>
    private sealed class WithinTheLoad : ICrossValidator
    {
        public string Id => "carga";

        public IReadOnlyList<string> Reads => [Resources, Time];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var limit = tables[Time].Document.Root!["carga_max_kg"]!.GetValue<double>();
            var file = tables[Resources].File;
            return tables[Resources].Document.Root![Resources]!.AsArray()
                .Select(entry => entry!.AsObject())
                .Where(entry => entry["masa_kg"]!.GetValue<double>() > limit)
                .Select(entry => new ContentError(
                    file, null, $"{Resources}.{entry["id"]!.GetValue<string>()}", "pesa demasiado"));
        }
    }
}
