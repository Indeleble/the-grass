using System;
using System.Collections.Generic;
using System.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Tests.Support;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// CA-GEO004: tangent curve, three point curve and opening to the minimum radius (ADR-0016 D3).
// East is +X and south +Z; a positive sagitta bulges to the left of the way.
public class CurveModesTests
{
    private const int MinRadiusMm = 3_000;

    private static readonly CurveLimits Limits = new(MinRadiusMm, ToleranceMm: 1);
    private static readonly Mm2 Origin = new(0, 0);

    private static Tangent East => Tangent.Along(Origin, new Mm2(1_000, 0));

    // CA-GEO004-1

    [Theory]
    [InlineData(10_000, -10_000)]
    [InlineData(10_000, 10_000)]
    [InlineData(12_345, -4_321)]
    [InlineData(40_000, 700)]
    [InlineData(0, -10_000)]
    public void FromTangent_GivesOneArcTangentAtTheStart(int x, int z)
    {
        var end = new Mm2(x, z);

        var fit = CurveModes.FromTangent(Origin, East, end, Limits);

        var part = Assert.Single(Parts(fit));
        Assert.Equal(end, part.End);
        Assert.False(part.IsAdjusted);
        Assert.InRange(part.Primitive.SagittaMm - SagittaLeavingEast(x, z), -1.0, 1.0);
    }

