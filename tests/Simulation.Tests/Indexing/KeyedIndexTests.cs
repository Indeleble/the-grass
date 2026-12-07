using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Indexing;
using Xunit;

namespace TheGrass.Simulation.Tests.Indexing;

public sealed class KeyedIndexTests
{
    private const int Rounds = 400;
    private const int Ids = 50;
    private const int Ranks = 5;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261207)]
    public void Refresh_AfterRandomChanges_MatchesAnIndexBuiltFromScratch(int seed)
    {
        var random = new Random(seed);
        var index = new KeyedIndex<RankKey, ItemId>();
        var source = new RankSource([], []);

        for (var round = 0; round < Rounds; round++)
        {
            for (var change = random.Next(1, 6); change > 0; change--)
            {
                ChangeAtRandom(index, source.Ranks, random);
            }

            index.Refresh(ref source);

            var expected = source.Ranks.Select(pair => new RankKey(pair.Value, pair.Key.Value)).Order();
            Assert.Equal(expected, index.Keys.ToArray());
            Assert.Equal(BuiltFromScratch(source, random), index.Keys.ToArray());
        }
    }

    [Fact]
    public void Refresh_MarkedInAnyOrder_AsksOnceForEachMarkedIdInIdOrder()
    {
        var index = new KeyedIndex<RankKey, ItemId>();
        var source = new RankSource(new() { [new(1)] = 0, [new(2)] = 0, [new(7)] = 0 }, []);

        foreach (var value in new[] { 7L, 2L, 7L, 9L, 2L })
        {
            index.MarkDirty(new ItemId(value));
        }

        index.Refresh(ref source);

        Assert.Equal([2L, 7L, 9L], source.Asked.Select(id => id.Value));
        Assert.Equal([new RankKey(0, 2), new RankKey(0, 7)], index.Keys.ToArray());
    }

    [Fact]
    public void Refresh_WithoutMarks_DoesNotCallTheSource()
    {
        var index = new KeyedIndex<RankKey, ItemId>();
        var source = new RankSource(new() { [new(1)] = 0 }, []);
        index.Refresh(ref source);
        Assert.Empty(source.Asked);

        index.MarkDirty(new ItemId(1));
        index.Refresh(ref source);
        source.Asked.Clear();
        index.Refresh(ref source);

        Assert.Empty(source.Asked);
        Assert.Equal([new RankKey(0, 1)], index.Keys.ToArray());
    }

    [Fact]
    public void Keys_BeforeARefresh_DoNotChange()
    {
        var index = new KeyedIndex<RankKey, ItemId>();
        var source = new RankSource(new() { [new(1)] = 3 }, []);
        index.MarkDirty(new ItemId(1));
        Assert.True(index.Keys.IsEmpty);
        index.Refresh(ref source);

        source.Ranks[new ItemId(1)] = 4;
        index.MarkDirty(new ItemId(1));

        Assert.Equal([new RankKey(3, 1)], index.Keys.ToArray());
    }

    private static void ChangeAtRandom(
        KeyedIndex<RankKey, ItemId> index, Dictionary<ItemId, int> ranks, Random random)
    {
        var id = new ItemId(random.Next(1, Ids));
        if (random.Next(3) == 0)
        {
            ranks.Remove(id);
        }
        else
        {
            ranks[id] = random.Next(Ranks);
        }

        index.MarkDirty(id);
    }

    private static RankKey[] BuiltFromScratch(RankSource source, Random random)
    {
        var rebuilt = new KeyedIndex<RankKey, ItemId>();
        foreach (var id in source.Ranks.Keys.OrderBy(_ => random.Next()).ToArray())
        {
            rebuilt.MarkDirty(id);
        }

        var fresh = new RankSource(source.Ranks, []);
        rebuilt.Refresh(ref fresh);
        return rebuilt.Keys.ToArray();
    }
}
