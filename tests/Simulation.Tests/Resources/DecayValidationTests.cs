using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>The decay a resource may declare, checked when the game starts (recursos-y-materiales 004).</summary>
public sealed class DecayValidationTests : IDisposable
{
    private const string SchemaPath = "resources/resources.schema.json";

    private const string SoilAndSubstrate =
        """[ { "id": "substrate", "value": "clay" }, { "id": "soil", "value": "with" } ]""";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-decay-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-24
    [Fact]
    public void Load_DecayIntoCubicMetresWithEveryDiscreteValue_IsAccepted() =>
        Assert.Empty(ErrorsOf(Resource("a", Decay("earth", SoilAndSubstrate)), Resource("b", Decay("a"))));

    // CA-24, CA-REC004-2
    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    public void Load_ShelfLifeNotAboveZero_IsRejected(string days)
    {
        var error = Assert.Single(ErrorsOf(Resource("a", Decay("stone", days: days))));

        Assert.Equal("resources.a.decay.shelf_life_days", error.Key);
    }

    // CA-24
    [Fact]
    public void Load_DecayWithoutATarget_IsRejected() =>
        Assert.NotEmpty(ErrorsOf(Resource("a", """{ "shelf_life_days": 10 }""")));

    // CA-24
    [Fact]
    public void Load_DecayIntoAResourceThatDoesNotExist_IsRejected()
    {
        var error = Assert.Single(ErrorsOf(Resource("a", Decay("no_existe"))));

        Assert.Equal("resources.a.decay.into", error.Key);
    }

    // CA-24, and the cycle is reported once, from its first member in ordinal order.
    [Theory]
    [InlineData("a", "a -> a")]
    [InlineData("b,a", "a -> b -> a")]
    [InlineData("b,c,a", "a -> b -> c -> a")]
    public void Load_DecayThatComesBackToItself_IsRejectedNamingTheCycle(string targets, string cycle)
    {
        // The resource i, in alphabetical order, decays into the i-th target.
        var into = targets.Split(',');
        var names = new[] { "a", "b", "c" };

        var error = Assert.Single(ErrorsOf([.. into.Select((target, i) => Resource(names[i], Decay(target)))]));

        Assert.EndsWith(cycle, error.Reason, StringComparison.Ordinal);
        Assert.Equal("resources.a.decay.into", error.Key);
    }

    [Fact]
    public void Load_AResourceThatLeadsToACycle_AddsNoErrorOfItsOwn()
    {
        var errors = ErrorsOf(Resource("a", Decay("b")), Resource("b", Decay("c")), Resource("c", Decay("b")));

        Assert.EndsWith("b -> c -> b", Assert.Single(errors).Reason, StringComparison.Ordinal);
    }

    // CA-24
    [Fact]
    public void Load_DecayIntoAResourceMeasuredInPieces_IsRejected()
    {
        var error = Assert.Single(ErrorsOf(Resource("a", Decay("tool"))));

        Assert.Equal("resources.a.decay.into", error.Key);
    }

    // CA-24: no value for an attribute, a value it does not take, an attribute it does not have, one twice.
    [Theory]
    [InlineData("""[ { "id": "substrate", "value": "clay" } ]""")]
    [InlineData("""[ { "id": "substrate", "value": "clay" }, { "id": "soil", "value": "dry" } ]""")]
    [InlineData("""
        [ { "id": "substrate", "value": "clay" }, { "id": "soil", "value": "with" }, { "id": "ph", "value": "acid" } ]
        """)]
    [InlineData("""
        [ { "id": "substrate", "value": "clay" }, { "id": "soil", "value": "with" }, { "id": "soil", "value": "with" } ]
        """)]
    public void Load_DecayWithWrongDiscreteValuesForItsTarget_IsRejected(string values)
    {
        var error = Assert.Single(ErrorsOf(Resource("a", Decay("earth", values))));

        Assert.StartsWith("resources.a.decay", error.Key, StringComparison.Ordinal);
    }

    private static string Decay(string into, string? values = null, string days = "10") =>
        $$"""{ "shelf_life_days": {{days}}, "into": "{{into}}", "into_attributes": {{values ?? "[]"}} }""";

    private static string Resource(string id, string decay) =>
        $$"""{ "id": "{{id}}", "unit": "m3", "mass_per_unit_kg": 500, "tags": [], "attributes": [], "decay": {{decay}} }""";

    private List<ContentError> ErrorsOf(params string[] resources)
    {
        Write(ResourceCatalogBinding.DataPath, $$"""
            { "$schema": "resources.schema.json", "schema_version": 1,
              "resource_tags": [],
              "resource_attributes": [
                { "id": "substrate", "kind": "discrete", "values_from": "soil_substrates" },
                { "id": "soil", "kind": "discrete" },
                { "id": "ph", "kind": "continuous" }
              ],
              "resources": [
                { "id": "earth", "unit": "m3", "mass_per_unit_kg": 1600, "tags": [], "attributes": [
                  { "id": "substrate", "values": ["sand", "clay"] },
                  { "id": "soil", "values": ["with", "without"] },
                  { "id": "ph", "min": 3.5, "max": 10 } ] },
                { "id": "stone", "unit": "m3", "mass_per_unit_kg": 2600, "tags": [], "attributes": [] },
                { "id": "tool", "unit": "piece", "mass_per_unit_kg": 2, "tags": [], "attributes": [] },
                {{string.Join(",\n", resources)}}
              ] }
            """);
        Copy(SchemaPath);
        Copy(SubstrateBinding.DataPath);
        Copy(Path.ChangeExtension(SubstrateBinding.DataPath, ".schema.json"));

        var loader = new ContentLoader(
            _folder.FullName,
            [SubstrateBinding.Table, .. ResourceCatalogBinding.Tables],
            [new ResourceCrossValidator()]);
        var failure = Record.Exception(() => loader.LoadWithMods());
        return failure is null ? [] : [.. Assert.IsType<ContentLoadException>(failure).Errors];
    }

    private void Copy(string relative) =>
        Write(relative, File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative)));

    private void Write(string relative, string text)
    {
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, text);
    }
}
