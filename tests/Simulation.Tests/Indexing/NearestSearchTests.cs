using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Indexing;
using Xunit;

namespace TheGrass.Simulation.Tests.Indexing;

public sealed class NearestSearchTests
{
    private const int ChunksX = 9;
    private const int ChunksZ = 7;
    private const int SideMm = 1_000;
    private const int Cases = 400;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20261207)]
    public void TryFindNearest_RandomCandidates_MatchesTheExhaustiveSearch(int seed)
    {
        var random = new Random(seed);
        for (var round = 0; round < Cases; round++)
        {
            // A coarse lattice of positions makes ties of distance frequent.
            var latticeMm = round % 2 == 0 ? SideMm / 2 : 1;
            var candidates = RandomCandidates(random, random.Next(0, 40), latticeMm);
            var rejected = candidates.Keys.Where(_ => random.Next(3) == 0).ToHashSet();
            var origin = RandomPosition(random, latticeMm);

            AssertMatchesExhaustive(candidates, rejected, origin, random);
        }
    }

    [Fact]
    public void TryFindNearest_NearestInALaterRing_IsFound()
    {
        // The candidate in the diagonal chunk of ring 1 is farther than the one straight ahead in ring 2.
        var candidates = new Dictionary<ItemId, Mm2>
        {
            [new ItemId(1)] = new(1_999, 1_999),
            [new ItemId(2)] = new(2_001, 999),
        };

        var found = Find(candidates, [], new Mm2(999, 999), out var best);

        Assert.True(found);
        Assert.Equal(new ItemId(2), best);
    }

    [Theory]
    [InlineData(1L, 2L)]
    [InlineData(2L, 1L)]
    public void TryFindNearest_TieAcrossRings_TakesTheLowestId(long idNear, long idFar)
    {
        // Equal squared distances (1000² + 335² = 1001² + 332²), the first in ring 1 and the second in ring 2.
        var candidates = new Dictionary<ItemId, Mm2>
        {
            [new ItemId(idNear)] = new(1_999, 835),
            [new ItemId(idFar)] = new(2_000, 832),
        };

        Find(candidates, [], new Mm2(999, 500), out var best);

        Assert.Equal(new ItemId(1), best);
    }

    [Theory]
    [InlineData(-5_000, -5_000)]
    [InlineData(ChunksX * SideMm, ChunksZ * SideMm)]
    [InlineData(50_000, 500)]
    public void TryFindNearest_OriginOnOrBeyondTheEdge_MatchesTheExhaustiveSearch(int x, int z)
    {
        var random = new Random(7);
        var candidates = RandomCandidates(random, 30, 1);

        AssertMatchesExhaustive(candidates, [], new Mm2(x, z), random);
    }

    [Fact]
    public void TryFindNearest_NoCandidates_ReturnsFalseAndDefault()
    {
        var found = Find([], [], new Mm2(0, 0), out var best);

        Assert.False(found);
        Assert.Equal(default, best);
    }

    [Fact]
    public void TryFindNearest_AllRejected_ReturnsFalseAndDefault()
    {
        var candidates = new Dictionary<ItemId, Mm2> { [new ItemId(4)] = new(500, 500) };

        var found = Find(candidates, [new ItemId(4)], new Mm2(500, 500), out var best);

        Assert.False(found);
        Assert.Equal(default, best);
    }

    private static bool Find(
        Dictionary<ItemId, Mm2> candidates, HashSet<ItemId> rejected, Mm2 origin, out ItemId best)
    {
        var filter = new PositionFilter(candidates, rejected);
        return NearestSearch.TryFindNearest(IndexOf(candidates.Keys, candidates), origin, ref filter, out best);
    }

    private static ChunkIndex<ItemId> IndexOf(IEnumerable<ItemId> order, Dictionary<ItemId, Mm2> positions)
    {
        var index = new ChunkIndex<ItemId>(ChunksX, ChunksZ, SideMm);
        foreach (var id in order)
        {
            index.Add(ChunkOf(positions[id]), id);
        }

        return index;
    }

    private static int ChunkOf(Mm2 position) => (position.Z / SideMm * ChunksX) + (position.X / SideMm);

    private static Dictionary<ItemId, Mm2> RandomCandidates(Random random, int count, int latticeMm) =>
        Enumerable.Range(1, count)
            .ToDictionary(id => new ItemId(id), _ => RandomPosition(random, latticeMm));

    private static Mm2 RandomPosition(Random random, int latticeMm) => new(
        random.Next(0, ChunksX * SideMm / latticeMm) * latticeMm,
        random.Next(0, ChunksZ * SideMm / latticeMm) * latticeMm);

    private static void AssertMatchesExhaustive(
        Dictionary<ItemId, Mm2> candidates, HashSet<ItemId> rejected, Mm2 origin, Random random)
    {
        var expected = candidates
            .Where(pair => !rejected.Contains(pair.Key))
            .OrderBy(pair => SquaredDistance(origin, pair.Value))
            .ThenBy(pair => pair.Key.Value)
            .Select(pair => pair.Key)
            .ToArray();
        var filter = new PositionFilter(candidates, rejected);
        var shuffled = IndexOf(candidates.Keys.OrderBy(_ => random.Next()).ToArray(), candidates);

        var found = NearestSearch.TryFindNearest(shuffled, origin, ref filter, out var best);

        Assert.Equal(expected.Length > 0, found);
        Assert.Equal(expected.FirstOrDefault(), best);
    }

    private static long SquaredDistance(Mm2 from, Mm2 to)
    {
        long x = to.X - from.X;
        long z = to.Z - from.Z;
        return (x * x) + (z * z);
    }
}
