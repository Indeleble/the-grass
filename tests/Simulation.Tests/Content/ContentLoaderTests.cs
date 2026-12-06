using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public sealed class ContentLoaderTests : IDisposable
{
    private const string Resources = "resources";
    private const string Recipes = "recipes";
    private const string ResourceData = "resources/resources.jsonc";
    private const string ResourceSchema = "resources/resources.schema.json";
    private const string RecipeData = "processes/recipes.jsonc";
    private const string RecipeSchema = "processes/recipes.schema.json";

    private const string ValidResources = """
        { "$schema": "resources.schema.json", "schema_version": 1,
          "resources": [
            { "id": "firewood", "mass_kg": 2.5 },
            { "id": "water", "mass_kg": 1 }
          ] }
        """;

    private const string CommentedResources = """
        // The base resources.
        { "$schema": "resources.schema.json", "schema_version": 1,
          "resources": [
            /* wood */
            { "id": "firewood", "mass_kg": 2.5, }, // trailing comma
            { "id": "water", "mass_kg": 1 },
          ],
        }
        """;

    private const string ValidRecipes = """
        { "$schema": "recipes.schema.json", "schema_version": 1,
          "recipes": [ { "id": "bread", "input": "water" } ] }
        """;

    private const string ResourceFields = """ "mass_kg": { "type": "number" } """;
    private const string RecipeFields = """ "input": { "type": "string", "x-ref": "resources" } """;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-content-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-RC011-1
    [Fact]
    public void Load_TwoTablesWithAReference_GivesTheTypedTables()
    {
        WriteValidContent();

        var content = Load();

        var resources = Assert.IsAssignableFrom<IContentTable<ResourceRecord>>(content.Tables[Resources]);
        var recipes = Assert.IsAssignableFrom<IContentTable<RecipeRecord>>(content.Tables[Recipes]);
        Assert.Equal(new Mass(2500), resources.Get(resources.IdOf("firewood")).Mass);
        Assert.Equal("water", recipes.Get(recipes.IdOf("bread")).Input);
        Assert.Equal(ContentLoader.BaseOrigin, recipes.OriginOf(recipes.IdOf("bread")));
    }

    // CA-RC011-1: the hash is the compound one, with the base game as the only layer.
    [Fact]
    public void Load_ValidContent_GivesTheCompoundHashOfTheTypedModel()
    {
        WriteValidContent();
        var expected = new Dictionary<string, object>
        {
            [Resources] = new ContentTable<ResourceRecord>(
            [
                new ContentEntry<ResourceRecord>("firewood", new ResourceRecord(new Mass(2500)), ContentLoader.BaseOrigin),
                new ContentEntry<ResourceRecord>("water", new ResourceRecord(new Mass(1000)), ContentLoader.BaseOrigin),
            ]),
            [Recipes] = new ContentTable<RecipeRecord>(
                [new ContentEntry<RecipeRecord>("bread", new RecipeRecord("water"), ContentLoader.BaseOrigin)]),
        };

        var content = Load();

        Assert.Equal(ContentSet.Create(expected, [ContentLoader.BaseOrigin]).Hash, content.Hash);
    }

    // CA-RC011-1: references between tables are checked on load.
    [Fact]
    public void Load_BrokenReference_IsAnError()
    {
        WriteValidContent();
        Write(RecipeData, ValidRecipes.Replace("\"water\"", "\"wheat\"", StringComparison.Ordinal));

        Assert.Equal(["processes/recipes.jsonc:2 recipes.bread.input"], Places(Failure()));
    }

    // CA-RC011-1: and so are the cross checks.
    [Fact]
    public void Load_CrossValidatorThatFails_IsAnError()
    {
        WriteValidContent();

        var failure = Assert.Throws<ContentLoadException>(() => Loader(Bindings(), [new Rejection()]).Load());

        Assert.Equal(Rejection.Reason, Assert.Single(failure.Errors).Reason);
    }

    // CA-RC011-1: a file with a byte order mark reads like any other.
    [Fact]
    public void Load_FilesWithAByteOrderMark_AreRead()
    {
        WriteValidContent();
        var plain = Load().Hash;
        var withMark = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        Write(ResourceData, ValidResources, withMark);
        Write(ResourceSchema, Schema(Resources, ResourceFields), withMark);

        Assert.Equal(plain, Load().Hash);
    }

    // CA-RC011-1: an older file is migrated before it is validated.
    [Fact]
    public void Load_FileOfAnEarlierSchemaVersion_IsMigratedBeforeValidation()
    {
        WriteValidContent();
        var current = Load().Hash;
        Write(ResourceData, ValidResources.Replace("mass_kg", "weight_kg", StringComparison.Ordinal));
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, tree =>
        {
            foreach (var entry in tree[Resources]!.AsArray().Select(node => node!.AsObject()))
            {
                var mass = entry["weight_kg"]!.DeepClone();
                entry.Remove("weight_kg");
                entry["mass_kg"] = mass;
            }
        });

        var content = Loader(Bindings(migrations)).Load();

        Assert.Equal(current, content.Hash);
    }

    // CA-RC011-2
    [Fact]
    public void Load_CommentsAddedAndRemoved_GivesTheSameHash()
    {
        WriteValidContent();
        var plain = Load().Hash;
        Write(ResourceData, CommentedResources);

        Assert.Equal(plain, Load().Hash);
    }

    // CA-RC011-2: two separate loaders over the same files.
    [Fact]
    public void Load_Twice_GivesTheSameHash()
    {
        WriteValidContent();

        Assert.Equal(Load().Hash, Load().Hash);
    }

    // CA-RC011-2: the hash is not blind to the content.
    [Fact]
    public void Load_ChangedValue_GivesAnotherHash()
    {
        WriteValidContent();
        var before = Load().Hash;
        Write(ResourceData, ValidResources.Replace("2.5", "2.501", StringComparison.Ordinal));

        Assert.NotEqual(before, Load().Hash);
    }

    // CA-RC011-3
    [Fact]
    public void Load_ErrorsInTwoFiles_ReportsBoth()
    {
        WriteValidContent();
        Write(ResourceData, ValidResources.Replace("2.5", "\"much\"", StringComparison.Ordinal));
        Write(RecipeData, ValidRecipes.Replace("\"bread\"", "7", StringComparison.Ordinal));

        Assert.Equal(
            ["processes/recipes.jsonc:2 recipes.0.id", "resources/resources.jsonc:3 resources.firewood.mass_kg"],
            Places(Failure()));
    }

    // CA-RC011-3: a file that cannot be read hides neither the other errors nor adds false ones.
    [Fact]
    public void Load_UnreadableFileAndErrorsInAnother_ReportsOnlyThose()
    {
        WriteValidContent();
        Write(ResourceData, "{");
        Write(RecipeData, ValidRecipes.Replace("\"water\"", "7", StringComparison.Ordinal));

        var errors = Failure().Errors;

        Assert.Equal([ResourceData, RecipeData], errors.Select(error => error.File));
        Assert.Equal("recipes.bread.input", errors[1].Key);
    }

    // CA-RC011-3
    [Theory]
    [InlineData(ResourceData)]
    [InlineData(ResourceSchema)]
    public void Load_AbsentFile_IsAnErrorAlongWithTheOthers(string absent)
    {
        WriteValidContent();
        File.Delete(PathOf(absent));
        Write(RecipeData, ValidRecipes.Replace("\"water\"", "7", StringComparison.Ordinal));

        var errors = Failure().Errors;

        Assert.Equal([absent, RecipeData], errors.Select(error => error.File));
        Assert.Equal("the file is missing", errors[0].Reason);
    }

    // CA-RC011-3
    [Fact]
    public void Load_FileThatCannotBeMigrated_IsAnErrorAlongWithTheOthers()
    {
        WriteValidContent();
        Write(ResourceData, ValidResources.Replace("\"schema_version\": 1", "\"schema_version\": 9", StringComparison.Ordinal));
        Write(RecipeData, ValidRecipes.Replace("\"water\"", "7", StringComparison.Ordinal));

        Assert.Equal(
            ["resources/resources.jsonc:1 schema_version", "processes/recipes.jsonc:2 recipes.bread.input"],
            Places(Failure()));
    }

    // CA-RC011-3: the schema errors name the schema file (story 019).
    [Fact]
    public void Load_SchemaWithAnInvalidExpression_NamesTheSchemaFile()
    {
        WriteValidContent();
        Write(RecipeSchema, Schema(Recipes, """ "input": { "type": "string", "pattern": "(" } """));

        Assert.Equal(RecipeSchema, Assert.Single(Failure().Errors).File);
    }

    // CA-RC011-3: what only typing finds is reported too, with its line, next to the errors of other files.
    [Fact]
    public void Load_QuantityThatIsNotExactAndErrorsInAnotherFile_ReportsBoth()
    {
        WriteValidContent();
        Write(ResourceData, ValidResources.Replace("2.5", "0.0005", StringComparison.Ordinal));
        Write(RecipeData, ValidRecipes.Replace("\"water\"", "7", StringComparison.Ordinal));

        Assert.Equal(
            ["processes/recipes.jsonc:2 recipes.bread.input", "resources/resources.jsonc:3 resources.firewood.mass_kg"],
            Places(Failure()));
    }

    // CA-RC011-3: a schema may not forbid it, and the typed table cannot hold it.
    [Fact]
    public void Load_RepeatedId_NamesTheLineOfTheSecond()
    {
        WriteValidContent();
        Write(ResourceData, ValidResources.Replace("\"id\": \"water\"", "\"id\": \"firewood\"", StringComparison.Ordinal));
        Write(RecipeData, ValidRecipes.Replace("\"water\"", "\"firewood\"", StringComparison.Ordinal));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal("resources/resources.jsonc:4 [resources.firewood.id] repeated ID", error.ToString());
    }

    // CA-RC011-3
    [Theory]
    [InlineData("""{ "mass_kg": 1 }""", "resources.0.id")]
    [InlineData("""{ "id": 7, "mass_kg": 1 }""", "resources.0.id")]
    [InlineData("""{ "id": "", "mass_kg": 1 }""", "resources.0.id")]
    [InlineData("7", "resources.0")]
    public void Load_EntryWithoutATextIdThatTheSchemaLetsThrough_IsAnError(string entry, string key)
    {
        WriteValidContent();
        Write(ResourceSchema, """{ "type": "object" }""");
        Write(ResourceData, $$"""{ "$schema": "x", "schema_version": 1, "resources": [ {{entry}} ] }""");
        Write(RecipeData, """{ "$schema": "x", "schema_version": 1, "recipes": [] }""");

        var error = Assert.Single(Failure().Errors);

        Assert.Equal(key, error.Key);
        Assert.Equal("the entry needs a non-empty text 'id'", error.Reason);
    }

    // CA-RC011-3
    [Fact]
    public void Load_FileWithoutTheListOfItsTable_IsAnError()
    {
        WriteValidContent();
        Write(RecipeData, """{ "$schema": "x", "schema_version": 1 }""");

        var error = Assert.Single(Failure().Errors);

        Assert.Equal($"{RecipeData}:1 [recipes] the table's entry list is missing", error.ToString());
    }

    // CA-RC011-3: an id the typed table rejects is an error of the file, not a crash.
    [Fact]
    public void Load_MalformedIdThatTheSchemaLetsThrough_IsAnError()
    {
        WriteValidContent();
        Write(ResourceData, ValidResources.Replace("\"firewood\"", "\"Leña\"", StringComparison.Ordinal));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal(ResourceData, error.File);
        Assert.Contains("Leña", error.Reason, StringComparison.Ordinal);
    }

    // CA-RC011-3: the cross checks and the references may not meet a table without its entry ids.
    [Theory]
    [InlineData("")]
    [InlineData(""", "resources": 7""")]
    [InlineData(""", "resources": [ 7 ]""")]
    [InlineData(""", "resources": [ { "mass_kg": 1 } ]""")]
    [InlineData(""", "resources": [ { "id": "water" }, { "id": "water" } ]""")]
    public void Load_TableWithoutItsEntryIdsThatTheSchemaLetsThrough_SkipsWhatDependsOnIt(string list)
    {
        WriteValidContent();
        Write(ResourceSchema, """{ "type": "object" }""");
        Write(ResourceData, $$"""{ "$schema": "x", "schema_version": 1 {{list}} }""");
        ICrossValidator[] validators = [new IdIndex("de_resources", Resources), new IdIndex("de_recipes", Recipes)];

        var failure = Assert.Throws<ContentLoadException>(() => Loader(Bindings(), validators).Load());

        Assert.Equal([ResourceData, "de_recipes"], failure.Errors.Select(error => error.File));
    }

    // CA-RC011-3: readable JSON that is no JSON Schema.
    [Theory]
    [InlineData("""{ "type": 5 }""")]
    [InlineData("""{ "type": "text" }""")]
    [InlineData("""{ "required": "id" }""")]
    [InlineData("""{ "properties": 5 }""")]
    [InlineData("""{ "properties": { "resources": { "minimum": "one" } } }""")]
    [InlineData("5")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Load_SchemaThatIsNotAJsonSchema_IsAnErrorOfItsFileAlongWithTheOthers(string schema)
    {
        WriteValidContent();
        Write(ResourceSchema, schema);
        Write(RecipeData, ValidRecipes.Replace("\"water\"", "7", StringComparison.Ordinal));

        var errors = Failure().Errors;

        Assert.Equal([RecipeData, ResourceSchema], errors.Select(error => error.File));
        Assert.StartsWith("the file is not a valid JSON Schema (", errors[1].Reason, StringComparison.Ordinal);
    }

    // CA-RC011-3: the fault of the schema does not wait for its data file to be readable.
    [Fact]
    public void Load_SchemaThatIsNotAJsonSchemaAndUnreadableData_ReportsBoth()
    {
        WriteValidContent();
        Write(ResourceSchema, """{ "type": 5 }""");
        Write(ResourceData, "{");

        Assert.Equal([ResourceData, ResourceSchema], Failure().Errors.Select(error => error.File));
    }

    // A bug of the builder is not an error of the content: it must keep its own exception.
    [Fact]
    public void Load_BuilderThatThrows_LetsItsExceptionThrough()
    {
        WriteValidContent();
        var bindings = new[]
        {
            Bindings()[0],
            TableBinding.Of<RecipeRecord>(
                Recipes, RecipeData, new SchemaMigrations(1), (_, _) => throw new ArgumentException("bug")),
        };

        var failure = Assert.Throws<ArgumentException>(() => Loader(bindings).Load());

        Assert.Equal("bug", failure.Message);
    }

    // CA-RC011-3: a file saved in another encoding must not load with its text silently altered.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Load_FileThatIsNotUtf8_IsAnError(bool withByteOrderMark)
    {
        WriteValidContent();
        byte[] mark = withByteOrderMark ? [0xEF, 0xBB, 0xBF] : [];
        // 'ñ' as a single byte, as Windows-1252 writes it, inside a comment.
        File.WriteAllBytes(
            PathOf(ResourceData), [.. mark, .. "// le"u8, 0xF1, .. "a\n"u8, .. Encoding.UTF8.GetBytes(ValidResources)]);

        var error = Assert.Single(Failure().Errors);

        Assert.Equal($"{ResourceData} [$] the file is not in UTF-8", error.ToString());
    }

    // CA-RC011-3
    [Fact]
    public void Load_Failure_ShowsEveryErrorInItsMessage()
    {
        WriteValidContent();
        File.Delete(PathOf(ResourceData));
        File.Delete(PathOf(RecipeData));

        var failure = Failure();

        Assert.All(failure.Errors, error => Assert.Contains(error.ToString(), failure.Message, StringComparison.Ordinal));
    }

    // Determinism: neither the order the files were created in nor that of the bindings.
    [Fact]
    public void Load_FilesAndBindingsInAnotherOrder_GivesTheSameHash()
    {
        WriteValidContent();
        var first = Load().Hash;
        _folder.Delete(recursive: true);
        _folder.Create();
        Write(RecipeSchema, Schema(Recipes, RecipeFields));
        Write(RecipeData, ValidRecipes);
        Write(ResourceSchema, Schema(Resources, ResourceFields));
        Write(ResourceData, ValidResources);

        var second = Loader(Bindings().Reverse().ToArray()).Load().Hash;

        Assert.Equal(first, second);
    }

    // Determinism
    [Fact]
    public void Load_BindingsInAnotherOrder_GivesTheSameErrorsInTheSameOrder()
    {
        WriteValidContent();
        File.Delete(PathOf(ResourceData));
        File.Delete(PathOf(RecipeData));

        var first = Failure();
        var second = Assert.Throws<ContentLoadException>(() => Loader(Bindings().Reverse().ToArray()).Load());

        Assert.Equal(first.Message, second.Message);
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

    private static TableBinding[] Bindings(SchemaMigrations? resourceMigrations = null) =>
    [
        TableBinding.Of(Resources, ResourceData, resourceMigrations ?? new SchemaMigrations(1), BuildResource),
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

    private static IEnumerable<string> Places(ContentLoadException failure) =>
        failure.Errors.Select(error => $"{error.File}:{error.Line} {error.Key}");

    private ContentLoader Loader(TableBinding[] bindings, ICrossValidator[]? validators = null) =>
        new(_folder.FullName, bindings, validators ?? []);

    private ContentSet Load() => Loader(Bindings()).Load();

    private ContentLoadException Failure() => Assert.Throws<ContentLoadException>(() => Load());

    private void WriteValidContent()
    {
        Write(ResourceData, ValidResources);
        Write(ResourceSchema, Schema(Resources, ResourceFields));
        Write(RecipeData, ValidRecipes);
        Write(RecipeSchema, Schema(Recipes, RecipeFields));
    }

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);

    private void Write(string relative, string text, Encoding? encoding = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(relative))!);
        File.WriteAllText(PathOf(relative), text, encoding ?? new UTF8Encoding(false));
    }

    private sealed record ResourceRecord(Mass Mass) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(Mass.Grams);
    }

    private sealed record RecipeRecord(string Input) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteText(Input);
    }

    /// <summary>Indexes a table by id, as a cross check would, and reports one error under its own id.</summary>
    private sealed class IdIndex(string id, string table) : ICrossValidator
    {
        public string Id => id;

        public IReadOnlyList<string> Reads => [table];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var entries = tables[table].Document.Root![table]!.AsArray()
                .ToDictionary(entry => entry!["id"]!.GetValue<string>());
            return [new ContentError(id, null, table, $"{entries.Count}")];
        }
    }

    private sealed class Rejection : ICrossValidator
    {
        public const string Reason = "rejected";

        public string Id => "rejection";

        public IReadOnlyList<string> Reads => [Resources, Recipes];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) =>
            [new ContentError(tables[Recipes].File, null, "recipes", Reason)];
    }
}
