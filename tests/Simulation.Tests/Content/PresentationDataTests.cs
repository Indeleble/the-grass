using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public sealed class PresentationDataTests : IDisposable
{
    private const string Resources = "resources";
    private const string Icons = "icons";
    private const string ResourceData = "resources/resources.jsonc";
    private const string ResourceSchema = "resources/resources.schema.json";
    private const string IconData = "presentation/icons.jsonc";
    private const string IconSchema = "presentation/icons.schema.json";
    private const string Mod = "mod_a";

    private const string ValidResources = """
        { "$schema": "resources.schema.json", "schema_version": 1,
          "resources": [ { "id": "water", "weight": 1 } ] }
        """;

    private const string ValidIcons = """
        { "$schema": "icons.schema.json", "schema_version": 1,
          "icons": [ { "id": "water_icon", "resource": "water", "size": 16 } ] }
        """;

    private const string ResourceFields = """ "weight": { "type": "integer" } """;

    private const string IconFields = """
        "resource": { "type": "string", "x-ref": "resources" }, "size": { "type": "integer" }
        """;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-presentation-");

    public PresentationDataTests()
    {
        Write(ResourceData, ValidResources);
        Write(ResourceSchema, Schema(Resources, ResourceFields));
        Write(IconData, ValidIcons);
        Write(IconSchema, Schema(Icons, IconFields));
    }

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-RC012-1
    [Fact]
    public void LoadWithMods_PresentationTable_IsDeliveredApartFromTheContentSet()
    {
        var loaded = Load();

        Assert.Equal([Resources], loaded.Content.Tables.Keys);
        Assert.Equal([Icons], loaded.Presentation.Tables.Keys);
        Assert.Equal(16, IconOf(loaded, "water_icon").Size);
    }

    // CA-RC012-1
    [Fact]
    public void LoadWithMods_NoPresentationTables_GivesNoPresentationData()
    {
        var loaded = new ContentLoader(_folder.FullName, [ResourceBinding()], []);
        File.Delete(PathOf(IconData));

        Assert.Empty(loaded.LoadWithMods().Presentation.Tables);
    }

    // CA-RC012-1: the same steps and errors as a simulation table.
    [Fact]
    public void Load_WrongValuesInBothKindsOfTable_ReportsThemInTheSameWay()
    {
        Write(ResourceData, ValidResources.Replace("\"weight\": 1", "\"weight\": \"x\"", StringComparison.Ordinal));
        Write(IconData, ValidIcons.Replace("16", "\"x\"", StringComparison.Ordinal));

        var errors = Failure().Errors;

        Assert.Equal(
            ["presentation/icons.jsonc:2 icons.water_icon.size", "resources/resources.jsonc:2 resources.water.weight"],
            errors.Select(error => $"{error.File}:{error.Line} {error.Key}"));
        Assert.Single(errors.Select(error => error.Reason).Distinct());
    }

    // CA-RC012-2
    [Fact]
    public void Load_PresentationTableCitingAnUnknownSimulationId_IsAnError()
    {
        Write(IconData, ValidIcons.Replace("\"resource\": \"water\"", "\"resource\": \"wheat\"", StringComparison.Ordinal));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal((IconData, "icons.water_icon.resource"), (error.File, error.Key));
    }

    // CA-RC012-2
    [Fact]
    public void Load_SimulationTableCitingAPresentationTable_IsAnErrorOfItsSchema()
    {
        Write(ResourceData, ValidResources.Replace("\"weight\": 1", "\"icon\": \"water_icon\"", StringComparison.Ordinal));
        Write(ResourceSchema, Schema(Resources, """ "icon": { "type": "string", "x-ref": "icons" } """));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal(ResourceSchema, error.File);
        Assert.Contains($"'{Icons}' is a presentation table", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC012-2: parameter files are simulation data too.
    [Fact]
    public void Load_ParameterFileCitingAPresentationTable_IsAnErrorOfItsSchema()
    {
        const string schemaFile = "camp/camp.schema.json";
        Write("camp/camp.jsonc", """{ "$schema": "camp.schema.json", "schema_version": 1, "icon": "water_icon" }""");
        Write(schemaFile, """
            { "type": "object", "properties": {
              "$schema": { "type": "string" }, "schema_version": { "type": "integer" },
              "icon": { "type": "string", "x-ref": "icons" } } }
            """);
        var camp = ParameterBinding.Of("camp", "camp/camp.jsonc", new SchemaMigrations(1), (_, _) => new Camp());
        var loader = new ContentLoader(_folder.FullName, Bindings(), [], parameters: [camp]);

        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => loader.Load()).Errors);

        Assert.Equal(schemaFile, error.File);
        Assert.Contains($"'{Icons}' is a presentation table", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC012-3
    [Fact]
    public void Load_ChangedPresentationValue_KeepsTheContentHash()
    {
        var before = Load();
        Write(IconData, ValidIcons.Replace("16", "32", StringComparison.Ordinal));

        var after = Load();

        Assert.Equal(32, IconOf(after, "water_icon").Size);
        Assert.Equal(before.Content.Hash, after.Content.Hash);
    }

    // CA-RC012-3
    [Fact]
    public void Load_WithAndWithoutPresentationTables_GivesTheSameContentHash()
    {
        var with = Load().Content.Hash;
        File.Delete(PathOf(IconData));
        File.Delete(PathOf(IconSchema));

        var without = new ContentLoader(_folder.FullName, [ResourceBinding()], []).Load().Hash;

        Assert.Equal(without, with);
    }

    // CA-RC012-3: a mod that only changes presentation data leaves the simulation as it was.
    [Fact]
    public void LoadWithMods_ModOfPresentationDataAlone_KeepsTheContentHash()
    {
        var plain = Load().Content.Hash;

        var loaded = Load(ModOf(Change(LayerOperation.Patch, Icons, """{ "id": "water_icon", "size": 32 }""")));

        Assert.Empty(loaded.WithError);
        Assert.Equal(32, IconOf(loaded, "water_icon").Size);
        Assert.Equal(plain, loaded.Content.Hash);
    }

    [Fact]
    public void LoadWithMods_ModOfBothKinds_ChangesTheContentHashAndBothTables()
    {
        var plain = Load().Content.Hash;

        var loaded = Load(ModOf(
            Change(LayerOperation.Add, Resources, """{ "id": "millet", "weight": 4 }"""),
            Change(LayerOperation.Add, Icons, """{ "id": "millet_icon", "resource": "millet", "size": 8 }""")));

        Assert.Empty(loaded.WithError);
        Assert.Equal(8, IconOf(loaded, "millet_icon").Size);
        Assert.NotEqual(plain, loaded.Content.Hash);
        Assert.Equal([Resources], loaded.Content.Tables.Keys);
    }

    // A layer goes in whole or not at all, whichever kind of table it is wrong about.
    [Fact]
    public void LoadWithMods_ModWithAWrongPresentationEntry_IsLeftOutWhole()
    {
        var plain = Load().Content.Hash;

        var loaded = Load(ModOf(
            Change(LayerOperation.Add, Resources, """{ "id": "millet", "weight": 4 }"""),
            Change(LayerOperation.Patch, Icons, """{ "id": "water_icon", "resource": "wheat" }""")));

        Assert.Equal([Mod], loaded.WithError.Select(layer => layer.Origin));
        Assert.Equal(plain, loaded.Content.Hash);
        Assert.Equal(16, IconOf(loaded, "water_icon").Size);
    }

    // A check of presentation data may read the simulation's, with and without mods.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LoadWithMods_ValidatorReadingBothKinds_Runs(bool withMods)
    {
        var check = new CountingValidator();
        SourcedLayer[] mods = withMods
            ? [ModOf(Change(LayerOperation.Patch, Icons, """{ "id": "water_icon", "size": 32 }"""))]
            : [];

        var loaded = new ContentLoader(_folder.FullName, Bindings(), [check], mods).LoadWithMods();

        Assert.Empty(loaded.WithError);
        Assert.Equal(withMods ? 2 : 1, check.Runs);
    }

    private static string Schema(string table, string fields) =>
        $$"""
        {
          "type": "object",
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "{{table}}": { "type": "array", "items": {
              "type": "object", "additionalProperties": false,
              "properties": { "id": { "type": "string" }, {{fields}} } } }
          }
        }
        """;

    private static TableBinding ResourceBinding() => TableBinding.Of(
        Resources,
        ResourceData,
        new SchemaMigrations(1),
        (entry, _) => new ResourceRecord(entry.Value["weight"]?.GetValue<int>() ?? 0));

    private static TableBinding[] Bindings() =>
    [
        ResourceBinding(),
        TableBinding.Presentation(
            Icons,
            IconData,
            new SchemaMigrations(1),
            (entry, _) => new Icon(entry.Value["size"]!.GetValue<int>())),
    ];

    private static Icon IconOf(LoadedContent loaded, string textId)
    {
        var table = Assert.IsAssignableFrom<IContentTable<Icon>>(loaded.Presentation.Tables[Icons]);
        return table.Get(table.IdOf(textId));
    }

    private static SourcedLayer ModOf(params SourcedChange[] changes) => new(Mod, changes);

    private static SourcedChange Change(LayerOperation operation, string table, string entry)
    {
        Assert.True(JsoncReader.TryRead($"{Mod}.jsonc", entry, out var document, out var error), error?.ToString());
        return new SourcedChange(table, operation, new ContentFile($"{Mod}.jsonc", document), string.Empty);
    }

    private LoadedContent Load(params SourcedLayer[] mods) =>
        new ContentLoader(_folder.FullName, Bindings(), [], mods).LoadWithMods();

    private ContentLoadException Failure() => Assert.Throws<ContentLoadException>(() => Load());

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);

    private void Write(string relative, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(relative))!);
        File.WriteAllText(PathOf(relative), text);
    }

    private sealed record ResourceRecord(int Weight) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(Weight);
    }

    // Presentation data is never hashed, so its records need no canonical form.
    private sealed record Icon(int Size);

    private sealed record Camp : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(0);
    }

    private sealed class CountingValidator : ICrossValidator
    {
        public int Runs { get; private set; }

        public string Id => "icons_of_resources";

        public IReadOnlyList<string> Reads => [Resources, Icons];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            Runs++;
            return [];
        }
    }
}
