using System;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story geometria-compartida 005: arcs sampled by successive halving (ADR-0016 D3).
// The tests may use trigonometry as an independent oracle; the geometry itself may not.
public class ArcSamplingTests
{
    private const double ToleranceMm = 10;

    // Half the diagonal of a millimetre square: the most that rounding can move a vertex.
    private const double RoundingMm = 0.7072;

    // CA-GEO005-1
    [Theory]
    [InlineData(0, 0, 10_000, 0)]
    [InlineData(1_000, 2_000, -7_000_000, 8_000_000)]
    [InlineData(5_000, 5_000, 5_000, 5_000)]
    public void ALine_IsItsTwoEnds(int startX, int startZ, int endX, int endZ)
    {
        var vertices = Sample(new Mm2(startX, startZ), new Mm2(endX, endZ), sagittaMm: 0);

        Assert.Equal([new Mm2(startX, startZ), new Mm2(endX, endZ)], vertices);
    }

    // CA-GEO005-2, radii from 10 m to 500 m
    [Theory]
    [InlineData(20_000, 0, 10_000)]
    [InlineData(10_000, 0, 1_340)]
    [InlineData(60_000, 0, 10_000)]
    [InlineData(36_000, 48_000, -10_000)]
    [InlineData(600_000, 0, 100_000)]
    [InlineData(-600_000, -800_000, 500_000)]
    public void AnArc_HasTheFewestPowerOfTwoChordsWithinTolerance(int endX, int endZ, int sagittaMm)
    {
        var start = new Mm2(0, 0);
        var end = new Mm2(endX, endZ);
        var circle = Circle.Of(start, end, sagittaMm);

        var vertices = Sample(start, end, sagittaMm);
        var chords = vertices.Length - 1;

        Assert.Equal(circle.FewestChords(ToleranceMm), chords);
        Assert.Equal(chords, ArcSampling.ChordCount(start, end, sagittaMm));
        Assert.Equal(start, vertices[0]);
        Assert.Equal(end, vertices[^1]);

        for (var i = 0; i < chords; i++)
        {
            Assert.InRange(circle.DistanceInside(vertices[i].X, vertices[i].Z), -RoundingMm, RoundingMm);

            var middle = circle.DistanceInside(
                (vertices[i].X + vertices[i + 1].X) / 2.0, (vertices[i].Z + vertices[i + 1].Z) / 2.0);
            Assert.InRange(middle, 0, ToleranceMm + RoundingMm);
        }
    }

