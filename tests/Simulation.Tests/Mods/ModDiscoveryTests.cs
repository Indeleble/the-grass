using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Content.Mods;
using Xunit;

namespace TheGrass.Simulation.Tests.Mods;

/// <summary>Folder, manifest, load order and fingerprint of mods (story registro-de-contenido-014).</summary>
public sealed class ModDiscoveryTests : IDisposable
{
    private static readonly ModVersion Game = new(1, 3, 0);

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("thegrass-mods-");

    public void Dispose() => _root.Delete(recursive: true);

    // CA-RC014-1
    [Fact]
    public void Discover_ASoundManifest_ReadsItAndDeducesWhatTheModBrings()
    {
        WriteMod("alpha", Manifest("alpha", extra: "\"author\": \"someone\", \"description\": \"d\","));
        WriteFile("alpha/data/resources/extra.jsonc", "{}");
        WriteFile("alpha/alpha.pck", "x");
        WriteMod("beta", Manifest("beta"));
        WriteFile("beta/beta.dll", "x");

        var mods = Discover("alpha", "beta");

        Assert.Empty(mods.SelectMany(mod => mod.Errors));
        Assert.Equal(ModKinds.Data | ModKinds.Resources, mods[0].Kinds);
        Assert.Equal(ModKinds.Code, mods[1].Kinds);
        Assert.Equal(("Alpha", "someone", new ModVersion(1, 2, 3)), (
            mods[0].Manifest!.Name, mods[0].Manifest!.Author, mods[0].Manifest!.Version));
        Assert.Equal(new ModVersion(2, 0, 0), mods[0].Manifest!.ModApiMaxExcl);
    }

    // CA-RC014-1
    [Theory]
    [InlineData("id")]
    [InlineData("name")]
    [InlineData("version")]
    [InlineData("modapi_min")]
    public void Discover_AManifestWithoutARequiredKey_IsInErrorNamingFileAndKey(string key)
    {
        var manifest = string.Join('\n', Manifest("alpha").Split('\n').Where(line => !line.Contains($"\"{key}\":")));
        WriteMod("alpha", manifest);

        var mod = Discover("alpha").Single();

        Assert.Null(mod.Manifest);
        Assert.Contains(mod.Errors, error => error.File == "alpha/mod.jsonc" && error.Key == key);
    }

    // CA-RC014-1
    [Theory]
    [InlineData("\"id\": \"other\",", "id")]
    [InlineData("\"id\": \"alpha\",\n\"version_x\": 1,", "version_x")]
    public void Discover_AWrongKey_IsInErrorNamingIt(string idLine, string key)
    {
        WriteMod("alpha", Manifest("alpha").Replace("\"id\": \"alpha\",", idLine));

        var mod = Discover("alpha").Single();

        Assert.Null(mod.Manifest);
        Assert.Contains(mod.Errors, error => error.Key == key);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData(null)]
    public void Discover_ABrokenOrAbsentManifest_IsInError(string? text)
    {
        Directory.CreateDirectory(Path.Combine(_root.FullName, "alpha"));
        if (text is not null)
        {
            WriteFile("alpha/mod.jsonc", text);
        }

        var mod = Discover("alpha").Single();

        Assert.NotEmpty(mod.Errors);
    }

    [Theory]
    [InlineData("\"assembly\": \"missing.dll\",", "assembly")]
    [InlineData("\"pck\": \"../outside.pck\",", "pck")]
    public void Discover_ADeclaredFileThatIsNotInTheMod_IsInError(string line, string key)
    {
        WriteMod("alpha", Manifest("alpha", extra: line));

        var mod = Discover("alpha").Single();

        Assert.Contains(mod.Errors, error => error.Key == key);
    }

    [Fact]
    public void Discover_AModCalledBase_IsInError()
    {
        WriteMod("base", Manifest("base"));

        Assert.Contains(Discover("base").Single().Errors, error => error.Key == "id");
    }

    [Fact]
    public void Discover_AModListedTwice_IsReadOnce()
    {
        WriteMod("alpha", Manifest("alpha"));

        var plan = LoadOrder.Arrange(Discover("alpha", "alpha"), Game);

        Assert.Equal(["alpha"], plan.Order.Select(mod => mod.Id));
    }

    [Fact]
    public void Discover_AVersionThatIsNotThreeNumbers_IsInErrorNamingTheKey()
    {
        WriteMod("alpha", Manifest("alpha", modApiMin: "1.3"));

        Assert.Contains(Discover("alpha").Single().Errors, error => error.Key == "modapi_min");
    }

