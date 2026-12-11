using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>
/// Cost of loading content (ADR-0007, question 6): synthetic tables of the size of the budget, together with the real
/// catalogue of resources of data/ (recursos-y-materiales 002). It times the machine, so it is explicit and the normal
/// run leaves it out. Build in Release and run the test executable once per method, so that its first round
/// is the first load of the process, as at startup:
/// <c>-explicit only -method TheGrass.Simulation.Tests.Content.ContentLoaderPerformanceTests.&lt;name&gt; -showLiveOutput</c>.
/// </summary>
public sealed class ContentLoaderPerformanceTests(ITestOutputHelper output) : IDisposable
{
    private const string Mod = "mod_synthetic";
    // Not "resources", which is the name and the folder of the real catalogue.
    private const string Materials = "materials";
    private const string Recipes = "recipes";
    private const string MaterialData = "materials/materials.jsonc";
    private const string RecipeData = "processes/recipes.jsonc";

    private static readonly string[] CatalogueFolders = ["resources", "world/substrates"];

    // From the acceptance criteria of the story: 1,000 entries and a mod with 1,000 changes.
    private const int EntriesPerTable = 500;
    private const int AddedPerTable = 250;
    private const int PatchedPerTable = 250;
    private const double MaximumBaseMilliseconds = 2_000;
    private const double MaximumModMilliseconds = 500;

    private const int Rounds = 7;
    private const int RecipeKinds = 4;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-load-cost-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-RC022-1
    [Fact(Explicit = true)]
    public void BaseGame_PlainSchema() => MeasureBaseGame(branched: false);

    // CA-RC022-1: every branch of a schema is judged for every value.
    [Fact(Explicit = true)]
    public void BaseGame_BranchedSchema() => MeasureBaseGame(branched: true);

    // CA-RC022-2
    [Fact(Explicit = true)]
    public void Mod_PlainSchema() => MeasureMods(1, branched: false);

    // CA-RC022-2
    [Fact(Explicit = true)]
    public void Mod_BranchedSchema() => MeasureMods(1, branched: true);

    // TD-120: what each mod adds when several are loaded (story 031).
    [Fact(Explicit = true)]
    public void TwoMods_PlainSchema() => MeasureMods(2, branched: false);

    [Fact(Explicit = true)]
    public void TwoMods_BranchedSchema() => MeasureMods(2, branched: true);

    [Fact(Explicit = true)]
    public void FiveMods_PlainSchema() => MeasureMods(5, branched: false);

    [Fact(Explicit = true)]
    public void FiveMods_BranchedSchema() => MeasureMods(5, branched: true);

    [Fact(Explicit = true)]
    public void TenMods_PlainSchema() => MeasureMods(10, branched: false);

    [Fact(Explicit = true)]
    public void TenMods_BranchedSchema() => MeasureMods(10, branched: true);

    private void MeasureBaseGame(bool branched)
    {
        WriteBaseGame(branched);

        var rounds = Enumerable.Range(0, Rounds)
            .Select(_ => Time(() => Loader([]).Load()).Milliseconds)
            .ToList();

        // After the rounds, so that the first one stays the first load of the process.
        Assert.Contains(ResourceCatalogBinding.Name, Loader([]).Load().Tables.Keys);
        Report($"base game, {2 * EntriesPerTable} entries, branched {branched}", rounds);
        Assert.True(rounds.Max() < MaximumBaseMilliseconds, $"slowest load: {rounds.Max():F0} ms");
    }

    private void MeasureMods(int count, bool branched)
    {
        WriteBaseGame(branched);
        var mods = Enumerable.Range(0, count).Select(ModSources).ToList();

        var without = new List<double>();
        var added = new List<double>();
        for (var round = 0; round < Rounds; round++)
        {
            var (baseLoad, _) = Time(() => Loader([]).LoadWithMods());

            // The files of the mods are read inside the measure: it is part of what they cost.
            var (modded, loaded) = Time(() => Loader([.. mods.Select((files, index) => ReadMod(index, files))]).LoadWithMods());

            Assert.Empty(loaded.WithError.SelectMany(layer => layer.Errors).Take(5));
            without.Add(baseLoad);
            added.Add(modded - baseLoad);
        }

        var perMod = added.Select(milliseconds => milliseconds / count).ToList();
        var changes = 2 * (AddedPerTable + PatchedPerTable);
        Report($"load without mods, branched {branched}", without);
        Report($"added by {count} mods of {changes} changes each, branched {branched}", added);
        Report($"added per mod ({count} mods), branched {branched}", perMod);

        // Judged with the first load, as at startup (decision of 2026-12-05).
        Assert.True(perMod[0] < MaximumModMilliseconds, $"first load, per mod: {perMod[0]:F0} ms");
    }

