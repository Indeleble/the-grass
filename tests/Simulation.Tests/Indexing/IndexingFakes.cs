using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Indexing;

namespace TheGrass.Simulation.Tests.Indexing;

internal readonly record struct ItemId(long Value) : IComparable<ItemId>
{
    public int CompareTo(ItemId other) => Value.CompareTo(other.Value);
}

/// <summary>A key that ends in the id, as the keys of ADR-0015 D8 do.</summary>
internal readonly record struct RankKey(int Rank, long Id) : IComparable<RankKey>
{
    public int CompareTo(RankKey other)
    {
        var byRank = Rank.CompareTo(other.Rank);
        return byRank != 0 ? byRank : Id.CompareTo(other.Id);
    }
}

/// <summary>Positions of the candidates; an id in <see cref="Rejected"/> does not pass the filter.</summary>
internal readonly struct PositionFilter(Dictionary<ItemId, Mm2> positions, HashSet<ItemId> rejected)
    : ICandidateFilter<ItemId>
{
    public Dictionary<ItemId, Mm2> Positions { get; } = positions;

    public HashSet<ItemId> Rejected { get; } = rejected;

    public bool TryGetPosition(ItemId id, out Mm2 position)
    {
        position = Positions[id];
        return !Rejected.Contains(id);
    }
}

/// <summary>Ranks of the live ids; records which ids were asked for, in order.</summary>
internal readonly struct RankSource(Dictionary<ItemId, int> ranks, List<ItemId> asked) : IKeySource<RankKey, ItemId>
{
    public Dictionary<ItemId, int> Ranks { get; } = ranks;

    public List<ItemId> Asked { get; } = asked;

    public bool TryGetKey(ItemId id, out RankKey key)
    {
        Asked.Add(id);
        var exists = Ranks.TryGetValue(id, out var rank);
        key = exists ? new RankKey(rank, id.Value) : default;
        return exists;
    }
}
