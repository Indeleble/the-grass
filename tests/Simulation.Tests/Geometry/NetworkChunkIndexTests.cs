using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// CA-GEO017-1 to 3 and determinism: the stretches of the road network by chunk (ADR-0015 D1, ADR-0016 D10).
public class NetworkChunkIndexTests
{
    private const int ChunksX = 6;
    private const int ChunksZ = 5;
    private const int Side = 32_000;
    private const int Width = ChunksX * Side;
    private const int Depth = ChunksZ * Side;
    private const int Seed = 1717;

    [Fact]
    public void AxisInsideOneChunk_IsOnlyInIt()
    {
        var index = IndexOf((1, [new(Side + 10, (2 * Side) + 10), new(Side + 500, (2 * Side) + 900)]));

        Assert.Equal([Chunk(1, 2)], ChunksHolding(index, 1));
    }

    [Fact]
    public void AxisAlongTheBorderOfTwoChunks_IsInBoth()
    {
        var index = IndexOf((1, [new(100, Side), new(900, Side)]));

        Assert.Equal([Chunk(0, 0), Chunk(0, 1)], ChunksHolding(index, 1));
    }

    [Theory]
    // Down and to the right, and down and to the left: both go through the corner shared by four chunks.
    [InlineData(-100, -100, 100, 100)]
    [InlineData(100, -100, -100, 100)]
    public void AxisThroughACorner_IsInTheFourChunksThatShareIt(int fromX, int fromZ, int toX, int toZ)
    {
        var index = IndexOf((1, [new(Side + fromX, Side + fromZ), new(Side + toX, Side + toZ)]));

        Assert.Equal([Chunk(0, 0), Chunk(1, 0), Chunk(0, 1), Chunk(1, 1)], ChunksHolding(index, 1));
    }

    [Fact]
    public void LongDiagonal_SkipsTheChunksOfItsBoundsThatItDoesNotTouch()
    {
        var index = IndexOf((1, [new(10, 20), new((3 * Side) - 10, (3 * Side) - 5000)]));

        Assert.DoesNotContain(Chunk(2, 0), ChunksHolding(index, 1));
        Assert.DoesNotContain(Chunk(0, 2), ChunksHolding(index, 1));
        Assert.Contains(Chunk(1, 1), ChunksHolding(index, 1));
    }

    [Fact]
    public void AxisOnTheEdgeOfTheMap_IsInTheChunksInsideIt()
    {
        var index = IndexOf((1, [new(Width, Depth - 100), new(Width, Depth)]));

        Assert.Equal([Chunk(ChunksX - 1, ChunksZ - 1)], ChunksHolding(index, 1));
    }

    [Fact]
    public void RandomSampledAxes_AreInEveryChunkTheyTouchAndInNoOther()
    {
        var random = new Random(Seed);
        var axes = Enumerable.Range(1, 300).Select(id => (Id: (long)id, Axis: RandomAxis(random))).ToArray();

        var index = IndexOf(axes);

        foreach (var (id, axis) in axes)
        {
            var expected = Enumerable.Range(0, ChunksX * ChunksZ).Where(chunk => Touches(axis, chunk));
            Assert.Equal(expected, ChunksHolding(index, id));
        }
    }

    [Fact]
    public void ChunkLists_AreInAscendingSegmentOrder()
    {
        Mm2[] axis = [new(10, 10), new(20, 20)];

        var index = IndexOf((9, axis), (2, axis), (5, axis));

        Assert.Equal([2L, 5L, 9L], index.SegmentsIn(Chunk(0, 0)));
    }

    [Fact]
    public void RandomChanges_LeaveTheSameIndexAsBuildingItFromScratch()
    {
        var random = new Random(Seed);
        var index = NewIndex();
        var network = new SortedDictionary<long, Mm2[]>();

        for (var change = 1; change <= 600; change++)
        {
            ApplyRandomChange(random, index, network, change);

            if (change % 50 == 0)
            {
                var fromScratch = IndexOf(network.Select(pair => (pair.Key, pair.Value)).ToArray());
                Assert.Equal(Contents(fromScratch), Contents(index));
            }
        }
    }

    [Fact]
    public void OrderOfAddition_DoesNotChangeTheIndex()
    {
        var random = new Random(Seed);
        var axes = Enumerable.Range(1, 100).Select(id => (Id: (long)id, Axis: RandomAxis(random))).ToArray();
        var shuffled = axes.ToArray();
        random.Shuffle(shuffled);

        var first = IndexOf(axes);
        var second = IndexOf(shuffled);

        Assert.Equal(Contents(first), Contents(second));
        Assert.Equal(
            Ids(first.CandidatesNear(new Mm2(Side, Side), Side)),
            Ids(second.CandidatesNear(new Mm2(Side, Side), Side)));
    }