    // CA-RC014-2 (F1)
    [Theory]
    [InlineData("1.1.0", null, true)]
    [InlineData("1.3.0", null, true)]
    [InlineData("1.3.1", null, false)]
    [InlineData("2.0.0", null, false)]
    [InlineData("1.0.0", "1.3.0", false)]
    [InlineData("1.0.0", "1.3.1", true)]
    [InlineData("0.9.0", "3.0.0", false)]
    public void Arrange_AModApiRange_DecidesWhetherTheModLoads(string min, string? maxExcl, bool loads)
    {
        var extra = maxExcl is null ? string.Empty : $"\"modapi_max_excl\": \"{maxExcl}\",";
        WriteMod("alpha", Manifest("alpha", modApiMin: min, extra: extra));

        var plan = LoadOrder.Arrange(Discover("alpha"), Game);

        Assert.Equal(loads ? ["alpha"] : [], plan.Order.Select(mod => mod.Id));
        Assert.Equal(
            loads ? [] : [IncompatibilityReason.ModApiVersion], plan.Incompatible.Select(mod => mod.Reason));
    }

    // CA-RC014-3 (F2)
    [Fact]
    public void Arrange_AModBeforeItsDependency_MovesItJustAfterIt()
    {
        WriteMods(("c", []), ("a", ["b"]), ("b", []));

        Assert.Equal(["c", "b", "a"], Arrange("c", "a", "b").Order.Select(mod => mod.Id));
    }

    [Fact]
    public void Arrange_AModBeforeTwoDependencies_MovesItAfterTheLastOfThem()
    {
        WriteMods(("a", ["b", "c"]), ("b", []), ("x", []), ("c", []), ("y", []));

        Assert.Equal(["b", "x", "c", "a", "y"], Arrange("a", "b", "x", "c", "y").Order.Select(mod => mod.Id));
    }

    [Fact]
    public void Arrange_AChainBackwards_IsSortedByDependencies()
    {
        WriteMods(("a", ["b"]), ("b", ["c"]), ("c", []));

        Assert.Equal(["c", "b", "a"], Arrange("a", "b", "c").Order.Select(mod => mod.Id));
    }

    [Fact]
    public void Arrange_ACycle_LeavesItsModsAndThoseThatNeedThemOut()
    {
        WriteMods(("a", ["b"]), ("b", ["a"]), ("c", ["a"]), ("d", []));

        var plan = Arrange("a", "b", "c", "d");

        Assert.Equal(["d"], plan.Order.Select(mod => mod.Id));
        Assert.Equal(
            [
                ("a", IncompatibilityReason.DependencyCycle),
                ("b", IncompatibilityReason.DependencyCycle),
                ("c", IncompatibilityReason.MissingDependency),
            ],
            plan.Incompatible.OrderBy(mod => mod.Id, StringComparer.Ordinal).Select(mod => (mod.Id, mod.Reason)));
    }

