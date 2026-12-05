using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class LayerComposerTests
{
    private const string BaseOrigin = "base";
    private const string ModOrigin = "mod_a";

    // CA-RC008-1
    [Fact]
    public void TryCompose_LayerThatAddsReplacesAndPatches_GivesTheComposedEntries()
    {
        var entries = Compose(Base(), AddsReplacesAndPatches());

        Assert.Equal(["w", "x", "y", "z"], entries.Select(entry => entry.TextId));
        AssertEntry("""{ "id": "w", "masa_g": 1 }""", entries, "w");
        AssertEntry("""{ "id": "x", "masa_g": 40 }""", entries, "x");
        AssertEntry("""{ "id": "y", "masa_g": 20 }""", entries, "y");
        AssertEntry("""{ "id": "z", "masa_g": 30, "potable": true }""", entries, "z");
    }

    // CA-RC008-1
    [Theory]
    [InlineData("w", BaseOrigin)]
    [InlineData("x", ModOrigin)]
    [InlineData("y", ModOrigin)]
    [InlineData("z", ModOrigin)]
    public void TryCompose_LayerThatAddsReplacesAndPatches_GivesEachEntryTheLastLayerThatTouchedIt(
        string id, string origin)
    {
        var entries = Compose(Base(), AddsReplacesAndPatches());

        Assert.Equal(origin, Find(entries, id).Origin);
    }

    // CA-RC008-2
    [Fact]
    public void TryCompose_PatchWithAList_ReplacesTheWholeList()
    {
        var entries = Compose(
            Layer(BaseOrigin, Add("""{ "id": "z", "etiquetas": ["madera", "seca"] }""")),
            Layer(ModOrigin, Patch("""{ "id": "z", "etiquetas": ["verde"] }""")));

        AssertEntry("""{ "id": "z", "etiquetas": ["verde"] }""", entries, "z");
    }

    // CA-RC008-2
    [Theory]
    [InlineData("""{ "id": "z", "potable": null }""", """{ "id": "z", "masa_g": 3 }""")]
    [InlineData("""{ "id": "z", "color": null }""", """{ "id": "z", "masa_g": 3, "potable": true }""")]
    public void TryCompose_PatchWithNull_RemovesTheKeyIfItIsThere(string patch, string expected)
    {
        var entries = Compose(
            Layer(BaseOrigin, Add("""{ "id": "z", "masa_g": 3, "potable": true }""")),
            Layer(ModOrigin, Patch(patch)));

        AssertEntry(expected, entries, "z");
    }

    // CA-RC008-2: RFC 7396 merges objects at any depth.
    [Theory]
    [InlineData(
        """{ "id": "z", "uso": { "calor": 2, "humo": null } }""",
        """{ "id": "z", "uso": { "calor": 2, "luz": 5 } }""")]
    [InlineData(
        """{ "id": "z", "uso": 7 }""",
        """{ "id": "z", "uso": 7 }""")]
    [InlineData(
        """{ "id": "z", "nuevo": { "a": 1, "b": null } }""",
        """{ "id": "z", "uso": { "calor": 1, "humo": 9, "luz": 5 }, "nuevo": { "a": 1 } }""")]
    public void TryCompose_PatchWithAnObject_MergesItKeyByKey(string patch, string expected)
    {
        var entries = Compose(
            Layer(BaseOrigin, Add("""{ "id": "z", "uso": { "calor": 1, "humo": 9, "luz": 5 } }""")),
            Layer(ModOrigin, Patch(patch)));

        AssertEntry(expected, entries, "z");
    }

    // CA-RC008-2
    [Fact]
    public void TryCompose_Replace_KeepsNothingOfTheOldEntry()
    {
        var entries = Compose(
            Layer(BaseOrigin, Add("""{ "id": "y", "masa_g": 2, "potable": true }""")),
            Layer(ModOrigin, Replace("""{ "id": "y", "masa_g": 20 }""")));

        AssertEntry("""{ "id": "y", "masa_g": 20 }""", entries, "y");
    }

    // RFC 7396: a list is a value, so what it holds is taken as written.
    [Fact]
    public void TryCompose_PatchWithANullInsideAList_KeepsIt()
    {
        var entries = Compose(
            Layer(BaseOrigin, Add("""{ "id": "z", "etiquetas": ["madera"] }""")),
            Layer(ModOrigin, Patch("""{ "id": "z", "etiquetas": ["verde", null] }""")));

        AssertEntry("""{ "id": "z", "etiquetas": ["verde", null] }""", entries, "z");
    }

    // Only a patch gives null a meaning of its own.
    [Theory]
    [InlineData(LayerOperation.Add, "x")]
    [InlineData(LayerOperation.Replace, "z")]
    public void TryCompose_NullInAnAddOrAReplace_KeepsTheKey(LayerOperation operation, string id)
    {
        var entry = $$"""{ "id": "{{id}}", "masa_g": null }""";

        var entries = Compose(Base(), Layer(ModOrigin, Change(operation, entry)));

        AssertEntry(entry, entries, id);
    }

    // The changes of one layer apply in order: it may patch what it has just added.
    [Fact]
    public void TryCompose_AddAndThenPatchInTheSameLayer_AppliesThemInOrder()
    {
        var entries = Compose(Layer(
            ModOrigin,
            Add("""{ "id": "x", "masa_g": 1, "potable": true }"""),
            Patch("""{ "id": "x", "masa_g": 2 }"""),
            Patch("""{ "id": "x", "masa_g": 3 }""")));

        AssertEntry("""{ "id": "x", "masa_g": 3, "potable": true }""", entries, "x");
    }

    // The other way round, the patch has nothing to patch yet.
    [Fact]
    public void TryCompose_PatchBeforeTheAddOfTheSameLayer_Fails()
    {
        var error = Assert.Single(Errors(Layer(ModOrigin, Patch("""{ "id": "x" }"""), Add("""{ "id": "x" }"""))));

        Assert.Equal("x", error.Key);
        Assert.Contains("parchear", error.Reason);
    }

    // CA-RC008-3
    [Theory]
    [InlineData(LayerOperation.Add, "w", "anadir")]
    [InlineData(LayerOperation.Replace, "ausente", "sustituir")]
    [InlineData(LayerOperation.Patch, "ausente", "parchear")]
    public void TryCompose_OperationThatDoesNotFitTheId_FailsNamingTheIdAndTheLayer(
        LayerOperation operation, string id, string operationName)
    {
        var change = Change(operation, $$"""{ "id": "{{id}}", "masa_g": 5 }""");

        var error = Assert.Single(Errors(Base(), Layer(ModOrigin, change)));

        Assert.Equal(ModOrigin, error.File);
        Assert.Null(error.Line);
        Assert.Equal(id, error.Key);
        Assert.Contains(operationName, error.Reason);
        Assert.Contains(ModOrigin, error.Reason);
    }

    // CA-RC008-3
    [Fact]
    public void TryCompose_SeveralBadChanges_ReportsThemAllInOrderAndGivesNoEntries()
    {
        var composed = LayerComposer.TryCompose(
            [
                Base(),
                Layer(ModOrigin, Add("""{ "id": "w" }"""), Patch("""{ "id": "ausente" }""")),
                Layer("mod_b", Replace("""{ "id": "otro" }""")),
            ],
            out var entries,
            out var errors);

        Assert.False(composed);
        Assert.Empty(entries);
        Assert.Equal(["mod_a w", "mod_a ausente", "mod_b otro"], errors.Select(error => $"{error.File} {error.Key}"));
    }

    // CA-RC008-3: without a text «id» there is no target to name.
    [Theory]
    [InlineData("""{ "masa_g": 5 }""")]
    [InlineData("""{ "id": null }""")]
    [InlineData("""{ "id": 5 }""")]
    [InlineData("""{ "id": "" }""")]
    public void TryCompose_ChangeWithoutATextId_FailsNamingTheLayer(string entry)
    {
        var error = Assert.Single(Errors(Base(), Layer(ModOrigin, Add(entry))));

        Assert.Equal(ModOrigin, error.File);
        Assert.Contains(ModOrigin, error.Reason);
    }

    // CA-RC008-4
    [Theory]
    [InlineData("mod_a", 10, "mod_b", 20)]
    [InlineData("mod_b", 20, "mod_a", 10)]
    public void TryCompose_TwoLayersPatchingTheSameKey_TheLastOneReceivedWins(
        string first, int firstMass, string last, int lastMass)
    {
        var entries = Compose(
            Base(),
            Layer(first, Patch($$"""{ "id": "z", "masa_g": {{firstMass}} }""")),
            Layer(last, Patch($$"""{ "id": "z", "masa_g": {{lastMass}} }""")));

        Assert.Equal(lastMass, (int)Find(entries, "z").Value["masa_g"]!);
        Assert.Equal(last, Find(entries, "z").Origin);
    }

    // Determinism: composing does not alter the layers, so the same ones give the same result again.
    [Fact]
    public void TryCompose_SameLayersTwice_GivesTheSameResult()
    {
        ContentLayer[] layers = [Base(), AddsReplacesAndPatches()];

        var first = Describe(Compose(layers));
        var second = Describe(Compose(layers));

        Assert.Equal(first, second);
    }

    // Determinism: the entries come out in the ordinal order of their ids, however they were declared.
    [Fact]
    public void TryCompose_EntriesDeclaredOutOfOrder_GivesThemInOrdinalOrderOfId()
    {
        var entries = Compose(
            Layer(BaseOrigin, Add("""{ "id": "b" }"""), Add("""{ "id": "a_b" }""")),
            Layer(ModOrigin, Add("""{ "id": "ab" }"""), Add("""{ "id": "a" }""")));

        Assert.Equal(["a", "a_b", "ab", "b"], entries.Select(entry => entry.TextId));
    }

    private static ContentLayer Base() => Layer(
        BaseOrigin,
        Add("""{ "id": "w", "masa_g": 1 }"""),
        Add("""{ "id": "y", "masa_g": 2, "potable": false }"""),
        Add("""{ "id": "z", "masa_g": 3, "potable": true }"""));

    private static ContentLayer AddsReplacesAndPatches() => Layer(
        ModOrigin,
        Add("""{ "id": "x", "masa_g": 40 }"""),
        Replace("""{ "id": "y", "masa_g": 20 }"""),
        Patch("""{ "id": "z", "masa_g": 30 }"""));

    private static ContentLayer Layer(string origin, params ContentChange[] changes) => new(origin, changes);

    private static ContentChange Add(string entry) => Change(LayerOperation.Add, entry);

    private static ContentChange Replace(string entry) => Change(LayerOperation.Replace, entry);

    private static ContentChange Patch(string entry) => Change(LayerOperation.Patch, entry);

    private static ContentChange Change(LayerOperation operation, string entry) =>
        new(operation, JsonNode.Parse(entry)!.AsObject());

    private static IReadOnlyList<ContentEntry<JsonObject>> Compose(params ContentLayer[] layers)
    {
        var composed = LayerComposer.TryCompose(layers, out var entries, out var errors);

        Assert.True(composed, string.Join('\n', errors));
        Assert.Empty(errors);
        return entries;
    }

    private static IReadOnlyList<ContentError> Errors(params ContentLayer[] layers)
    {
        Assert.False(LayerComposer.TryCompose(layers, out _, out var errors));
        return errors;
    }

    private static ContentEntry<JsonObject> Find(IReadOnlyList<ContentEntry<JsonObject>> entries, string id) =>
        entries.Single(entry => entry.TextId == id);

    private static void AssertEntry(string expected, IReadOnlyList<ContentEntry<JsonObject>> entries, string id)
    {
        var actual = Find(entries, id).Value;

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), actual), actual.ToJsonString());
    }

    private static string Describe(IEnumerable<ContentEntry<JsonObject>> entries) =>
        string.Join('\n', entries.Select(entry => $"{entry.TextId} {entry.Origin} {entry.Value.ToJsonString()}"));
}
