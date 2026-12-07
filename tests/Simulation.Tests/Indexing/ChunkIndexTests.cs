using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Indexing;
using Xunit;

namespace TheGrass.Simulation.Tests.Indexing;

public sealed class ChunkIndexTests
{
    private const int ChunksX = 4;
    private const int ChunksZ = 3;
    private const int Chunks = ChunksX * ChunksZ;
    private const int ChunkSideMm = 32_000;
    private const int RandomOperations = 3_000;
    private const int RebuildEvery = 100;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261207)]
    public void InChunk_AfterRandomChanges_MatchesAnIndexBuiltFromScratch(int seed)
    {
        var random = new Random(seed);
        var index = NewIndex();
        var chunkOf = new Dictionary<ItemId, int>();

        for (var step = 0; step < RandomOperations; step++)
        {
            ChangeAtRandom(index, chunkOf, random);

            if (step % RebuildEvery == 0)
            {
                AssertSameContent(BuiltFromScratch(chunkOf, random), index, chunkOf);
            }
        }

        AssertSameContent(BuiltFromScratch(chunkOf, random), index, chunkOf);
    }

    [Fact]
    public void InChunk_IdsAddedOutOfOrder_AreAscending()
    {
        var index = NewIndex();

        foreach (var value in new[] { 5L, 1L, 9L, 3L })
        {
            index.Add(2, new ItemId(value));
        }

        Assert.Equal([1L, 3L, 5L, 9L], ValuesIn(index, 2));
        Assert.Equal(4, index.CountIn(2));
    }

    [Fact]
    public void InChunk_NeverUsed_IsEmpty()
    {
        var index = NewIndex();

        Assert.True(index.InChunk(Chunks - 1).IsEmpty);
        Assert.Equal(0, index.CountIn(Chunks - 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Add_IdAlreadyInTheIndex_Throws(int chunk)
    {
        var index = NewIndex();
        index.Add(0, new ItemId(1));

        Assert.Throws<InvalidOperationException>(() => index.Add(chunk, new ItemId(1)));
        Assert.Equal([1L], ValuesIn(index, 0));
        Assert.Equal(chunk == 0 ? 1 : 0, index.CountIn(chunk));
    }

    [Theory]
    [InlineData(0, 2L)]
    [InlineData(1, 1L)]
    public void Remove_IdNotInThatChunk_Throws(int chunk, long id)
    {
        var index = NewIndex();
        index.Add(0, new ItemId(1));

        Assert.Throws<InvalidOperationException>(() => index.Remove(chunk, new ItemId(id)));
        Assert.Equal([1L], ValuesIn(index, 0));
    }

    [Theory]
    [InlineData(0, 2, 2L)]
    [InlineData(1, 2, 1L)]
    [InlineData(1, 1, 1L)]
    public void Move_IdNotInTheSourceChunk_ThrowsAndChangesNothing(int from, int to, long id)
    {
        var index = NewIndex();
        index.Add(0, new ItemId(1));

        Assert.Throws<InvalidOperationException>(() => index.Move(from, to, new ItemId(id)));
        Assert.Equal([1L], ValuesIn(index, 0));
        Assert.Equal(0, index.CountIn(to));
    }

    [Fact]
    public void Move_WithinTheSameChunk_KeepsTheId()
    {
        var index = NewIndex();
        index.Add(3, new ItemId(1));

        index.Move(3, 3, new ItemId(1));

        Assert.Equal([1L], ValuesIn(index, 3));
    }

    [Fact]
    public void Add_AfterARemoval_AcceptsTheIdAgain()
    {
        var index = NewIndex();
        index.Add(0, new ItemId(1));
        index.Remove(0, new ItemId(1));

        index.Add(1, new ItemId(1));

        Assert.Equal([1L], ValuesIn(index, 1));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Chunks)]
    public void EveryOperation_ChunkOutOfRange_Throws(int chunk)
    {
        var index = NewIndex();
        var id = new ItemId(1);
        index.Add(0, id);

        Assert.Throws<ArgumentOutOfRangeException>(() => index.Add(chunk, new ItemId(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => index.Remove(chunk, id));
        Assert.Throws<ArgumentOutOfRangeException>(() => index.Move(chunk, 0, id));
        Assert.Throws<ArgumentOutOfRangeException>(() => index.Move(0, chunk, id));
        Assert.Throws<ArgumentOutOfRangeException>(() => index.InChunk(chunk).Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => index.CountIn(chunk));
        Assert.Equal([1L], ValuesIn(index, 0));
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    public void Constructor_NonPositiveSize_Throws(int chunksX, int chunksZ, int chunkSideMm) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ChunkIndex<ItemId>(chunksX, chunksZ, chunkSideMm));

    private static ChunkIndex<ItemId> NewIndex() => new(ChunksX, ChunksZ, ChunkSideMm);

    private static long[] ValuesIn(ChunkIndex<ItemId> index, int chunk) =>
        index.InChunk(chunk).ToArray().Select(id => id.Value).ToArray();

    private static void ChangeAtRandom(ChunkIndex<ItemId> index, Dictionary<ItemId, int> chunkOf, Random random)
    {
        var id = new ItemId(random.Next(1, 60));
        if (!chunkOf.TryGetValue(id, out var chunk))
        {
            chunkOf[id] = random.Next(Chunks);
            index.Add(chunkOf[id], id);
        }
        else if (random.Next(3) == 0)
        {
            index.Remove(chunk, id);
            chunkOf.Remove(id);
        }
        else
        {
            chunkOf[id] = random.Next(Chunks);
            index.Move(chunk, chunkOf[id], id);
        }
    }

    // In a shuffled order, so the comparison also shows that the order of the additions does not count.
    private static ChunkIndex<ItemId> BuiltFromScratch(Dictionary<ItemId, int> chunkOf, Random random)
    {
        var rebuilt = NewIndex();
        foreach (var (id, chunk) in chunkOf.OrderBy(_ => random.Next()).ToArray())
        {
            rebuilt.Add(chunk, id);
        }

        return rebuilt;
    }

    private static void AssertSameContent(
        ChunkIndex<ItemId> rebuilt, ChunkIndex<ItemId> incremental, Dictionary<ItemId, int> chunkOf)
    {
        for (var chunk = 0; chunk < Chunks; chunk++)
        {
            var expected = chunkOf.Where(pair => pair.Value == chunk).Select(pair => pair.Key.Value).Order();
            Assert.Equal(expected, ValuesIn(incremental, chunk));
            Assert.Equal(ValuesIn(rebuilt, chunk), ValuesIn(incremental, chunk));
            Assert.Equal(rebuilt.CountIn(chunk), incremental.CountIn(chunk));
        }
    }
}