    [Fact]
    public void Arrange_ADependencyThatIsNotActive_LeavesTheModAndItsDependantsOut()
    {
        WriteMods(("a", ["absent"]), ("b", ["a"]), ("c", []));

        var plan = Arrange("b", "a", "c");

        Assert.Equal(["c"], plan.Order.Select(mod => mod.Id));
        Assert.Equal(["a", "b"], plan.Incompatible.Select(mod => mod.Id).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("1.2.3", true)]
    [InlineData("1.2.4", false)]
    public void Arrange_ADependencyBelowTheVersionAsked_LeavesTheModOut(string versionMin, bool loads)
    {
        WriteMod("a", Manifest("a", extra: $"\"requires\": [{{ \"id\": \"b\", \"version_min\": \"{versionMin}\" }}],"));
        WriteMod("b", Manifest("b"));

        var plan = Arrange("a", "b");

        Assert.Equal(loads ? ["b", "a"] : ["b"], plan.Order.Select(mod => mod.Id));
        Assert.Equal(
            loads ? [] : [IncompatibilityReason.DependencyTooOld], plan.Incompatible.Select(mod => mod.Reason));
    }

    [Fact]
    public void Arrange_AModInError_DoesNotSatisfyADependency()
    {
        WriteMods(("a", ["b"]));
        WriteMod("b", "not json");

        var plan = Arrange("a", "b");

        Assert.Empty(plan.Order);
        Assert.Equal(["b"], plan.WithError.Select(mod => mod.Id));
        Assert.Equal(IncompatibilityReason.MissingDependency, plan.Incompatible.Single().Reason);
    }

    // CA-RC014-5
    [Fact]
    public void OrderLayers_GivesThemInTheEffectiveOrderAndOnlyOfTheModsThatLoad()
    {
        WriteMods(("a", ["b"]), ("b", []), ("c", ["absent"]));
        SourcedLayer[] layers = [new("a", []), new("b", []), new("c", [])];

        var ordered = Arrange("a", "b", "c").OrderLayers(layers);

        Assert.Equal(["b", "a"], ordered.Select(layer => layer.Origin));
    }

    // CA-RC014-4
    [Theory]
    [InlineData("alpha/mod.jsonc", true)]
    [InlineData("alpha/data/resources/extra.jsonc", true)]
    [InlineData("alpha/alpha.dll", true)]
    [InlineData("alpha/lib/helper.dll", true)]
    [InlineData("alpha/alpha.pck", true)]
    [InlineData("alpha/readme.txt", false)]
    [InlineData("alpha/data/.notes/draft.jsonc", false)]
    public void Of_ACommentChangedInAFile_ChangesTheFingerprintOnlyIfTheGameLoadsIt(string path, bool loaded)
    {
        WriteLoadedMod();
        WriteFile(path, File.Exists(Resolve(path)) ? File.ReadAllText(Resolve(path)) : "// one");
        var before = ModFingerprint.Of(Discover("alpha").Single());

        File.AppendAllText(Resolve(path), "\n// two");
        var after = ModFingerprint.Of(Discover("alpha").Single());

        Assert.Equal(32, before.Length);
        Assert.Equal(loaded, !before.SequenceEqual(after));
    }

    // CA-RC014-4: Windows finds these files whatever their case, so the fingerprint must find them too. The declared
    // names are set on the discovered manifest, so the comparison of paths is tested on any file system.
    [Theory]
    [InlineData(null, "Extra.pck", "alpha/extra.pck")]
    [InlineData("Code.bin", null, "alpha/code.bin")]
    [InlineData(null, null, "alpha/Alpha.pck")]
    [InlineData(null, null, "alpha/lib/helper.DLL")]
    [InlineData(null, null, "alpha/Data/resources/extra.jsonc")]
    public void Of_ALoadedFileWhoseCaseDiffersOnDisk_IsInTheFingerprint(string? assembly, string? pck, string path)
    {
        WriteMod("alpha", Manifest("alpha"));
        var found = Discover("alpha").Single();
        var mod = found with { Manifest = found.Manifest! with { Assembly = assembly, Pck = pck } };
        WriteFile(path, "one");
        var before = ModFingerprint.Of(mod);

        File.WriteAllText(Resolve(path), "two");

        Assert.NotEqual(before, ModFingerprint.Of(mod));
    }

    [Fact]
    public void Of_AFileRenamedWithTheSameBytes_ChangesTheFingerprint()
    {
        WriteLoadedMod();
        var before = ModFingerprint.Of(Discover("alpha").Single());

        File.Move(Resolve("alpha/data/resources/extra.jsonc"), Resolve("alpha/data/resources/other.jsonc"));

        Assert.NotEqual(before, ModFingerprint.Of(Discover("alpha").Single()));
    }

    // Determinism: only the list, the manifests and the bytes.
    [Fact]
    public void Discover_AndOf_GiveTheSameResultFromTwoCopiesOfAFolder()
    {
        WriteLoadedMod();
        var first = ModFingerprint.Of(Discover("alpha").Single());
        var other = Directory.CreateTempSubdirectory("thegrass-mods-copy-");
        try
        {
            foreach (var file in _root.GetFiles("*", SearchOption.AllDirectories).Reverse())
            {
                var target = Path.Combine(other.FullName, Path.GetRelativePath(_root.FullName, file.FullName));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                file.CopyTo(target);
            }

            var copy = ModDiscovery.Discover(other.FullName, ["alpha"]).Single();

            Assert.Equal(first, ModFingerprint.Of(copy));
        }
        finally
        {
            other.Delete(recursive: true);
        }
    }

    private static string Manifest(string id, string modApiMin = "1.0.0", string extra = "") => $$"""
        {
          "$schema": "mod.schema.json",
          "schema_version": 1,
          "id": "{{id}}",
          "name": "{{char.ToUpperInvariant(id[0])}}{{id[1..]}}",
          "version": "1.2.3",
          {{extra}}
          "modapi_min": "{{modApiMin}}",
        }
        """;

    private void WriteLoadedMod()
    {
        WriteMod("alpha", Manifest("alpha"));
        WriteFile("alpha/data/resources/extra.jsonc", "{}");
        WriteFile("alpha/alpha.dll", "assembly");
        WriteFile("alpha/lib/helper.dll", "helper");
        WriteFile("alpha/alpha.pck", "package");
    }

    private void WriteMods(params (string Id, string[] Requires)[] mods)
    {
        foreach (var (id, requires) in mods)
        {
            var list = string.Join(", ", requires.Select(need => $"{{ \"id\": \"{need}\" }}"));
            WriteMod(id, Manifest(id, extra: $"\"requires\": [{list}],"));
        }
    }

    private void WriteMod(string id, string manifest) => WriteFile($"{id}/mod.jsonc", manifest);

    private string Resolve(string path) => Path.Combine(_root.FullName, path);

    private void WriteFile(string path, string text)
    {
        var full = Resolve(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private IReadOnlyList<DiscoveredMod> Discover(params string[] ids) => ModDiscovery.Discover(_root.FullName, ids);

    private LoadPlan Arrange(params string[] ids) => LoadOrder.Arrange(Discover(ids), Game);
}
