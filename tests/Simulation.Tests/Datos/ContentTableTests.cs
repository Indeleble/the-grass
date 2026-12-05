using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

public class ContentTableTests
{
    [Theory]
    [InlineData("adobe", 0, 30, "mod_a")]
    [InlineData("agua", 1, 20, "mod_b")]
    [InlineData("lena", 2, 10, "base")]
    public void Lookups_KnownEntry_ReturnItsData(string textId, int expectedId, int value, string origin)
    {
        var table = SampleTable();

        var id = table.IdOf(textId);

        Assert.Equal(expectedId, id);
        Assert.Equal(value, table.Get(id));
        Assert.Equal(textId, table.TextIdOf(id));
        Assert.Equal(origin, table.OriginOf(id));
    }

    // The casts keep these tests on the contract, which is what a command sees.
    [Fact]
    public void Count_TableWithEntries_IsTheNumberOfEntries()
    {
        Assert.Equal(3, ((IContentTable<int>)SampleTable()).Count);
    }

    [Fact]
    public void Count_EmptyTable_IsZero()
    {
        Assert.Equal(0, ((IContentTable<int>)TableOf()).Count);
    }

    // 0 is also default(int), the first entry of any table that has one; -1 is ContentRefColumn.None.
    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(-1, false)]
    [InlineData(int.MinValue, false)]
    [InlineData(int.MaxValue, false)]
    public void Contains_IdAroundTheEdgesOfTheTable_TellsWhetherItExists(int id, bool expected)
    {
        Assert.Equal(expected, ((IContentTable<int>)SampleTable()).Contains(id));
    }

    [Fact]
    public void Contains_DefaultIdOnAnEmptyTable_IsFalse()
    {
        Assert.False(((IContentTable<int>)TableOf()).Contains(default));
    }

    [Fact]
    public void IdOf_UnknownTextId_FailsNamingIt()
    {
        var table = SampleTable();

        var error = Assert.Throws<KeyNotFoundException>(() => table.IdOf("piedra"));

        Assert.Contains("'piedra'", error.Message, StringComparison.Ordinal);
    }

    // '/', ':', '`', '{', '@' and '[' sit right next to the allowed ranges and the upper case one.
    [Theory]
    [InlineData("")]
    [InlineData("Lena")]
    [InlineData("lenA")]
    [InlineData("le-na")]
    [InlineData("le na")]
    [InlineData("lena.")]
    [InlineData("leña")]
    [InlineData("lena٣")]
    [InlineData("a/")]
    [InlineData("a:")]
    [InlineData("a`")]
    [InlineData("a{")]
    [InlineData("a@")]
    [InlineData("a[")]
    public void Construction_MalformedTextId_FailsNamingIt(string textId)
    {
        var error = Assert.Throws<ArgumentException>(() => TableOf("agua", textId));

        Assert.Contains($"'{textId}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("z")]
    [InlineData("0")]
    [InlineData("9")]
    [InlineData("_")]
    [InlineData("adobe_2")]
    public void Construction_TextIdAtTheEdgeOfTheAlphabet_IsAccepted(string textId)
    {
        var table = TableOf(textId);

        Assert.Equal(textId, table.TextIdOf(0));
    }

    [Fact]
    public void Construction_RepeatedTextId_FailsNamingIt()
    {
        var error = Assert.Throws<ArgumentException>(() => TableOf("lena", "agua", "lena"));

        Assert.Contains("'lena'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("lena", "agua", "adobe")]
    [InlineData("lena", "adobe", "agua")]
    [InlineData("agua", "lena", "adobe")]
    [InlineData("agua", "adobe", "lena")]
    [InlineData("adobe", "lena", "agua")]
    [InlineData("adobe", "agua", "lena")]
    public void IdOf_AnyInsertionOrder_AssignsTheSameIntegers(string first, string second, string third)
    {
        var table = TableOf(first, second, third);

        Assert.Equal(["adobe", "agua", "lena"], TextIdsOf(table, 3));
    }

    // A culture sort would put "a_b" before "a1"; the ordinal one does not.
    [Fact]
    public void IdOf_DigitsAndUnderscore_FollowOrdinalOrder()
    {
        var table = TableOf("ab", "a_b", "a1");

        Assert.Equal(["a1", "a_b", "ab"], TextIdsOf(table, 3));
    }

    [Fact]
    public void IdOf_SameTextIdsWithOtherValuesAndOrigins_AssignsTheSameIntegers()
    {
        var other = new ContentTable<int>(
        [
            new ContentEntry<int>("adobe", 1, "base"),
            new ContentEntry<int>("lena", 99, "mod_z"),
            new ContentEntry<int>("agua", 50, "base"),
        ]);

        Assert.Equal(TextIdsOf(SampleTable(), 3), TextIdsOf(other, 3));
    }

    [Fact]
    public void Table_SourceCollectionModifiedAfterwards_DoesNotChange()
    {
        var source = new List<ContentEntry<int>>
        {
            new("lena", 10, "base"),
            new("agua", 20, "base"),
        };
        var table = new ContentTable<int>(source);

        source[0] = new ContentEntry<int>("adobe", 30, "mod_a");
        source.Add(new ContentEntry<int>("piedra", 40, "mod_a"));
        source.RemoveAt(1);

        Assert.Equal(["agua", "lena"], TextIdsOf(table, 2));
        Assert.Equal(20, table.Get(0));
        Assert.Equal(10, table.Get(1));
        Assert.Equal("base", table.OriginOf(1));
        Assert.Throws<KeyNotFoundException>(() => table.IdOf("adobe"));
    }

    [Fact]
    public void Table_PublicSurface_HasOnlyTheReadOperations()
    {
        var type = SampleTable().GetType();

        var members = type
            .GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(member => member is not ConstructorInfo and not MethodInfo { IsSpecialName: true })
            .Select(member => member.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["Contains", "Count", "Get", "IdOf", "OriginOf", "TextIdOf"], members);
    }

    [Fact]
    public void ContentSet_SourceDictionaryModifiedAfterwards_DoesNotChange()
    {
        var resources = new object();
        var source = new Dictionary<string, object> { ["resources"] = resources };
        var set = new ContentSet(source, "hash");

        source["resources"] = new object();
        source["crops"] = new object();

        Assert.Same(resources, Assert.Single(set.Tables).Value);
    }

    [Fact]
    public void ContentSet_Tables_CannotBeWrittenThroughACast()
    {
        var set = new ContentSet(new Dictionary<string, object> { ["resources"] = new object() }, "hash");

        var writable = set.Tables as IDictionary<string, object>;

        Assert.NotNull(writable);
        Assert.Throws<NotSupportedException>(() => writable.Add("crops", new object()));
    }

    [Fact]
    public void ContentSet_Tables_EnumerateInOrdinalNameOrder()
    {
        var table = new object();
        var source = new Dictionary<string, object> { ["ab"] = table, ["a_b"] = table, ["a1"] = table };

        var set = new ContentSet(source, "hash");

        Assert.Equal(["a1", "a_b", "ab"], set.Tables.Keys);
    }

    private static ContentTable<int> SampleTable()
    {
        return new ContentTable<int>(
        [
            new ContentEntry<int>("lena", 10, "base"),
            new ContentEntry<int>("agua", 20, "mod_b"),
            new ContentEntry<int>("adobe", 30, "mod_a"),
        ]);
    }

    private static ContentTable<int> TableOf(params string[] textIds)
    {
        return new ContentTable<int>(textIds.Select(textId => new ContentEntry<int>(textId, 0, "base")));
    }

    private static string[] TextIdsOf(ContentTable<int> table, int count)
    {
        return Enumerable.Range(0, count).Select(table.TextIdOf).ToArray();
    }
}