    [Fact]
    public void FromTangent_WithTheEndStraightAhead_GivesALine()
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(8_000, 0), Limits);

        Assert.Equal(new FittedPart(new Mm2(8_000, 0), new Primitive(0), false), Assert.Single(Parts(fit)));
    }

    [Fact]
    public void FromTangent_OverHalfATurn_SplitsTheArcInTwo()
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(-10_000, -10_000), Limits);

        Assert.Equal(
            [
                new FittedPart(new Mm2(7_071, -17_071), new Primitive(-6_173), false),
                new FittedPart(new Mm2(-10_000, -10_000), new Primitive(-6_173), false),
            ],
            Parts(fit));
    }

    [Fact]
    public void TheTangentAtTheEndOfALine_IsThatOfTheLine()
    {
        var departure = Tangent.AtEndOf(Origin, new Mm2(3_000, -4_000), 0);

        Assert.Equal(Tangent.Along(Origin, new Mm2(3_000, -4_000)), departure);
    }

    [Theory]
    [InlineData(-2_928)]
    [InlineData(2_928)]
    [InlineData(-1_200)]
    public void ACurveAfterAnArc_ContinuesItsTangent(int sagittaMm)
    {
        var start = new Mm2(10_000, -10_000);
        var end = new Mm2(22_000, -19_000);

        var fit = CurveModes.FromTangent(start, Tangent.AtEndOf(Origin, start, sagittaMm), end, Limits);

        var part = Assert.Single(Parts(fit));
        AssertSameDirection(
            EndHeading(Origin, start, sagittaMm),
            StartHeading(start, part.End, part.Primitive.SagittaMm),
            Chord(start, part.End));
    }

    // CA-GEO004-2

    [Fact]
    public void ThreePoints_WithEqualArms_GiveOneArc()
    {
        var end = new Mm2(10_000, -10_000);

        var fit = CurveModes.ThreePoints(Origin, new Mm2(10_000, 0), end, Limits);

        Assert.Equal(new FittedPart(end, new Primitive(-2_928), false), Assert.Single(Parts(fit)));
    }

    [Fact]
    public void ThreePoints_WithUnequalArms_GiveTwoArcs()
    {
        var fit = CurveModes.ThreePoints(Origin, new Mm2(8_000, 0), new Mm2(8_000, -6_000), Limits);

        Assert.Equal(
            [
                new FittedPart(new Mm2(6_000, -2_000), new Primitive(-513), false),
                new FittedPart(new Mm2(8_000, -6_000), new Primitive(-527), false),
            ],
            Parts(fit));
    }

    [Theory]
    [InlineData(20_000, 0, 24_000, -9_000)]
    [InlineData(5_000, 0, 20_000, 14_000)]
    [InlineData(12_000, -7_000, 40_000, 3_000)]
    [InlineData(30_000, 0, 6_000, -12_000)]
    [InlineData(-20_000, -15_000, 0, -30_000)]
    public void ThreePoints_LeaveTowardsTheControlAndArriveFromItWithContinuousTangent(
        int controlX, int controlZ, int endX, int endZ)
    {
        var control = new Mm2(controlX, controlZ);
        var end = new Mm2(endX, endZ);

        var parts = Parts(CurveModes.ThreePoints(Origin, control, end, Limits));

        Assert.InRange(parts.Count, 1, 2);
        var last = parts.Count == 1 ? Origin : parts[0].End;
        Assert.Equal(end, parts[^1].End);
        AssertSameDirection(
            Heading(Origin, control),
            StartHeading(Origin, parts[0].End, parts[0].Primitive.SagittaMm),
            Chord(Origin, parts[0].End));
        AssertSameDirection(
            Heading(control, end), EndHeading(last, end, parts[^1].Primitive.SagittaMm), Chord(last, end));
        if (parts.Count == 2)
        {
            AssertSameDirection(
                EndHeading(Origin, parts[0].End, parts[0].Primitive.SagittaMm),
                StartHeading(parts[0].End, end, parts[1].Primitive.SagittaMm),
                Math.Min(Chord(Origin, parts[0].End), Chord(parts[0].End, end)));
        }
    }

    [Fact]
    public void ThreePoints_WithTheControlBetweenTheEnds_GiveALine()
    {
        var fit = CurveModes.ThreePoints(Origin, new Mm2(3_000, 0), new Mm2(9_000, 0), Limits);

        Assert.Equal(new FittedPart(new Mm2(9_000, 0), new Primitive(0), false), Assert.Single(Parts(fit)));
    }

    // CA-GEO004-3

    [Fact]
    public void ATighterArc_IsOpenedToTheMinimumRadiusKeepingItsTurn()
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(2_000, -2_000), Limits);

        // A quarter turn of radius 2 m becomes one of 3 m, with a millimetre of margin for the grid.
        Assert.Equal(
            new FittedPart(new Mm2(3_001, -3_001), new Primitive(-878), true), Assert.Single(Parts(fit)));
    }

    [Fact]
    public void AnArcOfExactlyTheMinimumRadius_IsNotAdjusted()
    {
        var end = new Mm2(MinRadiusMm, -MinRadiusMm);

        var part = Assert.Single(Parts(CurveModes.FromTangent(Origin, East, end, Limits)));

        Assert.False(part.IsAdjusted);
        Assert.Equal(end, part.End);
        Assert.True(ArcRadius.IsAtLeast(Origin, part.End, part.Primitive.SagittaMm, MinRadiusMm));
    }

    [Fact]
    public void InThreePoints_OnlyTheTighterArcIsAdjusted()
    {
        var limits = Limits with { MinRadiusMm = 6_000 };

        var fit = CurveModes.ThreePoints(Origin, new Mm2(8_000, 0), new Mm2(8_000, -6_000), limits);

        Assert.Equal(
            [
                new FittedPart(new Mm2(6_000, -2_000), new Primitive(-513), false),
                new FittedPart(new Mm2(8_400, -6_801), new Primitive(-633), true),
            ],
            Parts(fit));
    }

    [Theory]
    [InlineData(1_000)]
    [InlineData(3_000)]
    [InlineData(50_000)]
    public void EveryFittedPart_PassesTheIntegerRadiusCheckAndBuildsAStroke(int minRadiusMm)
    {
        var limits = Limits with { MinRadiusMm = minRadiusMm };
        var random = new Random(20261207);
        var solved = 0;

        for (var i = 0; i < 4_000; i++)
        {
            // Half of the cases are smaller than the radius, so that opening is exercised.
            var reach = i % 2 == 0 ? minRadiusMm * 2 : minRadiusMm * 20;
            var control = new Mm2(random.Next(-reach, reach), random.Next(-reach, reach));
            var end = new Mm2(random.Next(-reach, reach), random.Next(-reach, reach));

            solved += AssertBuildable(CurveModes.FromTangent(Origin, East, end, limits), minRadiusMm);
            solved += AssertBuildable(CurveModes.ThreePoints(Origin, control, end, limits), minRadiusMm);
        }

        Assert.True(solved > 7_900, $"Only {solved} cases had a solution.");
    }

    [Fact]
    public void ACurveWithNothingAdjusted_EndsExactlyWhereAsked_WhenTheArcsMeetHalfWayBetweenMillimetres()
    {
        // A triangle of sides 4, 13 and 15 times 1001 mm: its incentre is at (1001, -1501.5).
        var control = new Mm2(-5_005, -12_012);
        var end = new Mm2(4_004, 0);

        var parts = Parts(CurveModes.ThreePoints(Origin, control, end, Limits with { MinRadiusMm = 1_000 }));

        Assert.All(parts, part => Assert.False(part.IsAdjusted));
        Assert.Equal(end, parts[^1].End);
    }

    // CA-GEO004-4

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-5_000, 0)]
    public void FromTangent_WithoutSolution_SaysSo(int x, int z)
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(x, z), Limits);

        Assert.Equal(CurveFit.NoSolution, fit);
        Assert.False(fit.HasSolution);
        Assert.Equal(0, fit.Count);
    }

    [Fact]
    public void AnArcThatWouldLeaveTheGrid_HasNoSolution()
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(-8_000_000, -2), Limits);

        Assert.False(fit.HasSolution);
    }

    // CA-H025-1: almost straight behind, the two arcs would have a radius of some 100 km.
    [Theory]
    [InlineData(50)]
    [InlineData(-50)]
    public void FromTangent_SplitBeyondTheReach_HasNoSolution(int z)
    {
        var limits = Limits with { MaxReachMm = 2_000_000 };

        var fit = CurveModes.FromTangent(Origin, East, new Mm2(-100_000, z), limits);

        Assert.Equal(CurveFit.NoSolution, fit);
    }

    // The arc to (-8000, ±6000) is split at (5000, ±15000) from the start, 15811.4 mm away.
    [Theory]
    [InlineData(0, 6_000, 15_811, 0)]
    [InlineData(0, 6_000, 15_812, 2)]
    [InlineData(0, -6_000, 15_811, 0)]
    [InlineData(0, -6_000, 15_812, 2)]
    [InlineData(500_000, 6_000, 15_811, 0)]
    [InlineData(500_000, 6_000, 15_812, 2)]
    public void TheReach_IsMeasuredFromTheStartToTheSplit(int startAt, int z, int reachMm, int parts)
    {
        var start = new Mm2(startAt, startAt);
        var end = new Mm2(startAt - 8_000, startAt + z);

        var fit = CurveModes.FromTangent(start, East, end, Limits with { MaxReachMm = reachMm });

        Assert.Equal(parts, fit.Count);
    }

    // The arc to (-2100, 7200) is split at (3750, 5000), exactly 6250 mm away.
    [Theory]
    [InlineData(6_249, 0)]
    [InlineData(6_250, 2)]
    public void ASplitExactlyAtTheReach_IsWithinIt(int reachMm, int parts)
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(-2_100, 7_200), Limits with { MaxReachMm = reachMm });

        Assert.Equal(parts, fit.Count);
    }

    // CA-H025-2
    [Fact]
    public void FromTangent_WithNoReachDeclared_IsNotBoundedByOne()
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(-100_000, 50), Limits);

        Assert.Equal(2, fit.Count);
    }

    // CA-H025-3
    [Theory]
    [InlineData(-1, 0, null)]
    [InlineData(0, -1, null)]
    [InlineData(0, 0, -1)]
    public void NegativeLimits_AreRejected(int minRadiusMm, int toleranceMm, int? maxReachMm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CurveLimits(minRadiusMm, toleranceMm, maxReachMm));
    }

    [Fact]
    public void NegativeLimits_AreRejectedInACopyToo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Limits with { MinRadiusMm = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => Limits with { ToleranceMm = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => Limits with { MaxReachMm = -1 });
    }

    [Fact]
    public void ZeroLimits_AreValid()
    {
        var limits = new CurveLimits(MinRadiusMm: 0, ToleranceMm: 0, MaxReachMm: 0);

        Assert.Equal(0, limits.MaxReachMm);
    }

    [Theory]
    [InlineData(0, 0, 5_000, 0)]
    [InlineData(5_000, 0, 5_000, 0)]
    [InlineData(5_000, 0, 0, 0)]
    [InlineData(9_000, 0, 4_000, 0)]
    [InlineData(-2_000, 0, 4_000, 0)]
    public void ThreePoints_WithoutSolution_SaysSo(int controlX, int controlZ, int endX, int endZ)
    {
        var fit = CurveModes.ThreePoints(
            Origin, new Mm2(controlX, controlZ), new Mm2(endX, endZ), Limits);

        Assert.Equal(CurveFit.NoSolution, fit);
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    public void PointsCloserThanTheTolerance_Coincide(int distanceMm, bool hasSolution)
    {
        var limits = Limits with { ToleranceMm = 10 };

        var fit = CurveModes.FromTangent(Origin, East, new Mm2(distanceMm, 0), limits);

        Assert.Equal(hasSolution, fit.HasSolution);
    }

    [Fact]
    public void APartBeyondTheCount_CannotBeRead()
    {
        var fit = CurveModes.FromTangent(Origin, East, new Mm2(8_000, 0), Limits);

        Assert.Throws<ArgumentOutOfRangeException>(() => fit[1]);
    }

    // Boundaries (ADR-0016 D2): decided in exact integers, whichever way the curve leaves. Every case is
    // exactly on its limit, where a rounded tangent falls on either side.

    // The larger size, a radius of up to a thousand kilometres, needs products wider than 128 bits.
    [Theory]
    [InlineData(600)]
    [InlineData(600_000)]
    public void AtAnyDeparture_AnArcOfExactlyTheMinimumRadius_IsNotAdjusted(int times)
    {
        var wrong = new List<string>();
        foreach (var (x, z, length) in WholeLengthDirections())
        {
            // A quarter turn to the left whose radius is a whole number of times the length of the direction.
            var end = new Mm2(times * (x + z), times * (z - x));
            var limits = Limits with { MinRadiusMm = times * length };

            var fit = CurveModes.FromTangent(Origin, Tangent.Along(Origin, new Mm2(x, z)), end, limits);

            if (fit.Count != 1 || fit[0].IsAdjusted || fit[0].End != end)
            {
                wrong.Add($"({x}, {z})");
            }
        }

        Assert.Empty(wrong);
    }

    [Fact]
    public void AtAnyDeparture_AnEndExactlyAbeam_IsHalfATurnInOneArc()
    {
        var wrong = new List<string>();
        foreach (var (x, z, _) in WholeLengthDirections())
        {
            // Far enough for the shortest direction, of 5, to stay over the minimum radius.
            var end = new Mm2(2_000 * z, -2_000 * x);

            var fit = CurveModes.FromTangent(Origin, Tangent.Along(Origin, new Mm2(x, z)), end, Limits);

            if (fit.Count != 1 || fit[0].End != end)
            {
                wrong.Add($"({x}, {z})");
            }
        }

        Assert.Empty(wrong);
    }

    [Fact]
    public void AtAnyDeparture_AnEndExactlyTheToleranceOffTheTangent_IsAnArc()
    {
        var wrong = new List<string>();
        foreach (var (x, z, length) in WholeLengthDirections())
        {
            // 997 times along the direction and one length of it to the left.
            var end = new Mm2((997 * x) + z, (997 * z) - x);
            var limits = Limits with { ToleranceMm = length };

            var fit = CurveModes.FromTangent(Origin, Tangent.Along(Origin, new Mm2(x, z)), end, limits);

            if (fit.Count != 1 || fit[0].Primitive.SagittaMm == 0)
            {
                wrong.Add($"({x}, {z})");
            }
        }

        Assert.Empty(wrong);
    }

    [Fact]
    public void AnArcOpenedPastTheEdgeOfTheGrid_ThrowsInsteadOfWrappingRound()
    {
        var start = new Mm2(int.MaxValue - 1_000, 0);
        var end = new Mm2(int.MaxValue - 500, -500);
        var departure = Tangent.Along(Origin, new Mm2(1_000, 0));

        Assert.Throws<ArgumentOutOfRangeException>(() => CurveModes.FromTangent(start, departure, end, Limits));
    }

    [Theory]
    [InlineData(10, 2)]
    [InlineData(11, 1)]
    public void ArmsThatDifferByTheToleranceOrMore_GiveTwoArcs(int toleranceMm, int parts)
    {
        // Arms of 5000 and 5010 mm.
        var limits = new CurveLimits(MinRadiusMm: 1_000, toleranceMm);

        var fit = CurveModes.ThreePoints(Origin, new Mm2(3_000, -4_000), new Mm2(8_010, -4_000), limits);

        Assert.Equal(parts, fit.Count);
    }

    [Fact]
    public void ATangent_DoesNotDependOnHowFarItsPointsAre()
    {
        Assert.Equal(Tangent.Along(Origin, new Mm2(3, -4)), Tangent.Along(Origin, new Mm2(3_000, -4_000)));
    }

    // The hand written integers behind those decisions, against BigInteger.

    [Fact]
    public void TheWideProducts_MatchBigInteger()
    {
        var random = new Random(20261207);
        for (var i = 0; i < 10_000; i++)
        {
            var (a, b, c) = (Wide(random, 100), Wide(random, 90), Wide(random, 60));

            var product = UInt256.Product(a, b).Times(c);

            var actual = ((BigInteger)product.High << 128) + (BigInteger)product.Low;
            Assert.Equal((BigInteger)a * (BigInteger)b * (BigInteger)c, actual);
        }
    }

    [Fact]
    public void TheIntegerRoot_IsRoundedDown()
    {
        var random = new Random(20261207);
        for (var i = 0; i < 10_000; i++)
        {
            var side = Wide(random, 49) + 1;

            Assert.Equal((Int128)side, Exact.Root(side * side));
            Assert.Equal((Int128)(side - 1), Exact.Root((side * side) - 1));
        }
    }

    private static UInt128 Wide(Random random, int bits) =>
        new UInt128((ulong)random.NextInt64(), (ulong)random.NextInt64()) >> (128 - bits);

    // Performance: the ghost calls these every frame.

    [Fact]
    public void FittingACurve_DoesNotAllocate()
    {
        var control = new Mm2(8_000, 0);
        var end = new Mm2(8_000, -6_000);

        var allocated = AllocationProbe.SteadyStateBytes(100, pass =>
        {
            _ = CurveModes.FromTangent(Origin, East, end, Limits);
            _ = CurveModes.ThreePoints(Origin, control, end, Limits);
        });

        Assert.Equal(0, allocated);
    }

    // Directions whose length is a whole number, from the Pythagorean triples, in all four quadrants.
    private static IEnumerable<(int X, int Z, int Length)> WholeLengthDirections()
    {
        for (var m = 2; m <= 30; m++)
        {
            for (var n = 1; n < m; n++)
            {
                var (a, b, length) = ((m * m) - (n * n), 2 * m * n, (m * m) + (n * n));
                yield return (a, b, length);
                yield return (-b, a, length);
                yield return (-a, -b, length);
                yield return (b, -a, length);
            }
        }
    }

    private static List<FittedPart> Parts(CurveFit fit)
    {
        var parts = new List<FittedPart>();
        for (var i = 0; i < fit.Count; i++)
        {
            parts.Add(fit[i]);
        }

        return parts;
    }

    private static int AssertBuildable(CurveFit fit, int minRadiusMm)
    {
        if (!fit.HasSolution)
        {
            return 0;
        }

        var points = new List<StrokePoint> { new(Origin) };
        var primitives = new List<Primitive>();
        foreach (var part in Parts(fit))
        {
            Assert.True(
                ArcRadius.IsAtLeast(points[^1].Position, part.End, part.Primitive.SagittaMm, minRadiusMm),
                $"Too tight from {points[^1].Position}: {part}");
            points.Add(new StrokePoint(part.End));
            primitives.Add(part.Primitive);
        }

        _ = new Stroke(points.ToArray(), primitives.ToArray());

        return 1;
    }

    // The exact sagitta of the circle through the end that is tangent to the X axis at the origin.
    private static double SagittaLeavingEast(int x, int z)
    {
        var chord = Math.Sqrt(((double)x * x) + ((double)z * z));
        var halfAngle = Math.Atan2(-z, x) / 2;

        return -chord / 2 * Math.Tan(halfAngle);
    }

    // Headings are anticlockwise from east, as seen on the map.
    private static double Heading(Mm2 from, Mm2 to) => Math.Atan2((double)from.Z - to.Z, (double)to.X - from.X);

    private static double StartHeading(Mm2 start, Mm2 end, int sagittaMm) =>
        Heading(start, end) + (2 * Math.Atan(2.0 * sagittaMm / Chord(start, end)));

    private static double EndHeading(Mm2 start, Mm2 end, int sagittaMm) =>
        Heading(start, end) - (2 * Math.Atan(2.0 * sagittaMm / Chord(start, end)));

    private static double Chord(Mm2 start, Mm2 end)
    {
        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;

        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    // Two headings are the same when they put the sagitta of the chord within two millimetres: one for the
    // rounding of each arc that is compared.
    private static void AssertSameDirection(double expected, double actual, double chordMm)
    {
        var difference = Math.IEEERemainder(actual - expected, 2 * Math.PI);

        Assert.InRange(difference * chordMm / 4, -2.0, 2.0);
    }
}