    // CA-GEO005-2: the number of chords changes exactly at the tolerance. On a flat arc a half keeps slightly
    // more than a quarter of the sagitta, so 40 mm needs a second halving and 39 mm does not.
    [Theory]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(39, 2)]
    [InlineData(40, 4)]
    [InlineData(-40, 4)]
    public void TheChordCount_ChangesAtTheTolerance(int sagittaMm, int chords)
    {
        Assert.Equal(chords, ArcSampling.ChordCount(new Mm2(0, 0), new Mm2(100_000, 0), sagittaMm));
    }

    [Theory]
    [InlineData(1_000, 501)]
    [InlineData(1_000, -501)]
    [InlineData(0, 1)]
    [InlineData(1_000, int.MinValue)]
    public void ASagittaOverHalfTheChord_Throws(int chordMm, int sagittaMm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ArcSampling.ChordCount(new Mm2(0, 0), new Mm2(chordMm, 0), sagittaMm));
    }

    [Fact]
    public void ABufferTooSmallForTheVertices_Throws()
    {
        var buffer = new Mm2[4];

        Assert.Throws<ArgumentException>(
            () => ArcSampling.WriteVertices(new Mm2(0, 0), new Mm2(200, 0), 100, buffer));
    }

    // CA-GEO005-3
    [Theory]
    [InlineData(0, 0, 2_000, 0, 200)]
    [InlineData(1_000, 2_000, 4_000, 6_000, -500)]
    [InlineData(7_999_999, 3, 12_345, 6_789_001, 1_234_567)]
    [InlineData(100, 900, 100, -900, 900)]
    public void TheReversedArc_GivesTheSameVerticesBackwards(int startX, int startZ, int endX, int endZ, int sagittaMm)
    {
        var start = new Mm2(startX, startZ);
        var end = new Mm2(endX, endZ);

        var forwards = Sample(start, end, sagittaMm);
        var backwards = Sample(end, start, -sagittaMm);

        Array.Reverse(backwards);
        Assert.Equal(forwards, backwards);
    }

    // Determinism: golden vectors. East is +X and south is +Z, so a positive (left) sagitta
    // on a chord going east bulges towards -Z.
    [Fact]
    public void GoldenVector_Semicircle()
    {
        var vertices = Sample(new Mm2(0, 0), new Mm2(200, 0), 100);

        Assert.Equal([new(0, 0), new(29, -71), new(100, -100), new(171, -71), new(200, 0)], vertices);
    }

    [Fact]
    public void GoldenVector_LeftArc()
    {
        var vertices = Sample(new Mm2(0, 0), new Mm2(2_000, 0), 200);

        Assert.Equal(
            [
                new(0, 0), new(241, -87), new(490, -150), new(744, -187), new(1_000, -200),
                new(1_256, -187), new(1_510, -150), new(1_759, -87), new(2_000, 0),
            ],
            vertices);
    }

    [Fact]
    public void GoldenVector_ObliqueRightArc()
    {
        var vertices = Sample(new Mm2(1_000, 2_000), new Mm2(4_000, 6_000), -500);

        Assert.Equal(
            [
                new(1_000, 2_000), new(1_188, 2_613), new(1_436, 3_204), new(1_741, 3_769), new(2_100, 4_300),
                new(2_510, 4_793), new(2_966, 5_244), new(3_464, 5_648), new(4_000, 6_000),
            ],
            vertices);
    }

    // CA-GEO005-4: the start, one point per whole step of accumulated length, and the end.
    public static TheoryData<int, int[]> StraightSpacings() => new()
    {
        { 3_000, [0, 3_000, 6_000, 9_000, 10_000] },
        { 2_500, [0, 2_500, 5_000, 7_500, 10_000] },
        { 10_000, [0, 10_000] },
        { int.MaxValue, [0, 10_000] },
    };

    [Theory]
    [MemberData(nameof(StraightSpacings))]
    public void PointsAtSpacing_OnAStraightPolyline(int spacingMm, int[] expectedX)
    {
        var points = PointsAtSpacing([new(0, 0), new(10_000, 0)], spacingMm);

        Assert.Equal(Array.ConvertAll(expectedX, x => new Mm2(x, 0)), points);
    }

    [Fact]
    public void PointsAtSpacing_AccumulateAcrossVertices()
    {
        var points = PointsAtSpacing([new(0, 0), new(3_000, 0), new(3_000, 0), new(3_000, 4_000)], 2_000);

        Assert.Equal([new(0, 0), new(2_000, 0), new(3_000, 1_000), new(3_000, 3_000), new(3_000, 4_000)], points);
    }

    [Fact]
    public void PointsAtSpacing_AreRoundedFromTheExactPosition()
    {
        var points = PointsAtSpacing([new(0, 0), new(3_000, 4_000)], 1_001);

        Assert.Equal(
            [new(0, 0), new(601, 801), new(1_201, 1_602), new(1_802, 2_402), new(2_402, 3_203), new(3_000, 4_000)],
            points);
    }

    // The legs are 1414.21 mm each: the second step falls 0.43 mm short of the end, rounds onto it
    // and must not repeat it.
    [Fact]
    public void PointsAtSpacing_DoNotRepeatTheEnd()
    {
        var points = PointsAtSpacing([new(0, 0), new(1_000, 1_000), new(2_000, 0)], 1_414);

        Assert.Equal([new(0, 0), new(1_000, 1_000), new(2_000, 0)], points);
    }

    [Fact]
    public void PointsAtSpacing_DoNotRepeatAnEndThatIsRepeatedInThePolyline()
    {
        var points = PointsAtSpacing([new(0, 0), new(1_000, 1_000), new(2_000, 0), new(2_000, 0)], 1_414);

        Assert.Equal([new(0, 0), new(1_000, 1_000), new(2_000, 0)], points);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ASpacingNotPositive_Throws(int spacingMm)
    {
        Mm2[] polyline = [new(0, 0), new(1_000, 0)];

        Assert.Throws<ArgumentOutOfRangeException>(() => ArcSampling.CountPointsAtSpacing(polyline, spacingMm));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ArcSampling.WritePointsAtSpacing(polyline, spacingMm, new Mm2[8]));
    }

    [Fact]
    public void APolylineOfFewerThanTwoVertices_Throws()
    {
        Assert.Throws<ArgumentException>(() => ArcSampling.CountPointsAtSpacing([new(0, 0)], 100));
    }

    [Fact]
    public void ABufferTooSmallForThePoints_Throws()
    {
        Mm2[] polyline = [new(0, 0), new(1_000, 0)];

        Assert.Throws<ArgumentException>(() => ArcSampling.WritePointsAtSpacing(polyline, 400, new Mm2[3]));
    }

    // Performance: everything goes to the caller's buffer.
    [Fact]
    public void Sampling_DoesNotAllocate()
    {
        var vertices = new Mm2[2_048];
        var points = new Mm2[2_048];
        SampleBoth(vertices, points);

        var before = GC.GetAllocatedBytesForCurrentThread();
        SampleBoth(vertices, points);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    private static void SampleBoth(Mm2[] vertices, Mm2[] points)
    {
        var count = ArcSampling.WriteVertices(new Mm2(0, 0), new Mm2(1_000_000, 0), 500_000, vertices);
        ArcSampling.WritePointsAtSpacing(vertices.AsSpan(0, count), 1_000, points);
    }

    private static Mm2[] Sample(Mm2 start, Mm2 end, int sagittaMm)
    {
        var buffer = new Mm2[2_048];
        var count = ArcSampling.WriteVertices(start, end, sagittaMm, buffer);

        return buffer[..count];
    }

    private static Mm2[] PointsAtSpacing(Mm2[] polyline, int spacingMm)
    {
        var buffer = new Mm2[64];
        var count = ArcSampling.WritePointsAtSpacing(polyline, spacingMm, buffer);

        Assert.Equal(count, ArcSampling.CountPointsAtSpacing(polyline, spacingMm));

        return buffer[..count];
    }

    // The true circle of an arc, from its centre and half angle.
    private sealed record Circle(double CentreX, double CentreZ, double Radius, double HalfAngle)
    {
        public static Circle Of(Mm2 start, Mm2 end, int sagittaMm)
        {
            double dx = (double)end.X - start.X;
            double dz = (double)end.Z - start.Z;
            var chord = Math.Sqrt((dx * dx) + (dz * dz));
            double sagitta = Math.Abs(sagittaMm);
            var radius = ((chord * chord / 4) + (sagitta * sagitta)) / (2 * sagitta);

            // From the middle of the chord, away from the bulge.
            var toCentre = Math.Sign(sagittaMm) * (radius - sagitta) / chord;

            return new Circle(
                ((start.X + (double)end.X) / 2) - (dz * toCentre),
                ((start.Z + (double)end.Z) / 2) + (dx * toCentre),
                radius,
                Math.Acos(1 - (sagitta / radius)));
        }

        public double DistanceInside(double x, double z) =>
            Radius - Math.Sqrt(((x - CentreX) * (x - CentreX)) + ((z - CentreZ) * (z - CentreZ)));

        public int FewestChords(double toleranceMm)
        {
            var chords = 1;
            while (Radius * (1 - Math.Cos(HalfAngle / chords)) > toleranceMm)
            {
                chords *= 2;
            }

            return chords;
        }
    }
}
