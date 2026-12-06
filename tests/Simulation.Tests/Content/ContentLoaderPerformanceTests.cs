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
/// Cost of loading content (ADR-0007, question 6). It times the machine, so it is explicit and the normal
/// run leaves it out. Build in Release and run the test executable once per method, so that its first round
/// is the first load of the process, as at startup:
/// <c>-explicit only -method TheGrass.Simulation.Tests.Content.ContentLoaderPerformanceTests.&lt;name&gt; -showLiveOutput</c>.
/// </summary>
public sealed class ContentLoaderPerformanceTests(ITestOutputHelper output) : IDisposable
{
    private const string Mod = "mod_synthetic";
    private const string Resources = "resources";
    private const string Recipes = "recipes";
    private const string ResourceData = "resources/resources.jsonc";
    private const string RecipeData = "processes/recipes.jsonc";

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
    public void Mod_PlainSchema() => MeasureMod(branched: false);

    // CA-RC022-2
    [Fact(Explicit = true)]
    public void Mod_BranchedSchema() => MeasureMod(branched: true);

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

    private static void MeasureMods(int count, bool branched) =>
        throw new NotImplementedException($"{count} mods, branched {branched}");

    private void MeasureBaseGame(bool branched)
    {
        WriteBaseGame(branched);

        var rounds = Enumerable.Range(0, Rounds)
            .Select(_ => Time(() => Loader([]).Load()).Milliseconds)
            .ToList();

        Report($"base game, {2 * EntriesPerTable} entries, branched {branched}", rounds);
        Assert.True(rounds.Max() < MaximumBaseMilliseconds, $"slowest load: {rounds.Max():F0} ms");
    }

    private void MeasureMod(bool branched)
    {
        WriteBaseGame(branched);
        var resources = ModFile(Resources, ResourceChanges());
        var recipes = ModFile(Recipes, RecipeChanges());

        var without = new List<double>();
        var added = new List<double>();
        for (var round = 0; round < Rounds; round++)
        {
            var (baseLoad, _) = Time(() => Loader([]).LoadWithMods());

            // The files of the mod are read inside the measure: it is part of what the mod costs.
            var (modded, loaded) = Time(() => Loader([ReadMod(resources, recipes)]).LoadWithMods());

            Assert.Empty(loaded.WithError.SelectMany(layer => layer.Errors).Take(5));
            without.Add(baseLoad);
            added.Add(modded - baseLoad);
        }

        var changes = 2 * (AddedPerTable + PatchedPerTable);
        Report($"load without mods, branched {branched}", without);
        Report($"added by a mod of {changes} changes, branched {branched}", added);
        Assert.True(added.Max() < MaximumModMilliseconds, $"slowest mod: {added.Max():F0} ms");
    }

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
        Write("resources/resources.schema.json", Schema(Resources, ResourceFields(branched), string.Empty));
        Write("processes/recipes.schema.json", Schema(Recipes, RecipeFields, branched ? RecipeBranches() : string.Empty));
        Write(ResourceData, DataFile(Resources, Enumerable.Range(0, EntriesPerTable).Select(Resource)));
        Write(RecipeData, DataFile(Recipes, Enumerable.Range(0, EntriesPerTable).Select(Recipe)));
    }

    private static string Resource(int index) =>
        $$"""{ "id": "resource_{{index}}", "mass_kg": 2.5, "stacked": {{index % 50}}, "tags": ["a", "b"] }""";

    private static string Recipe(int index) =>
        $$"""
        { "id": "recipe_{{index}}", "type": "type_{{index % RecipeKinds}}", "datum_{{index % RecipeKinds}}": 3,
          "inputs": [ { "resource": "resource_{{index}}", "mass_kg": 1.25 },
                       { "resource": "resource_{{(index + 1) % EntriesPerTable}}", "mass_kg": 0.5 } ] }
        """;

    private static IEnumerable<(LayerOperation Operation, string Entry)> ResourceChanges() =>
        Enumerable.Range(EntriesPerTable, AddedPerTable)
            .Select(index => (LayerOperation.Add, Resource(index)))
            .Concat(Enumerable.Range(0, PatchedPerTable)
                .Select(index => (LayerOperation.Patch, $$"""{ "id": "resource_{{index}}", "mass_kg": 3 }""")));

    private static IEnumerable<(LayerOperation Operation, string Entry)> RecipeChanges() =>
        Enumerable.Range(EntriesPerTable, AddedPerTable)
            .Select(index => (LayerOperation.Add, Recipe(index % EntriesPerTable)
                .Replace($"recipe_{index % EntriesPerTable}\"", $"recipe_{index}\"", StringComparison.Ordinal)))
            .Concat(Enumerable.Range(0, PatchedPerTable).Select(index => (
                LayerOperation.Patch,
                $$"""{ "id": "recipe_{{index}}", "inputs": [ { "resource": "resource_{{EntriesPerTable}}", "mass_kg": 2 } ] }""")));

    private static string ResourceFields(bool branched)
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
          "properties": { "resource": { "type": "string", "x-ref": "resources" }, "mass_kg": { "type": "number" } } } }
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

    private static ModSource ModFile(string table, IEnumerable<(LayerOperation Operation, string Entry)> changes)
    {
        var list = changes.ToList();
        var text = new StringBuilder("[\n").AppendJoin(",\n", list.Select(change => change.Entry)).Append("\n]");
        return new ModSource(table, $"{Mod}_{table}.jsonc", text.ToString(), [.. list.Select(change => change.Operation)]);
    }

    private static SourcedLayer ReadMod(params ModSource[] files) =>
        new(Mod, [.. files.SelectMany(source =>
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
            TableBinding.Of(Resources, ResourceData, new SchemaMigrations(1), BuildResource),
            TableBinding.Of(Recipes, RecipeData, new SchemaMigrations(1), BuildRecipe),
        ];
        return new ContentLoader(_folder.FullName, tables, [], mods);
    }

    private static MassRecord BuildResource(SourceEntry entry, ICollection<ContentError> errors) =>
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
