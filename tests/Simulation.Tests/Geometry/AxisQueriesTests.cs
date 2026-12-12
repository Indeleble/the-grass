using System;
using System.Buffers;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// CA-GEO009-1 to 3, determinism and cost: the closest point of the sampled axes (ADR-0016 D10).
public class AxisQueriesTests
{
    // Any reach that leaves none of the candidates of a test out.
    private const int Reach = 100_000;

    // East along the north, then south: 3000 mm and 4000 mm.
    private static readonly Mm2[] Corner = [new(0, 0), new(3000, 0), new(3000, 4000)];

    [Theory]
    // Beside the first chord and beside the second, whose length adds to that of the first.
    [InlineData(1000, -200, 1000, 0, 1000, 40_000)]
    [InlineData(3100, 2500, 3000, 2500, 5500, 10_000)]
    // On the axis.
    [InlineData(3000, 1000, 3000, 1000, 4000, 0)]
    // Before the start, past the end and outside the bend: the vertex.
    [InlineData(-300, 400, 0, 0, 0, 250_000)]
    [InlineData(3300, 4400, 3000, 4000, 7000, 250_000)]
    [InlineData(3300, -400, 3000, 0, 3000, 250_000)]
    public void PointBesideAStretch_GivesTheAxisPointTheLengthAndTheSquaredDistance(
        int x, int z, int axisX, int axisZ, int lengthMm, long squaredDistance)
    {
        var found = AxisQueries.ClosestPointOnAxis(new Mm2(x, z), [Candidate(7, Corner)], Reach);

        Assert.Equal(new AxisPoint(7, new Mm2(axisX, axisZ), lengthMm, squaredDistance), found);
    }

    [Fact]
    public void ProjectionBetweenMillimetres_IsRoundedBeforeTheDistanceIsTaken()
    {
        // The foot of the perpendicular is (1.6, 0.8), at 1.789 mm along; the distance is from (2, 1).
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(2, 0), [Candidate(1, new(0, 0), new(4, 2))], Reach);

