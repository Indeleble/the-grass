using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

/// <summary>The three lists of names against their real schema (story ciclo-de-vida-002, CA-01 and CA-59).</summary>
public sealed partial class NamesDataTests : IDisposable
{
    private const string SchemaPath = "settlers/lifecycle/names.schema.json";

    private static readonly string[] Lists = ["female_names", "male_names", "neutral_names"];

    // "About thirty" of the story, with room for the user's review.
    private const int FewestNames = 25;
    private const int MostNames = 35;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-names-");

    public void Dispose() => _folder.Delete(recursive: true);

    [GeneratedRegex(@"^\p{L}+(['\-]\p{L}+)*$")]
    private static partial Regex ProperName();

    [Theory]
    [InlineData("female_names")]
    [InlineData("male_names")]
    [InlineData("neutral_names")]
    public void BaseData_List_HasAboutThirtyNames(string list)
    {
        var count = NamesOf(Base(), list).Count;

        Assert.InRange(count, FewestNames, MostNames);
    }

    [Theory]
    [InlineData("female_names")]
    [InlineData("male_names")]
    [InlineData("neutral_names")]
    public void BaseData_List_HasNoDuplicatesNorStraySpaces(string list)
    {
        var names = NamesOf(Base(), list);

        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
        Assert.All(names, name => Assert.Equal(name.Trim(), name));
        Assert.All(names, name => Assert.Matches(ProperName(), name));
    }

    [Fact]
    public void BaseData_NoNameIsInTwoLists()
    {
        var all = Lists.SelectMany(list => NamesOf(Base(), list)).ToList();

        Assert.Equal(all.Count, all.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void BaseData_Names_CoverTheLatinAlphabetWithAccents()
    {
        var all = Lists.SelectMany(list => NamesOf(Base(), list)).ToList();
        var initials = all.Select(name => char.ToUpperInvariant(name[0])).ToHashSet();

        Assert.True(initials.Count(letter => letter is >= 'A' and <= 'Z') >= 18);
        Assert.Contains(all, name => name.Any(letter => letter > 127));
    }

    [Fact]
    public void BaseData_File_IsStrictUtf8()
    {
        var bytes = File.ReadAllBytes(Path.Combine(DataFolderTests.Find(), LifecycleDataBindings.NamesDataPath));

        var text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);

        Assert.DoesNotContain('�', text);
    }

    [Fact]
    public void BaseData_File_SaysTheNamesAreProposalsPendingReview()
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), LifecycleDataBindings.NamesDataPath));

        Assert.Contains("proposal, pending the review of the user (S8)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void BaseData_LoadedWithItsBinding_PassesItsSchema()
    {
        var content = DataFolderTests.LoadBaseGame();

        Assert.True(content.Tables.ContainsKey(LifecycleDataBindings.NamesName));
    }

    [Theory]
    [InlineData("female_names")]
    [InlineData("male_names")]
    [InlineData("neutral_names")]
    public void Load_EmptyList_IsRejectedByName(string list)
    {
        var data = Base();
        data[list] = new JsonArray();

        AssertRejected(data, list);
    }

    [Fact]
    public void Load_ListMissing_IsRejectedByName()
    {
        var data = Base();
        data.Remove("neutral_names");

        AssertRejected(data, "neutral_names");
    }

    [Fact]
    public void Load_RepeatedName_IsRejectedByName()
    {
        var data = Base();
        var list = data["male_names"]!.AsArray();
        list.Add(list[0]!.GetValue<string>());

        AssertRejected(data, "male_names");
    }

    [Fact]
    public void Load_NameWithStraySpaces_IsRejectedByName()
    {
        var data = Base();
        data["female_names"]!.AsArray()[0] = " Marta";

        AssertRejected(data, "female_names");
    }

    [Fact]
    public void Load_EmptyName_IsRejectedByName()
    {
        var data = Base();
        data["female_names"]!.AsArray()[0] = "";

        AssertRejected(data, "female_names");
    }

    [Fact]
    public void Load_TwiceTheSameData_GivesTheSameContentHash()
    {
        Assert.Equal(DataFolderTests.LoadBaseGame().Hash, DataFolderTests.LoadBaseGame().Hash);
    }

    private static System.Collections.Generic.List<string> NamesOf(JsonObject data, string list) =>
        [.. data[list]!.AsArray().Select(name => name!.GetValue<string>())];

    private static JsonObject Base()
    {
        var relative = LifecycleDataBindings.NamesDataPath;
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return document.Root!.AsObject();
    }

    private void AssertRejected(JsonObject data, string list)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(SchemaPath))!);
        File.Copy(Path.Combine(DataFolderTests.Find(), SchemaPath), PathOf(SchemaPath), overwrite: true);
        File.WriteAllText(PathOf(LifecycleDataBindings.NamesDataPath), data.ToJsonString());
        var loader = new ContentLoader(_folder.FullName, [], [], parameters: [LifecycleDataBindings.Names]);

        var failure = Assert.Throws<ContentLoadException>(() => loader.Load());

        Assert.Contains(failure.Errors, error => error.Key.Contains(list, StringComparison.Ordinal));
        Assert.All(failure.Errors, error => Assert.Equal(LifecycleDataBindings.NamesDataPath, error.File));
    }

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);
}
