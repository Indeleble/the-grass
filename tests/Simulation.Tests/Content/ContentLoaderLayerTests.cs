using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public sealed class ContentLoaderLayerTests : IDisposable
{
    private const string ModA = "mod_a";
    private const string ModB = "mod_b";
    private const string Resources = "resources";
    private const string Recipes = "recipes";
    private const string ResourceData = "resources/resources.jsonc";
    private const string ResourceSchema = "resources/resources.schema.json";
    private const string RecipeData = "processes/recipes.jsonc";
    private const string RecipeSchema = "processes/recipes.schema.json";
    private const long HeaviestGrams = 100_000;

    private const string BaseResources = """
        { "$schema": "resources.schema.json", "schema_version": 1,
          "resources": [
            { "id": "firewood", "mass_kg": 2.5 },
            { "id": "water", "mass_kg": 1 }
          ] }
        """;

    private const string BaseRecipes = """
        { "$schema": "recipes.schema.json", "schema_version": 1,
          "recipes": [ { "id": "bread", "input": "water" } ] }
        """;

    private const string ResourceFields = """ "mass_kg": { "type": "number" } """;
    private const string RecipeFields = """ "input": { "type": "string", "x-ref": "resources" } """;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-layers-");

    public ContentLoaderLayerTests()
    {
        Write(ResourceData, BaseResources);
        Write(ResourceSchema, Schema(Resources, ResourceFields));
        Write(RecipeData, BaseRecipes);
        Write(RecipeSchema, Schema(Recipes, RecipeFields));
    }

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-RC021-1
    [Fact]
    public void LoadWithMods_ModThatBreaksAReference_IsLeftOutAndTheRestApplies()
    {
        var broken = Mod(
            ModA,
            Add(ModA, Resources, """{ "id": "mud", "mass_kg": 3 }"""),
            Add(ModA, Recipes, """{ "id": "soup", "input": "nothing" }"""));
        var good = Mod(
            ModB,
            Add(ModB, Resources, """{ "id": "millet", "mass_kg": 4 }"""),
            Add(ModB, Recipes, """{ "id": "porridge", "input": "millet" }"""));

        var loaded = Load(broken, good);

        var rejected = Assert.Single(loaded.WithError);
        Assert.Equal(ModA, rejected.Origin);
        var error = Assert.Single(rejected.Errors);
        Assert.Equal((ModA, null, "recipes.soup.input"), (error.File, error.Line, error.Key));
        Assert.False(Has(ResourceTable(loaded), "mud"));
        Assert.False(Has(RecipeTable(loaded), "soup"));
        var recipes = RecipeTable(loaded);
        Assert.Equal("millet", recipes.Get(recipes.IdOf("porridge")).Input);
        Assert.Equal("water", recipes.Get(recipes.IdOf("bread")).Input);
        Assert.Equal(ModB, recipes.OriginOf(recipes.IdOf("porridge")));
        Assert.Equal(ContentLoader.BaseOrigin, recipes.OriginOf(recipes.IdOf("bread")));
    }

    // CA-RC021-1: a patch of one table is judged against the others too.
    [Fact]
    public void LoadWithMods_PatchThatBreaksAReference_LeavesTheBaseGameAsItWas()
    {
        var broken = Mod(ModA, Patch(ModA, Recipes, """{ "id": "bread", "input": "nothing" }"""));

        var loaded = Load(broken);

        Assert.Equal([ModA], loaded.WithError.Select(layer => layer.Origin));
        Assert.Equal(BaseHash(), loaded.Content.Hash);
    }

    // CA-RC021-1: the cross checks read the composed tables.
    [Fact]
    public void LoadWithMods_ModThatBreaksACrossCheck_IsLeftOut()
    {
        var heavy = Mod(ModA, Patch(ModA, Resources, """{ "id": "firewood", "mass_kg": 101 }"""));
        var light = Mod(ModB, Patch(ModB, Resources, """{ "id": "water", "mass_kg": 100 }"""));

        var loaded = Loader([heavy, light], new MaximumMass()).LoadWithMods();

        var rejected = Assert.Single(loaded.WithError);
        Assert.Equal(ModA, rejected.Origin);
        var error = Assert.Single(rejected.Errors);
        Assert.Equal((ModA, null, MaximumMass.Reason), (error.File, error.Line, error.Reason));
        var resources = ResourceTable(loaded);
        Assert.Equal(new Mass(2_500), resources.Get(resources.IdOf("firewood")).Mass);
        Assert.Equal(new Mass(HeaviestGrams), resources.Get(resources.IdOf("water")).Mass);
        Assert.Equal(ModB, resources.OriginOf(resources.IdOf("water")));
    }

    // CA-RC021-1: an entry that breaks its schema is reported where the mod wrote it (ADR-0007, question 1).
    [Fact]
    public void LoadWithMods_ModEntryThatBreaksItsSchema_NamesItsFileAndLine()
    {
        var bad = Mod(ModA, Add(ModA, Resources, """
            { "id": "millet",
              "mass_kg": "much" }
            """));

        var loaded = Load(bad);

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.Equal(($"{ModA}.jsonc", 2, "resources.millet.mass_kg"), (error.File, error.Line, error.Key));
    }

    // CA-RC021-1: invalid base data blocks the game, with or without mods.
    [Fact]
    public void LoadWithMods_InvalidBaseGame_Throws()
    {
        Write(RecipeData, BaseRecipes.Replace("\"water\"", "\"nothing\"", StringComparison.Ordinal));
        var repair = Mod(ModA, Add(ModA, Resources, """{ "id": "nothing", "mass_kg": 1 }"""));

        var failure = Assert.Throws<ContentLoadException>(() => Load(repair));

        var error = Assert.Single(failure.Errors);
        Assert.Equal((RecipeData, 2), (error.File, error.Line));
    }

    // CA-RC021-1: the loader compiles each schema again for every mod, also one with an id of its own.
    [Fact]
    public void LoadWithMods_SchemaWithAnId_AppliesOneModAfterAnother()
    {
        var schema = Schema(Recipes, RecipeFields).Replace(
            "\"type\": \"object\",\n",
            "\"$id\": \"https://thegrass.test/recipes_with_mods\", \"type\": \"object\",\n",
            StringComparison.Ordinal);
        Assert.Contains("$id\": \"https", schema, StringComparison.Ordinal);
        Write(RecipeSchema, schema);
        var first = Mod(ModA, Add(ModA, Recipes, """{ "id": "soup", "input": "water" }"""));
        var broken = Mod("mod_c", Add("mod_c", Recipes, """{ "id": "te", "input": "nothing" }"""));
        var second = Mod(ModB, Add(ModB, Recipes, """{ "id": "porridge", "input": "firewood" }"""));

        var loaded = Load(first, broken, second);
        var again = Load(first, broken, second);

        Assert.Equal(["mod_c"], loaded.WithError.Select(layer => layer.Origin));
        Assert.True(Has(RecipeTable(loaded), "porridge"));
        Assert.Equal(loaded.Content.Hash, again.Content.Hash);
    }

    // CA-RC021-2
    [Theory]
    [InlineData(LayerOperation.Add, """{ "id": "millet", "mass_kg": 0.0005 }""", "resources.millet.mass_kg")]
    [InlineData(LayerOperation.Patch, """{ "id": "firewood", "mass_kg": 2.5001 }""", "resources.firewood.mass_kg")]
    public void LoadWithMods_QuantityThatIsNotExact_PutsTheModInError(LayerOperation operation, string entry, string key)
    {
        var loaded = Load(Mod(ModA, Change(ModA, operation, Resources, entry)));

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.Equal((ModA, null, key), (error.File, error.Line, error.Key));
        Assert.Equal("not a multiple of the minimum unit", error.Reason);
        Assert.Equal(BaseHash(), loaded.Content.Hash);
    }

    // CA-RC021-2: the schema of the fixture lets any text through as an id.
    [Fact]
    public void LoadWithMods_MalformedIdThatTheSchemaLetsThrough_PutsTheModInError()
    {
        var malformed = Mod(ModA, Add(ModA, Resources, """{ "id": "Leña", "mass_kg": 1 }"""));
        var good = Mod(ModB, Add(ModB, Resources, """{ "id": "millet", "mass_kg": 4 }"""));

        var loaded = Load(malformed, good);

        var rejected = Assert.Single(loaded.WithError);
        Assert.Equal(ModA, rejected.Origin);
        var error = Assert.Single(rejected.Errors);
        Assert.Equal((ModA, null), (error.File, error.Line));
        Assert.Contains("Leña", error.Reason, StringComparison.Ordinal);
        Assert.True(Has(ResourceTable(loaded), "millet"));
    }

    // CA-RC021-3
    [Fact]
    public void LoadWithMods_SameModsInAnotherOrder_GivesAnotherHash()
    {
        var first = Mod(ModA, Add(ModA, Resources, """{ "id": "mud", "mass_kg": 3 }"""));
        var second = Mod(ModB, Add(ModB, Resources, """{ "id": "millet", "mass_kg": 4 }"""));

        var forward = Load(first, second);
        var backward = Load(second, first);

        Assert.Empty(forward.WithError.Concat(backward.WithError));
        Assert.NotEqual(forward.Content.Hash, backward.Content.Hash);
    }

    // CA-RC021-3: the compound hash of the typed model and the load order.
    [Fact]
    public void LoadWithMods_AcceptedMod_GivesTheCompoundHashOfTheComposedModel()
    {
        var expected = new Dictionary<string, object>
        {
            [Resources] = new ContentTable<ResourceRecord>(
            [
                new ContentEntry<ResourceRecord>("firewood", new ResourceRecord(new Mass(2_500)), ContentLoader.BaseOrigin),
                new ContentEntry<ResourceRecord>("water", new ResourceRecord(new Mass(1_000)), ContentLoader.BaseOrigin),
                new ContentEntry<ResourceRecord>("millet", new ResourceRecord(new Mass(4_000)), ModA),
            ]),
            [Recipes] = new ContentTable<RecipeRecord>(
                [new ContentEntry<RecipeRecord>("bread", new RecipeRecord("water"), ContentLoader.BaseOrigin)]),
        };

        var loaded = Load(Mod(ModA, Add(ModA, Resources, """{ "id": "millet", "mass_kg": 4 }""")));

        Assert.Equal(ContentSet.Create(expected, [ContentLoader.BaseOrigin, ModA]).Hash, loaded.Content.Hash);
    }

    // CA-RC021-3: without mods the content is that of the base game alone.
    [Fact]
    public void LoadWithMods_NoMods_GivesTheBaseGame()
    {
        var loaded = Load();

        Assert.Empty(loaded.WithError);
        Assert.Equal(Loader([]).Load().Hash, loaded.Content.Hash);
    }

    // CA-RC021-4: a schema that serves a file but cannot judge the entries of a layer.
    [Fact]
    public void LoadWithMods_SchemaThatCannotTakeLayers_NamesTheSchemaFile()
    {
        Write(ResourceSchema, """{ "type": "object" }""");
        var mod = Mod(ModA, Add(ModA, Resources, """{ "id": "millet", "mass_kg": 4 }"""));

        var failure = Assert.Throws<ContentLoadException>(() => Load(mod));

        var error = Assert.Single(failure.Errors);
        Assert.Equal(ResourceSchema, error.File);
        Assert.Contains(Resources, error.Reason, StringComparison.Ordinal);
    }

    // TD-119: it is a fault of the schema whether or not there are mods that could break the rule.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Load_ListRuleUnderARootCondition_NamesTheSchemaFileAndLine(bool withMods)
    {
        Write(ResourceSchema, Schema(Resources, ResourceFields).Replace(
            "\"properties\": {\n",
            "\"anyOf\": [ { \"properties\": { \"resources\": { \"maxItems\": 9 } } } ],\n\"properties\": {\n",
            StringComparison.Ordinal));
        SourcedLayer[] mods = withMods ? [Mod(ModA, Add(ModA, Resources, """{ "id": "millet", "mass_kg": 4 }"""))] : [];

        var failure = Assert.Throws<ContentLoadException>(() => Load(mods));

        var error = Assert.Single(failure.Errors);
        Assert.Equal((ResourceSchema, 3, "anyOf"), (error.File, error.Line, error.Key));
    }

    // CA-RC021-4
    [Theory]
    [InlineData("""{ "type": "object" }""")]
    [InlineData("""{ "properties": """)]
    [InlineData("""{ "properties": { "resources": { "items": { "type": 3 } } } }""")]
    public void TryBuild_UnusableSchemaWithAFile_NamesTheFile(string schema)
    {
        var table = new LayeredTable(Resources, schema, _ => new object(), ResourceSchema);
        var baseGame = Mod(ContentLoader.BaseOrigin);

        var built = LayerValidator.TryBuild([table], [baseGame], out _, out var withError);

        Assert.False(built);
        Assert.Equal(ResourceSchema, Assert.Single(Assert.Single(withError).Errors).File);
    }

    // CA-RC021-5 (TD-094)
    [Theory]
    [InlineData(LayerOperation.Add)]
    [InlineData(LayerOperation.Patch)]
    public void LoadWithMods_ChangeWithoutIdThatTheSchemaLetsThrough_NamesItsLine(LayerOperation operation)
    {
        Write(ResourceSchema, """{ "type": "object", "properties": { "resources": { "items": { } } } }""");
        var file = File(ModA, """
            [
              { "id": "millet", "mass_kg": 4 },
              { "mass_kg": 4 }
            ]
            """);
        var mod = Mod(
            ModA,
            new SourcedChange(Resources, LayerOperation.Add, file, "/0"),
            new SourcedChange(Resources, operation, file, "/1"));

        var loaded = Load(mod);

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.Equal(($"{ModA}.jsonc", 3), (error.File, error.Line));
    }

    // CA-RC021-5 (TD-094): the composer has no lines, so it tells which change of the layer it is.
    [Fact]
    public void TryCompose_ChangesWithoutId_NamesThePositionOfEach()
    {
        var layer = new ContentLayer(ModA,
        [
            new ContentChange(LayerOperation.Add, new JsonObject { ["id"] = "millet" }),
            new ContentChange(LayerOperation.Add, []),
            new ContentChange(LayerOperation.Patch, new JsonObject { ["id"] = 7 }),
        ]);

        Assert.False(LayerComposer.TryCompose([layer], out _, out var errors));

        Assert.Equal(
            [
                "'add' in layer 'mod_a', change 2: the entry needs a non-empty text 'id'",
                "'patch' in layer 'mod_a', change 3: the entry needs a non-empty text 'id'",
            ],
            errors.Select(error => error.Reason));
    }

    // CA-RC021-1: a bare entry may use the whole depth a file is read with; the list and the root it
    // is later put into do not fit in it. Whatever happens to the mod, the load goes on.
    [Theory]
    [InlineData(61, false)]
    [InlineData(62, true)]
    [InlineData(63, true)]
    public void LoadWithMods_DeeplyNestedModEntry_NeverBreaksTheLoad(int nestedLists, bool leftOut)
    {
        Write(ResourceSchema, Schema(Resources, ResourceFields + """, "extra": {} """));
        var nested = new string('[', nestedLists) + new string(']', nestedLists);
        var deep = Mod(ModA, Add(ModA, Resources, $$"""{ "id": "mud", "mass_kg": 3, "extra": {{nested}} }"""));
        var good = Mod(ModB, Add(ModB, Resources, """{ "id": "millet", "mass_kg": 4 }"""));

        var loaded = Load(deep, good);

        Assert.Equal(leftOut ? [ModA] : [], loaded.WithError.Select(layer => layer.Origin));
        Assert.All(loaded.WithError, layer => Assert.NotEmpty(layer.Errors));
        Assert.Equal(!leftOut, Has(ResourceTable(loaded), "mud"));
        Assert.True(Has(ResourceTable(loaded), "millet"));
    }

    // Determinism
    [Fact]
    public void LoadWithMods_SameModsTwice_GivesTheSameErrorsAndHash()
    {
        SourcedLayer[] mods =
        [
            Mod(ModA, Add(ModA, Recipes, """{ "id": "soup", "input": "nothing" }"""), Add(ModA, Recipes, """{ "id": "te", "input": "no" }""")),
            Mod(ModB, Add(ModB, Resources, """{ "id": "millet", "mass_kg": 4 }""")),
        ];

        var first = Load(mods);
        var second = Load(mods);

        Assert.Equal(Describe(first), Describe(second));
        Assert.Equal(first.Content.Hash, second.Content.Hash);
    }

    private static IEnumerable<string> Describe(LoadedContent loaded) =>
        loaded.WithError.SelectMany(layer => layer.Errors.Select(error => $"{layer.Origin} {error}"));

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

    private static TableBinding[] Bindings() =>
    [
        TableBinding.Of(Resources, ResourceData, new SchemaMigrations(1), BuildResource),
        TableBinding.Of(
            Recipes,
            RecipeData,
            new SchemaMigrations(1),
            (entry, _) => new RecipeRecord(entry.Value["input"]!.GetValue<string>())),
    ];

    private static ResourceRecord BuildResource(SourceEntry entry, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryMass($"{entry.EntryPointer}/mass_kg", out var mass, out var error))
        {
            errors.Add(error);
        }

        return new ResourceRecord(mass);
    }

    private static IContentTable<ResourceRecord> ResourceTable(LoadedContent loaded) =>
        Assert.IsAssignableFrom<IContentTable<ResourceRecord>>(loaded.Content.Tables[Resources]);

    private static IContentTable<RecipeRecord> RecipeTable(LoadedContent loaded) =>
        Assert.IsAssignableFrom<IContentTable<RecipeRecord>>(loaded.Content.Tables[Recipes]);

    private static bool Has<T>(IContentTable<T> table, string textId) =>
        Record.Exception(() => table.IdOf(textId)) is null;

    private static SourcedLayer Mod(string origin, params SourcedChange[] changes) => new(origin, changes);

    private static SourcedChange Add(string origin, string table, string entry) =>
        Change(origin, LayerOperation.Add, table, entry);

    private static SourcedChange Patch(string origin, string table, string entry) =>
        Change(origin, LayerOperation.Patch, table, entry);

    // A file of a mod is here one bare entry; how a mod writes its files is story 014.
    private static SourcedChange Change(string origin, LayerOperation operation, string table, string entry) =>
        new(table, operation, File(origin, entry), string.Empty);

    private static ContentFile File(string origin, string text)
    {
        Assert.True(JsoncReader.TryRead($"{origin}.jsonc", text, out var document, out var error), error?.ToString());
        return new ContentFile($"{origin}.jsonc", document);
    }

    private ContentLoader Loader(SourcedLayer[] mods, params ICrossValidator[] validators) =>
        new(_folder.FullName, Bindings(), validators, mods);

    private LoadedContent Load(params SourcedLayer[] mods) => Loader(mods).LoadWithMods();

    private string BaseHash() => Loader([]).Load().Hash;

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, text);
    }

    private sealed record ResourceRecord(Mass Mass) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(Mass.Grams);
    }

    private sealed record RecipeRecord(string Input) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteText(Input);
    }

    /// <summary>No resource of the composed table may be heavier than the fixture allows.</summary>
    private sealed class MaximumMass : ICrossValidator
    {
        public const string Reason = "too_much heavy";

        public string Id => "mass_max";

        public IReadOnlyList<string> Reads => [Resources];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[Resources];
            var list = data.Document.Root![Resources]!.AsArray();
            return from index in Enumerable.Range(0, list.Count)
                   where list[index]!["mass_kg"]!.GetValue<double>() > HeaviestGrams / 1_000.0
                   let line = data.Document.LineOf($"/{Resources}/{index}/mass_kg")
                   select new ContentError(data.File, line, Resources, Reason);
        }
    }
}
