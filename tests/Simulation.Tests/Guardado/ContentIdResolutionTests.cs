using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 003: lists of content text ids, aliases and the missing id policy.
public class ContentIdResolutionTests
{
    private const string Crops = "crops";
    private const string Rocks = "rocks";

    [Fact]
    public void Resolve_GivesTheLoadIntegersOfThisRun()
    {
        // The saving run had only lentil and millet; this one has more, so every integer moved.
        var resolver = Resolver();
        resolver.Register(Crops, Table("millet", "amaranth", "nopal", "lentil"));

        var loadIds = resolver.Resolve("farming", Crops, ["lentil", "millet"]);

        Assert.Equal([1, 2], loadIds);
        Assert.Empty(resolver.Missing);
    }

    [Fact]
    public void Resolve_FollowsAnAliasToTheNewId()
    {
        var resolver = Resolver(new ContentAlias(Crops, "mijo", "millet"));
        resolver.Register(Crops, Table("lentil", "millet"));

        Assert.Equal([1], resolver.Resolve("farming", Crops, ["mijo"]));
        Assert.Empty(resolver.Missing);
    }

    [Fact]
    public void Resolve_FollowsAChainOfAliases()
    {
        var resolver = Resolver(
            new ContentAlias(Crops, "grain", "mijo"), new ContentAlias(Crops, "mijo", "millet"));
        resolver.Register(Crops, Table("millet"));

        Assert.Equal([0], resolver.Resolve("farming", Crops, ["grain"]));
    }

    [Fact]
    public void Resolve_PrefersAnExistingIdToItsAlias()
    {
        var resolver = Resolver(new ContentAlias(Crops, "lentil", "millet"));
        resolver.Register(Crops, Table("lentil", "millet"));

        Assert.Equal([0], resolver.Resolve("farming", Crops, ["lentil"]));
    }

    [Fact]
    public void Resolve_KeepsTheAliasesOfEachTableApart()
    {
        var resolver = Resolver(new ContentAlias(Rocks, "mijo", "millet"));
        resolver.Register(Crops, Table("millet"));

        resolver.Resolve("farming", Crops, ["mijo"]);

        Assert.Equal([new MissingContentId("farming", Crops, "mijo")], resolver.Missing);
    }

    [Fact]
    public void Aliases_RejectACycle() =>
        Assert.Throws<InvalidOperationException>(() => new ContentAliasTable(
            [new ContentAlias(Crops, "a", "b"), new ContentAlias(Crops, "b", "c"), new ContentAlias(Crops, "c", "a")]));

    [Fact]
    public void Aliases_RejectAnIdRenamedToItself() =>
        Assert.Throws<InvalidOperationException>(
            () => new ContentAliasTable([new ContentAlias(Crops, "a", "a")]));

    [Fact]
    public void Aliases_RejectAnIdRenamedTwice() =>
        Assert.Throws<InvalidOperationException>(() => new ContentAliasTable(
            [new ContentAlias(Crops, "a", "b"), new ContentAlias(Crops, "a", "c")]));

    [Fact]
    public void Missing_NamesEveryAbsentIdAndTheSystemThatUsesIt()
    {
        var resolver = Resolver(new ContentAlias(Crops, "mijo", "gone"));
        resolver.Register(Crops, Table("millet"));
        resolver.Register(Rocks, Table("granite"));

        var rocks = resolver.Resolve("mining", Rocks, ["basalt", "granite"]);
        var crops = resolver.Resolve("farming", Crops, ["mijo", "millet", "nopal"]);
        resolver.Resolve("storage", Crops, ["nopal"]);

        Assert.Equal([ContentRefColumn.None, 0], rocks);
        Assert.Equal([ContentRefColumn.None, 0, ContentRefColumn.None], crops);
        Assert.Equal(
            [
                new MissingContentId("farming", Crops, "mijo"),
                new MissingContentId("farming", Crops, "nopal"),
                new MissingContentId("mining", Rocks, "basalt"),
                new MissingContentId("storage", Crops, "nopal"),
            ],
            resolver.Missing);
    }

    [Fact]
    public void Missing_ListsEveryIdOfATableThisRunDoesNotHave()
    {
        var resolver = Resolver();

        resolver.Resolve("mining", Rocks, ["basalt"]);

        Assert.Equal([new MissingContentId("mining", Rocks, "basalt")], resolver.Missing);
    }

    [Fact]
    public void Resolve_IgnoresContentTheSaveDoesNotKnow()
    {
        var resolver = Resolver();
        resolver.Register(Crops, Table("amaranth", "millet"));

        Assert.Equal([1], resolver.Resolve("farming", Crops, ["millet"]));
        Assert.Empty(resolver.Missing);
    }

    [Theory]
    [InlineData("millet", "millet")]
    [InlineData("millet", "lentil")]
    public void Resolve_RejectsACorruptList(string first, string second)
    {
        var resolver = Resolver();
        resolver.Register(Crops, Table("lentil", "millet"));

        Assert.Throws<InvalidDataException>(() => resolver.Resolve("farming", Crops, [first, second]));
        Assert.Throws<InvalidDataException>(() => ContentIdList.Read(Saved(first, second)));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(-2)]
    public void LoadIdAt_RejectsAPositionOutsideTheList(int position) =>
        Assert.Throws<InvalidDataException>(() => ContentIdList.LoadIdAt([7, 8], position));

    [Theory]
    [InlineData(0, 7)]
    [InlineData(1, 8)]
    [InlineData(ContentRefColumn.None, ContentRefColumn.None)]
    public void LoadIdAt_GivesTheIntegerOfThePosition(int position, int expected) =>
        Assert.Equal(expected, ContentIdList.LoadIdAt([7, 8], position));

    [Fact]
    public void Write_PutsTheIdsOnceEachInOrdinalOrder()
    {
        var writer = new CanonicalWriter();
        ContentIdList.Write(writer, ["millet", "a_b", "lentil", "millet", "a1"]);

        var read = ContentIdList.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(["a1", "a_b", "lentil", "millet"], read);
    }

    private static ContentIdResolver Resolver(params ContentAlias[] aliases) => new(new ContentAliasTable(aliases));

    private static ContentTable<int> Table(params string[] textIds) =>
        new(textIds.Select(textId => new ContentEntry<int>(textId, 0, "base")));

    // Written by hand: the writer under test cannot produce a corrupt list.
    private static CanonicalReader Saved(params string[] textIds)
    {
        var writer = new CanonicalWriter();
        writer.WriteCount(textIds.Length);
        foreach (var textId in textIds)
        {
            writer.Write(textId);
        }

        return new CanonicalReader(writer.WrittenBytes.ToArray());
    }
}
