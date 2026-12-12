using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The surface factor of each substrate, a table of roads with the substrate as id (story 025).</summary>
public sealed class RoadSurfaceDataTests : IDisposable
{
    private const string Mod = "mod_a";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-road-surfaces-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Theory]
    [InlineData("clay", 17, 20)]
    [InlineData("gravel", 9, 10)]
    [InlineData("rock", 4, 5)]
    [InlineData("sand", 7, 10)]
    [InlineData("silt", 9, 10)]
    public void BaseData_SurfaceFactor_HasTheApprovedValue(string substrate, int numerator, int denominator)
    {
        var table = SurfacesOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(new Ratio(numerator, denominator), table.Get(table.IdOf(substrate)).SurfaceFactor);
    }

    [Fact]
    public void Load_SubstrateWithoutFactor_IsRejectedNamingIt()
    {
        var errors = ErrorsOf(surfaces => surfaces.RemoveAt(0));

        var error = Assert.Single(errors);
        Assert.Equal(RoadSurfaceBinding.DataPath, error.File);
        Assert.Contains("'gravel'", error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_FactorOfAnUnknownSubstrate_IsRejectedNamingIt()
    {
        var errors = ErrorsOf(surfaces =>
        {
            var extra = surfaces[0]!.DeepClone();
            extra["id"] = "peat";
            surfaces.Add(extra);
        });

        var error = Assert.Single(errors);
        Assert.Contains("peat", error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_ModWithASubstrateAndItsFactor_IsAccepted()
    {
        var loaded = LoadWithMod(
            NewSubstrate(), Change(RoadSurfaceBinding.Name, """{ "id": "peat", "surface_factor": 0.5 }"""));

        Assert.Empty(loaded.WithError);
        var table = SurfacesOf(loaded.Content);
        Assert.Equal(new Ratio(1, 2), table.Get(table.IdOf("peat")).SurfaceFactor);
    }

    [Fact]
    public void Load_ModWithASubstrateWithoutFactor_IsLeftOutNamingIt()
    {
        var loaded = LoadWithMod(NewSubstrate());

        var rejected = Assert.Single(loaded.WithError);
        var error = Assert.Single(rejected.Errors);
        Assert.Contains("'peat'", error.Reason, StringComparison.Ordinal);
        Assert.Equal(5, SurfacesOf(loaded.Content).Count);
    }

    private static IContentTable<RoadSurface> SurfacesOf(ContentSet content) =>
        Assert.IsAssignableFrom<IContentTable<RoadSurface>>(content.Tables[RoadSurfaceBinding.Name]);

    private static SourcedChange NewSubstrate()
    {
        var entry = BaseRoot(SubstrateBinding.DataPath)[SubstrateBinding.Name]!.AsArray()[0]!.DeepClone();
        entry["id"] = "peat";
        return Change(SubstrateBinding.Name, entry.ToJsonString());
    }

    private static SourcedChange Change(string table, string entry)
    {
        var path = $"{Mod}_{table}.jsonc";
        Assert.True(JsoncReader.TryRead(path, $"[{entry}]", out var document, out var error), error?.ToString());
        return new SourcedChange(table, LayerOperation.Add, new ContentFile(path, document), "/0");
    }

    private static JsonObject BaseRoot(string relative)
    {
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        return JsonNode.Parse(text, null, options)!.AsObject();
    }

    private LoadedContent LoadWithMod(params SourcedChange[] changes) =>
        Loader(_ => { }, [new SourcedLayer(Mod, changes)]).LoadWithMods();

    private List<ContentError> ErrorsOf(Action<JsonArray> edit)
    {
        var loader = Loader(edit, []);
        var failure = Assert.Throws<ContentLoadException>(() => loader.Load());
        return [.. failure.Errors];
    }

    private ContentLoader Loader(Action<JsonArray> edit, IReadOnlyList<SourcedLayer> mods)
    {
        Write(SubstrateBinding.DataPath, _ => { });
        Write(RoadSurfaceBinding.DataPath, root => edit(root[RoadSurfaceBinding.Name]!.AsArray()));
        return new ContentLoader(
            _folder.FullName, [SubstrateBinding.Table, RoadSurfaceBinding.Table], [new RoadSurfaceValidator()], mods);
    }

    private void Write(string relative, Action<JsonObject> edit)
    {
        var root = BaseRoot(relative);
        edit(root);
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(relative, ".schema.json");
        File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        File.WriteAllText(target, root.ToJsonString());
    }
}