    [Fact]
    public void ChangingTheBufferThatWasAdded_DoesNotChangeTheIndex()
    {
        Mm2[] buffer = [new(10, 10), new(20, 20)];
        var index = IndexOf((1, buffer));

        buffer[0] = new(Width, Depth);

        var candidate = Assert.Single(index.CandidatesNear(new Mm2(10, 10), 0));
        Assert.Equal(new Mm2(10, 10), candidate.Polyline.Span[0]);
    }

    [Fact]
    public void NearestWithTheIndex_IsTheNearestOfTheWholeNetwork()
    {
        var random = new Random(Seed);
        var axes = Enumerable.Range(1, 80).Select(id => (Id: (long)id, Axis: RandomAxis(random))).ToArray();
        var index = IndexOf(axes);
        var whole = axes.Select(entry => new AxisCandidate(entry.Id, entry.Axis)).ToArray();
        var found = 0;

        for (var query = 0; query < 2000; query++)
        {
            var point = new Mm2(random.Next(-Side, Width + Side), random.Next(-Side, Depth + Side));
            var radius = random.Next(0, Side);

            var expected = AxisQueries.ClosestPointOnAxis(point, whole, radius);

            Assert.Equal(expected, Nearest(index, point, radius));
            found += expected is null ? 0 : 1;
        }

        // Both outcomes must be exercised for the comparison to mean anything.
        Assert.InRange(found, 100, 1900);
    }

    [Theory]
    // The axis is a chunk away from the point: just within the radius and just out of it.
    [InlineData(1000, true)]
    [InlineData(999, false)]
    public void StretchInAnotherChunk_IsFoundUpToTheRadiusIncluded(int radius, bool expected)
    {
        var index = IndexOf((1, [new(Side - 500, 100), new(Side - 500, 900)]));

        var nearest = Nearest(index, new Mm2(Side + 500, 500), radius);

        Assert.Equal(expected, nearest is not null);
    }

    [Fact]
    public void FootThatRoundsOntoAChunkBorder_IsFoundFromTheOtherSide()
    {
        // The foot is 0.4 mm before the border, in the first chunk, and rounds onto the border.
        var index = IndexOf((1, [new(Side - 1, 0), new(Side, 10)]));

        var nearest = Nearest(index, new Mm2(Side + 1, 6), 1);

        Assert.Equal(new Mm2(Side, 6), nearest?.Position);
    }

    [Fact]
    public void EquallyCloseStretches_TheLowerIdWins()
    {
        var index = IndexOf(
            (8, [new(Side + 100, 0), new(Side + 100, 500)]),
            (3, [new(Side - 100, 0), new(Side - 100, 500)]));

        var nearest = Nearest(index, new Mm2(Side, 200), 100);

        Assert.Equal(3, nearest?.SegmentId);
    }

    [Fact]
    public void StretchFarFromThePoint_IsNotACandidate()
    {
        var index = IndexOf(
            (1, [new(10, 10), new(20, 20)]),
            (2, [new(Width - 20, Depth - 20), new(Width - 10, Depth - 10)]));

        Assert.Equal([1L], Ids(index.CandidatesNear(new Mm2(500, 500), 1000)));
    }

    [Fact]
    public void StretchInSeveralChunks_IsACandidateOnce()
    {
        var index = IndexOf((1, [new(10, 10), new(Width - 10, Depth - 10)]));

        Assert.Equal([1L], Ids(index.CandidatesNear(new Mm2(Side, Side), int.MaxValue)));
    }

    [Fact]
    public void RemovedStretch_IsNoLongerAnywhere()
    {
        var index = IndexOf((1, [new(10, 10), new(Width - 10, Depth - 10)]));

        index.Remove(1);

        Assert.Empty(ChunksHolding(index, 1));
        Assert.Empty(index.CandidatesNear(new Mm2(10, 10), 0));
    }

    [Fact]
    public void AddingAStretchTwice_Throws()
    {
        var index = IndexOf((1, [new(10, 10), new(20, 20)]));

        Assert.Throws<InvalidOperationException>(
            () => index.Add(1, new Mm2[] { new(Side + 10, 10), new(Side + 20, 20) }));
    }

    [Fact]
    public void ChangingOrRemovingAnUnknownStretch_Throws()
    {
        var index = NewIndex();

        Assert.Throws<InvalidOperationException>(() => index.Remove(1));
        Assert.Throws<InvalidOperationException>(() => index.Replace(1, new Mm2[] { new(1, 1), new(2, 2) }));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(Width + 1, 0)]
    [InlineData(0, Depth + 1)]
    public void VertexOutsideTheMap_ThrowsAndLeavesTheIndexAsItWas(int x, int z)
    {
        var index = IndexOf((1, [new(10, 10), new(20, 20)]));
        var before = Contents(index);
        Mm2[] outside = [new(10, 10), new(x, z)];

        Assert.Throws<ArgumentOutOfRangeException>(() => index.Add(2, outside));
        Assert.Throws<ArgumentOutOfRangeException>(() => index.Replace(1, outside));

        Assert.Equal(before, Contents(index));
    }

