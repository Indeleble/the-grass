using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>Saving and loading resources in the middle of a game (recursos-y-materiales 011).</summary>
public class ResourceContinuityTests
{
    private const int Steps = 600;

    // CA-REC011-1
    [Fact]
    public void SaveAndLoadHalfWay_GivesTheStateOfTheContinuousRun()
    {
        var continuous = new RandomResourceGame(audited: false);
        var reloaded = new RandomResourceGame(audited: false);

        continuous.RunSteps(Steps);
        reloaded.RunSteps(Steps / 2);

        // Without reservations, loads and piles under way at the save, it would prove little.
        Assert.Contains(reloaded.Sites.Ids, site => reloaded.Sites.KindOf(site) == SiteKind.Transit);
        Assert.Contains(reloaded.Sites.Ids, site => reloaded.Sites.KindOf(site) == SiteKind.Pile);
        Assert.Contains(
            reloaded.Sites.Ids,
            site => reloaded.Sites.LotsOf(site).Any(lot => reloaded.Sites.ReservedAt(site, lot.Variant) > 0));
        reloaded.SaveAndLoad();
        reloaded.RunSteps(Steps / 2);

        Assert.Equal(continuous.Bytes(), reloaded.Bytes());
    }

    // CA-REC011-2
    [Fact]
    public void Load_WithoutResourcesTheSaveNames_IsRejectedNamingThemAndTheSystem()
    {
        var full = ResourceFixtures.Catalogue("ash", "salt");
        var saved = new ResourceState(full);
        var storage = saved.Sites.Create(SiteKind.Storage);
        saved.Sites.Deposit(storage, Lot.Create(full, "ash", 1));
        saved.Sites.Deposit(storage, Lot.Create(full, "salt", 1));
        saved.Sites.Deposit(storage, Lot.Create(full, "stone", 1));

        var without = ResourceFixtures.Catalogue();
        var target = new ResourceState(without);
        var context = new ResolvingLoadContext(without);

        var error = Assert.Throws<InvalidDataException>(
            () => target.ImportState(new CanonicalReader(Export(saved)), target.StateVersion, context));

        Assert.Contains("'resources'", error.Message, StringComparison.Ordinal);
        Assert.Contains("'ash', 'salt'", error.Message, StringComparison.Ordinal);
        Assert.Equal(["ash", "salt"], context.Resolver.Missing.Select(missing => missing.TextId));
        Assert.Empty(target.Sites.Ids);
    }

    // CA-REC011-3
    [Theory]
    [InlineData(-1L, 0L, 0L)]
    [InlineData(0L, 0L, 0L)]
    [InlineData(5L, 6L, 0L)]
    [InlineData(5L, -1L, 0L)]
    [InlineData(5L, 3L, 3L)]
    [InlineData(5L, 1L, -1L)]
    [InlineData(5L, long.MaxValue, 2L)]
    [InlineData(5L, 1L, long.MaxValue)]
    public void Load_AWrongAmount_IsRejectedAsCorrupt(long quantity, long reserved, long committed)
    {
        var catalogue = ResourceFixtures.Catalogue();
        var target = new ResourceState(catalogue);
        var bytes = OneStorage(quantity, reserved, committed);

        Assert.Throws<InvalidDataException>(
            () => target.ImportState(
                new CanonicalReader(bytes), target.StateVersion, new CatalogueLoadContext(catalogue)));
        Assert.Empty(target.Sites.Ids);
    }

    // Written by hand, as no state can hold these amounts: one storage with stone, part reserved and part committed
    // to two groups.
    private static byte[] OneStorage(long quantity, long reserved, long committed)
    {
        var writer = new CanonicalWriter();
        writer.Write(2L);
        writer.WriteCount(1);
        writer.Write("stone");
        writer.WriteCount(1);
        writer.Write(1L);
        writer.Write((byte)SiteKind.Storage);
        writer.Write(true);
        writer.WriteCount(1);
        writer.Write(0);
        writer.Write(quantity);
        writer.WriteCount(0);
        writer.WriteCount(0);

        var holds = reserved != 0 || committed != 0;
        writer.WriteCount(holds ? 1 : 0);
        if (holds)
        {
            writer.Write(0);
            writer.Write(reserved);
            var groups = committed == 0 ? 0 : committed == long.MaxValue ? 2 : 1;
            writer.WriteCount(groups);
            for (var group = 1; group <= groups; group++)
            {
                writer.Write((long)group);
                writer.Write(committed);
            }

            writer.WriteCount(0);
        }

        return writer.WrittenBytes.ToArray();
    }

    private static byte[] Export(ResourceState state)
    {
        var writer = new CanonicalWriter();
        ((ISavableState)state).ExportState(writer);
        return writer.WrittenBytes.ToArray();
    }

    // The policy on content ids of a load: it keeps what is missing, to reject naming it all.
    private sealed class ResolvingLoadContext : ILoadContext
    {
        public ResolvingLoadContext(IContentTable<ResourceDefinition> resources)
        {
            Resolver = new ContentIdResolver(new ContentAliasTable([]));
            Resolver.Register("resources", resources);
        }

        public ContentIdResolver Resolver { get; }

        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            Resolver.Resolve("resources", table, savedTextIds);
    }
}