    // Each mod adds its own entries and patches a different slice of the base game.
    private static ModSource[] ModSources(int index) =>
    [
        ModFile(Materials, index, MaterialChanges(index)),
        ModFile(Recipes, index, RecipeChanges(index)),
    ];

    private static (double Milliseconds, T Result) Time<T>(Func<T> load)
    {
        var start = Stopwatch.GetTimestamp();
        var result = load();
        return (Stopwatch.GetElapsedTime(start).TotalMilliseconds, result);
    }

    private void Report(string measure, IReadOnlyList<double> rounds)
    {
        var later = rounds.Skip(1).Order().ToList();
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"{measure}: first {rounds[0]:F1} ms; later median {later[later.Count / 2]:F1} ms, min {later[0]:F1}, max {later[^1]:F1}"));
    }

    private void WriteBaseGame(bool branched)
    {
        Write("materials/materials.schema.json", Schema(Materials, MaterialFields(branched), string.Empty));
        Write("processes/recipes.schema.json", Schema(Recipes, RecipeFields, branched ? RecipeBranches() : string.Empty));
        Write(MaterialData, DataFile(Materials, Enumerable.Range(0, EntriesPerTable).Select(Material)));
        Write(RecipeData, DataFile(Recipes, Enumerable.Range(0, EntriesPerTable).Select(Recipe)));
        CopyCatalogue();
    }

    private void CopyCatalogue()
    {
        var data = DataFolderTests.Find();
        foreach (var folder in CatalogueFolders)
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(data, folder)))
            {
                Write(Path.GetRelativePath(data, file), File.ReadAllText(file));
            }
        }
    }

    private static string Material(int index) =>
        $$"""{ "id": "resource_{{index}}", "mass_kg": 2.5, "stacked": {{index % 50}}, "tags": ["a", "b"] }""";

    private static string Recipe(int index) =>
        $$"""
        { "id": "recipe_{{index}}", "type": "type_{{index % RecipeKinds}}", "datum_{{index % RecipeKinds}}": 3,
          "inputs": [ { "resource": "resource_{{index}}", "mass_kg": 1.25 },
                       { "resource": "resource_{{(index + 1) % EntriesPerTable}}", "mass_kg": 0.5 } ] }
        """;

    private static IEnumerable<int> AddedIds(int mod) =>
        Enumerable.Range(EntriesPerTable + (mod * AddedPerTable), AddedPerTable);

    private static IEnumerable<int> PatchedIds(int mod) =>
        Enumerable.Range(mod * PatchedPerTable, PatchedPerTable).Select(id => id % EntriesPerTable);

    private static IEnumerable<(LayerOperation Operation, string Entry)> MaterialChanges(int mod) =>
        AddedIds(mod)
            .Select(id => (LayerOperation.Add, Material(id)))
            .Concat(PatchedIds(mod)
                .Select(id => (LayerOperation.Patch, $$"""{ "id": "resource_{{id}}", "mass_kg": 3 }""")));

    // The first mod adds resource_<EntriesPerTable>, which every patched recipe asks for.
    private static IEnumerable<(LayerOperation Operation, string Entry)> RecipeChanges(int mod) =>
        AddedIds(mod)
            .Select(id => (LayerOperation.Add, Recipe(id % EntriesPerTable)
                .Replace($"recipe_{id % EntriesPerTable}\"", $"recipe_{id}\"", StringComparison.Ordinal)))
            .Concat(PatchedIds(mod).Select(id => (
                LayerOperation.Patch,
                $$"""{ "id": "recipe_{{id}}", "inputs": [ { "resource": "resource_{{EntriesPerTable}}", "mass_kg": 2 } ] }""")));

    private static string MaterialFields(bool branched)
    {
        var stack = branched
            ? """{ "anyOf": [ { "type": "integer", "maximum": 9 }, { "type": "integer", "minimum": 10 } ] }"""
            : """{ "type": "integer" }""";
        return $$"""
            "mass_kg": { "type": "number", "minimum": 0 },
            "stacked": {{stack}},
            "tags": { "type": "array", "items": { "type": "string" } }
            """;
    }

    private const string RecipeFields =
        """
        "type": { "type": "string" },
        "datum_0": { "type": "integer" }, "datum_1": { "type": "integer" },
        "datum_2": { "type": "integer" }, "datum_3": { "type": "integer" },
        "inputs": { "type": "array", "items": {
          "type": "object", "additionalProperties": false, "required": ["resource", "mass_kg"],
          "properties": { "resource": { "type": "string", "x-ref": "materials" }, "mass_kg": { "type": "number" } } } }
        """;

    // One branch per kind of recipe, each asking for its own key.
    private static string RecipeBranches()
    {
        var branches = Enumerable.Range(0, RecipeKinds).Select(kind =>
            $$"""{ "properties": { "type": { "const": "type_{{kind}}" } }, "required": ["type", "datum_{{kind}}"] }""");
        return $", \"oneOf\": [ {string.Join(", ", branches)} ]";
    }

    private static string Schema(string table, string fields, string branches) =>
        $$"""
        {
          "type": "object",
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "{{table}}": { "type": "array", "items": {
              "type": "object", "additionalProperties": false, "required": ["id"],
              "properties": { "id": { "type": "string" }, {{fields}} }{{branches}} } }
          }
        }
        """;

    private static string DataFile(string table, IEnumerable<string> entries) =>
        $$"""
        { "$schema": "{{table}}.schema.json", "schema_version": 1,
          "{{table}}": [
            {{string.Join(",\n", entries)}}
          ] }
        """;

    private static ModSource ModFile(string table, int mod, IEnumerable<(LayerOperation Operation, string Entry)> changes)
    {
        var list = changes.ToList();
        var text = new StringBuilder("[\n").AppendJoin(",\n", list.Select(change => change.Entry)).Append("\n]");
        return new ModSource(table, $"{Mod}_{mod}_{table}.jsonc", text.ToString(), [.. list.Select(change => change.Operation)]);
    }

    private static SourcedLayer ReadMod(int mod, ModSource[] files) =>
        new($"{Mod}_{mod}", [.. files.SelectMany(source =>
        {
            Assert.True(JsoncReader.TryRead(source.File, source.Text, out var document, out var error), error?.ToString());
            var file = new ContentFile(source.File, document);
            return source.Operations.Select((operation, index) => new SourcedChange(
                source.Table, operation, file, string.Create(CultureInfo.InvariantCulture, $"/{index}")));
        })]);

    private ContentLoader Loader(SourcedLayer[] mods)
    {
        TableBinding[] tables =
        [
            TableBinding.Of(Materials, MaterialData, new SchemaMigrations(1), BuildMaterial),
            TableBinding.Of(Recipes, RecipeData, new SchemaMigrations(1), BuildRecipe),
            SubstrateBinding.Table,
            .. ResourceCatalogBinding.Tables,
            ResourceCatalogBinding.ReturnForms,
        ];
        return new ContentLoader(_folder.FullName, tables, [new ResourceCrossValidator()], mods);
    }

    private static MassRecord BuildMaterial(SourceEntry entry, ICollection<ContentError> errors) =>
        new(MassAt(entry, $"{entry.EntryPointer}/mass_kg", errors));

    private static MassRecord BuildRecipe(SourceEntry entry, ICollection<ContentError> errors)
    {
        var inputs = entry.Value["inputs"]!.AsArray();
        var total = Enumerable.Range(0, inputs.Count)
            .Sum(index => MassAt(entry, $"{entry.EntryPointer}/inputs/{index}/mass_kg", errors).Grams);
        return new MassRecord(new Mass(total));
    }

    private static Mass MassAt(SourceEntry entry, string pointer, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryMass(pointer, out var mass, out var error))
        {
            errors.Add(error);
        }

        return mass;
    }

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private sealed record ModSource(string Table, string File, string Text, IReadOnlyList<LayerOperation> Operations);

    private sealed record MassRecord(Mass Mass) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(Mass.Grams);
    }
}