        Assert.Equal(new AxisPoint(1, new Mm2(2, 1), 2, 1), found);
    }

    [Fact]
    public void LengthAlong_IsRoundedOnce_NotChordByChord()
    {
        // Three diagonals of 1.414 mm: 4.243 mm in all, where rounding each would give 3.
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(3, 3), [Candidate(1, new(0, 0), new(1, 1), new(2, 2), new(3, 3))], Reach);

        Assert.Equal(4, found?.LengthAlongMm);
    }

    [Fact]
    public void PointAcrossTheWholeMap_IsExact()
    {
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(8_000_000, 0), [Candidate(1, new(0, 0), new(8_000_000, 8_000_000))], int.MaxValue);

        Assert.Equal(
            new AxisPoint(1, new Mm2(4_000_000, 4_000_000), 5_656_854, 32_000_000_000_000), found);
    }

    [Fact]
    public void RepeatedVertex_IsAChordWithoutLength()
    {
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(500, 100), [Candidate(1, new(0, 0), new(0, 0), new(1000, 0))], Reach);

        Assert.Equal(new AxisPoint(1, new Mm2(500, 0), 500, 10_000), found);
    }

    [Fact]
    public void SampledArc_GivesAVertexOfItsPolyline()
    {
        var start = new Mm2(0, 0);
        var end = new Mm2(10_000, 0);
        var vertices = new Mm2[ArcSampling.ChordCount(start, end, 2000) + 1];
        ArcSampling.WriteVertices(start, end, 2000, vertices);

        // Straight above the middle of an arc that bulges towards -Z.
        var found = AxisQueries.ClosestPointOnAxis(new Mm2(5000, -2500), [Candidate(1, vertices)], Reach);

        Assert.Equal(new Mm2(5000, -2000), found?.Position);
        Assert.Equal(250_000, found?.SquaredDistanceMm2);
    }

    [Fact]
    public void NearerStretch_WinsWhateverItsIdentifier()
    {
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(500, 400),
            [Candidate(1, new(0, 1000), new(1000, 1000)), Candidate(2, new(0, 0), new(1000, 0))],
            Reach);

        Assert.Equal(2, found?.SegmentId);
    }

    [Theory]
    [InlineData(3, 5_000_000_000)]
    [InlineData(5_000_000_000, 3)]
    public void TieBetweenStretches_GoesToTheLowerIdentifier(long first, long second)
    {
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(500, 500),
            [Candidate(first, new(0, 0), new(1000, 0)), Candidate(second, new(0, 1000), new(1000, 1000))],
            Reach);

        Assert.Equal(3, found?.SegmentId);
    }

    [Fact]
    public void TieWithinAStretch_GoesToTheShortestLengthAlong()
    {
        // A U turn with the asked point as far from its three sides: 500, 1500 and 2500 mm along.
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(500, 500), [Candidate(1, new(0, 0), new(1000, 0), new(1000, 1000), new(0, 1000))], 500);

        Assert.Equal(new AxisPoint(1, new Mm2(500, 0), 500, 250_000), found);
    }

    [Fact]
    public void NoCandidates_GivesNone()
    {
        Assert.Null(AxisQueries.ClosestPointOnAxis(new Mm2(0, 0), [], Reach));
    }

    [Theory]
    // The point is 500 mm from the axis: the maximum distance itself is still within reach.
    [InlineData(500, true)]
    [InlineData(499, false)]
    [InlineData(0, false)]
    public void StretchBeyondTheMaximumDistance_GivesNone(int maxDistanceMm, bool isFound)
    {
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(300, 400), [Candidate(1, new(-1000, 0), new(0, 0))], maxDistanceMm);

        Assert.Equal(isFound, found.HasValue);
    }

    [Fact]
    public void PointOnTheAxis_IsFoundWithNoDistanceAllowed()
    {
        var found = AxisQueries.ClosestPointOnAxis(new Mm2(3000, 1000), [Candidate(1, Corner)], 0);

        Assert.Equal(new Mm2(3000, 1000), found?.Position);
    }

    [Fact]
    public void NegativeMaximumDistance_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => AxisQueries.ClosestPointOnAxis(new Mm2(0, 0), [], -1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AxisWithFewerThanTwoVertices_Throws(int vertices)
    {
        var candidate = Candidate(1, Corner[..vertices]);

        Assert.Throws<ArgumentException>(
            () => AxisQueries.ClosestPointOnAxis(new Mm2(0, 0), [candidate], Reach));
    }

    [Fact]
    public void Result_DoesNotDependOnTheOrderOfTheCandidates()
    {
        // Ties between stretches and a stretch given twice, as an index by chunks may do.
        AxisCandidate[] candidates =
        [
            Candidate(4, new(0, 0), new(1000, 0)),
            Candidate(2, new(0, 1000), new(1000, 1000)),
            Candidate(1, new(700, 500), new(700, 5000)),
            Candidate(2, new(0, 1000), new(1000, 1000)),
            Candidate(7, new(1000, 1000), new(0, 1000)),
        ];

        // A fixed seed: the same shuffles on every run.
        var random = new Random(20261207);
        for (var shuffle = 0; shuffle < 50; shuffle++)
        {
            var shuffled = candidates.OrderBy(_ => random.Next()).ToArray();

            var found = AxisQueries.ClosestPointOnAxis(new Mm2(100, 500), shuffled, Reach);

            Assert.Equal(new AxisPoint(2, new Mm2(100, 1000), 100, 250_000), found);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void EachCandidate_IsReadOnce(int count)
    {
        var axis = new CountingAxis(Corner);
        var candidates = Enumerable.Range(0, count).Select(id => new AxisCandidate(id, axis.Memory)).ToArray();
        var readsToBuild = axis.Reads;

        AxisQueries.ClosestPointOnAxis(new Mm2(0, 0), candidates, Reach);

        Assert.Equal(count, axis.Reads - readsToBuild);
    }

    // CA-GEO020-1: chords of 2.1 km whose exact foot is at half a millimetre, where the product of a
    // projection in doubles passes 2^53 and the foot came out one millimetre short.
    [Theory]
    [InlineData(1_500_001, 4005, 0, 2003, 2003)]
    [InlineData(-1_500_001, -4005, 0, -2003, -2003)]
    [InlineData(1_500_001, 0, 4009, 2005, 2005)]
    public void FootAtHalfAMillimetreOfALongChord_IsRoundedAwayFromZero(
        int end, int x, int z, int axisX, int axisZ)
    {
        var found = AxisQueries.ClosestPointOnAxis(
            new Mm2(x, z), [Candidate(1, new(0, 0), new(end, end))], Reach);

        Assert.Equal(new Mm2(axisX, axisZ), found?.Position);
    }

    // CA-GEO020-2: chords of up to 8 km against the same foot computed with unbounded integers. Half of them
    // are diagonals, whose feet fall at half a millimetre for half of the points.
    [Fact]
    public void FootOfRandomChords_IsTheExactOneRoundedOnce()
    {
        var random = new Random(20261212);

        for (var trial = 0; trial < 20_000; trial++)
        {
            var (start, end) = RandomChord(random, diagonal: trial % 2 == 0);
            var point = PointBeside(random, start, end);

            var found = AxisQueries.ClosestPointOnAxis(point, [Candidate(1, start, end)], int.MaxValue);

            var expected = ExactFoot(start, end, point);
            Assert.True(
                expected == found?.Position,
                $"trial {trial}: {start} to {end}, {point}: expected {expected}, found {found?.Position}");
        }
    }

    private static (Mm2 Start, Mm2 End) RandomChord(Random random, bool diagonal)
    {
        // Each component within 5 600 000 mm keeps the chord under 8 km.
        const int Component = 5_600_000;
        var start = new Mm2(random.Next(-Component, Component), random.Next(-Component, Component));
        var dx = random.Next(-Component, Component);
        var dz = diagonal ? (random.Next(2) == 0 ? dx : -dx) : random.Next(-Component, Component);

        return (start, new Mm2(start.X + dx, start.Z + dz));
    }

    // Near the start or anywhere along the chord, a few metres off it at most.
    private static Mm2 PointBeside(Random random, Mm2 start, Mm2 end)
    {
        var part = random.NextDouble() * (random.Next(2) == 0 ? 0.01 : 1);

        return new Mm2(
            start.X + (int)((end.X - start.X) * part) + random.Next(-5000, 5001),
            start.Z + (int)((end.Z - start.Z) * part) + random.Next(-5000, 5001));
    }

    private static Mm2 ExactFoot(Mm2 start, Mm2 end, Mm2 point)
    {
        BigInteger dx = end.X - (long)start.X;
        BigInteger dz = end.Z - (long)start.Z;
        var lengthSquared = (dx * dx) + (dz * dz);
        var projection = (dx * (point.X - (long)start.X)) + (dz * (point.Z - (long)start.Z));
        projection = BigInteger.Max(0, BigInteger.Min(projection, lengthSquared));

        return new Mm2(
            RoundedAwayFromZero((start.X * lengthSquared) + (dx * projection), lengthSquared),
            RoundedAwayFromZero((start.Z * lengthSquared) + (dz * projection), lengthSquared));
    }

    private static int RoundedAwayFromZero(BigInteger dividend, BigInteger divisor)
    {
        var magnitude = ((BigInteger.Abs(dividend) * 2) + divisor) / (divisor * 2);

        return (int)(dividend.Sign * magnitude);
    }

    private static AxisCandidate Candidate(long id, params Mm2[] polyline) => new(id, polyline);

    // Memory that counts how many times its content is asked for.
    private sealed class CountingAxis(Mm2[] vertices) : MemoryManager<Mm2>
    {
        public int Reads { get; private set; }

        public override Span<Mm2> GetSpan()
        {
            Reads++;

            return vertices;
        }

        public override MemoryHandle Pin(int elementIndex = 0) => throw new NotSupportedException();

        public override void Unpin() => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
        }
    }
}