    [Fact]
    public void AxisWithOneVertex_Throws()
    {
        var index = NewIndex();

        Assert.Throws<ArgumentException>(() => index.Add(1, new Mm2[] { new(1, 1) }));
    }

    [Fact]
    public void NegativeRadius_Throws()
    {
        var index = NewIndex();

        Assert.Throws<ArgumentOutOfRangeException>(() => index.CandidatesNear(new Mm2(0, 0), -1));
    }

    private static NetworkChunkIndex NewIndex() => new(ChunksX, ChunksZ, Side);

    private static NetworkChunkIndex IndexOf(params (long Id, Mm2[] Axis)[] axes)
    {
        var index = NewIndex();
        foreach (var (id, axis) in axes)
        {
            index.Add(id, axis);
        }

        return index;
    }

    private static int Chunk(int x, int z) => (z * ChunksX) + x;

    private static int[] ChunksHolding(NetworkChunkIndex index, long segmentId) =>
        Enumerable.Range(0, ChunksX * ChunksZ)
            .Where(chunk => index.SegmentsIn(chunk).Contains(segmentId))
            .ToArray();

    private static string[] Contents(NetworkChunkIndex index) =>
        Enumerable.Range(0, ChunksX * ChunksZ)
            .Select(chunk => $"{chunk}: {string.Join(',', index.SegmentsIn(chunk))}")
            .ToArray();

    private static long[] Ids(IEnumerable<AxisCandidate> candidates) =>
        candidates.Select(candidate => candidate.SegmentId).ToArray();

    private static AxisPoint? Nearest(NetworkChunkIndex index, Mm2 point, int radius) =>
        AxisQueries.ClosestPointOnAxis(point, index.CandidatesNear(point, radius), radius);

    private static void ApplyRandomChange(
        Random random, NetworkChunkIndex index, SortedDictionary<long, Mm2[]> network, long newId)
    {
        var kind = network.Count == 0 ? 0 : random.Next(3);
        var id = kind == 0 ? newId : network.Keys.ElementAt(random.Next(network.Count));

        if (kind == 2)
        {
            index.Remove(id);
            network.Remove(id);
            return;
        }

        var axis = RandomAxis(random);
        if (kind == 0)
        {
            index.Add(id, axis);
        }
        else
        {
            index.Replace(id, axis);
        }

        network[id] = axis;
    }

    // A sampled arc, kept far enough from the edge for its bulge to stay on the map. One in four starts
    // and ends on chunk borders, so that borders and corners come up often.
    private static Mm2[] RandomAxis(Random random)
    {
        const int Margin = Side;
        var onBorders = random.Next(4) == 0;
        var start = RandomPoint(random, Margin, onBorders);
        var end = RandomPoint(random, Margin, onBorders);
        var halfChord = (int)(Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Z - start.Z, 2)) / 2);
        var sagittaLimit = Math.Min(halfChord, Margin);
        var sagitta = onBorders ? 0 : random.Next(-sagittaLimit, sagittaLimit + 1);

        var axis = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
        ArcSampling.WriteVertices(start, end, sagitta, axis);

        return axis;
    }

    private static Mm2 RandomPoint(Random random, int margin, bool onBorders) => onBorders
        ? new(Side * random.Next(1, ChunksX), Side * random.Next(1, ChunksZ))
        : new(random.Next(margin, Width - margin), random.Next(margin, Depth - margin));

    // Oracle for "the axis touches the chunk", borders included: clips each chord to the square with exact
    // fractions, a different method from asking on which side of the chord the corners fall.
    private static bool Touches(Mm2[] axis, int chunk)
    {
        long minX = (long)(chunk % ChunksX) * Side;
        long minZ = (long)(chunk / ChunksX) * Side;

        for (var i = 1; i < axis.Length; i++)
        {
            var enter = new Fraction(0, 1);
            var leave = new Fraction(1, 1);
            if (Clip(axis[i - 1].X, axis[i].X, minX, ref enter, ref leave)
                && Clip(axis[i - 1].Z, axis[i].Z, minZ, ref enter, ref leave)
                && !leave.IsBefore(enter))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Clip(long from, long to, long min, ref Fraction enter, ref Fraction leave)
    {
        var delta = to - from;
        if (delta == 0)
        {
            return from >= min && from <= min + Side;
        }

        var near = Fraction.Of((delta > 0 ? min : min + Side) - from, delta);
        var far = Fraction.Of((delta > 0 ? min + Side : min) - from, delta);
        enter = enter.IsBefore(near) ? near : enter;
        leave = far.IsBefore(leave) ? far : leave;

        return true;
    }

    private readonly record struct Fraction(long Numerator, long Denominator)
    {
        public static Fraction Of(long numerator, long denominator) =>
            denominator < 0 ? new(-numerator, -denominator) : new(numerator, denominator);

        public bool IsBefore(Fraction other) =>
            (Int128)Numerator * other.Denominator < (Int128)other.Numerator * Denominator;
    }
}
