using System.Collections.Generic;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Indexing;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Indexing;

public sealed class EntityIdIndexingTests
{
    [Fact]
    public void A_chunk_index_keeps_settler_ids_in_the_order_of_their_value()
    {
        var index = IndexOfAnyEntity<SettlerId>();

        index.Add(0, new SettlerId(30));
        index.Add(0, new SettlerId(4));
        index.Add(0, new SettlerId(100));

        Assert.Equal([new SettlerId(4), new SettlerId(30), new SettlerId(100)], index.InChunk(0).ToArray());
    }

    [Fact]
    public void A_keyed_index_asks_for_the_keys_of_settler_ids_in_the_order_of_their_value()
    {
        var index = new KeyedIndex<RankKey, SettlerId>();
        var source = new SettlerKeys([]);

        index.MarkDirty(new SettlerId(30));
        index.MarkDirty(new SettlerId(4));
        index.MarkDirty(new SettlerId(30));
        index.Refresh(ref source);

        Assert.Equal([new SettlerId(4), new SettlerId(30)], source.Asked);
    }

    [Theory]
    [InlineData(1, 2, -1)]
    [InlineData(2, 2, 0)]
    [InlineData(3, 2, 1)]
    [InlineData(0, long.MaxValue, -1)]
    public void Settler_ids_compare_by_their_value(long left, long right, int expected)
    {
        var comparison = new SettlerId(left).CompareTo(new SettlerId(right));

        Assert.Equal(expected, int.Sign(comparison));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    public void The_comparison_operators_of_settler_ids_agree_with_their_values(long left, long right)
    {
        var (first, second) = (new SettlerId(left), new SettlerId(right));

        Assert.Equal(
            (left < right, left <= right, left > right, left >= right),
            (first < second, first <= second, first > second, first >= second));
    }

    // Compiles only while every entity id can be the id of an index (TD-137).
    private static ChunkIndex<TId> IndexOfAnyEntity<TId>()
        where TId : unmanaged, IEntityId<TId> => new(chunksX: 1, chunksZ: 1, chunkSideMm: 1);

    private readonly struct SettlerKeys(List<SettlerId> asked) : IKeySource<RankKey, SettlerId>
    {
        public List<SettlerId> Asked { get; } = asked;

        public bool TryGetKey(SettlerId id, out RankKey key)
        {
            Asked.Add(id);
            key = new RankKey(0, id.Value);
            return true;
        }
    }
}
