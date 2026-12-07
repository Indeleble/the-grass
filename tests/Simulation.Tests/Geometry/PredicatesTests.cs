using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// CA-GEO002-1 to 5: discrete decisions in exact integers (ADR-0016 D2). East is +X and south is +Z.
public class PredicatesTests
{
    // The far side of the largest map, in millimetres (8 km).
    private const int Far = 8_000_000;

    // A square of side 1000 with a notch cut into its south side, so that it is not convex.
    private static readonly Mm2[] Notched =
        [new(0, 0), new(1000, 0), new(1000, 1000), new(500, 500), new(0, 1000)];

    [Theory]
    // Walking east along the north edge, the south of the map is on the right and the north on the left.
    [InlineData(0, 0, Far, 0, Far, Far, -1)]
    [InlineData(0, Far, Far, Far, 0, 0, 1)]
    [InlineData(0, 0, Far, Far, Far, 0, 1)]
    [InlineData(0, 0, Far, Far, 0, Far, -1)]
    [InlineData(Far, Far, 0, 0, 0, Far, 1)]
    // Collinear: between the ends, on an end and beyond them.
    [InlineData(0, 0, Far, Far, 4_000_000, 4_000_000, 0)]
    [InlineData(0, 0, Far, Far, Far, Far, 0)]
    [InlineData(0, 0, 4_000_000, 4_000_000, Far, Far, 0)]
    // The line passes half a millimetre from the point.
    [InlineData(0, 0, Far, Far - 1, 4_000_000, 3_999_999, 1)]
    [InlineData(0, 0, Far, Far - 1, 4_000_000, 4_000_000, -1)]
    public void Side_AcrossTheWholeMap_GivesTheExactSign(
        int startX, int startZ, int endX, int endZ, int pointX, int pointZ, int expected)
    {
        var start = new Mm2(startX, startZ);
        var end = new Mm2(endX, endZ);
        var point = new Mm2(pointX, pointZ);

        Assert.Equal(expected, Predicates.Side(start, end, point));
        Assert.Equal(expected, Predicates.Orientation(start, end, point));
        Assert.Equal(-expected, Predicates.Side(end, start, point));
    }

    [Fact]
    public void Orientation_OfCoincidentPoints_IsZero()
    {
        var corner = new Mm2(Far, Far);

        Assert.Equal(0, Predicates.Orientation(corner, corner, new Mm2(0, 0)));
    }

    [Fact]
    public void Orientation_BeyondWhatLongHolds_ThrowsInsteadOfGivingAWrongSign()
    {
        var start = new Mm2(int.MinValue, int.MinValue);

        Assert.Throws<OverflowException>(() => Predicates.Orientation(
            start, new Mm2(int.MaxValue, int.MinValue), new Mm2(int.MinValue, int.MaxValue)));
    }

    [Theory]
    [InlineData(500, 250, PointLocation.Inside)]
    [InlineData(100, 700, PointLocation.Inside)]
    [InlineData(500, 499, PointLocation.Inside)]
    [InlineData(500, 501, PointLocation.Outside)]
    [InlineData(500, 800, PointLocation.Outside)]
    [InlineData(-1, 500, PointLocation.Outside)]
    [InlineData(1001, 500, PointLocation.Outside)]
    // Level with a vertex: a ray through it must not count it twice.
    [InlineData(-1, 0, PointLocation.Outside)]
    [InlineData(200, 500, PointLocation.Inside)]
    [InlineData(-1, 1000, PointLocation.Outside)]
    // On a straight edge, on a slanted edge and on every kind of vertex.
    [InlineData(500, 0, PointLocation.OnBoundary)]
    [InlineData(0, 500, PointLocation.OnBoundary)]
    [InlineData(1000, 500, PointLocation.OnBoundary)]
    [InlineData(750, 750, PointLocation.OnBoundary)]
    [InlineData(0, 0, PointLocation.OnBoundary)]
    [InlineData(1000, 1000, PointLocation.OnBoundary)]
    [InlineData(500, 500, PointLocation.OnBoundary)]
    // On the line of an edge but beyond its ends.
    [InlineData(1001, 0, PointLocation.Outside)]
    [InlineData(1000, 1001, PointLocation.Outside)]
    public void Locate_TellsInsideOutsideAndBoundary(int x, int z, PointLocation expected)
    {
        var reversed = (Mm2[])Notched.Clone();
        Array.Reverse(reversed);

        Assert.Equal(expected, Predicates.Locate(new Mm2(x, z), Notched));
        Assert.Equal(expected, Predicates.Locate(new Mm2(x, z), reversed));
    }

    [Fact]
    public void Locate_OnAPolygonAsLargeAsTheMap_IsExact()
    {
        Mm2[] triangle = [new(0, 0), new(Far, 0), new(Far, Far - 1)];

        Assert.Equal(PointLocation.Inside, Predicates.Locate(new Mm2(4_000_000, 3_999_999), triangle));
        Assert.Equal(PointLocation.Outside, Predicates.Locate(new Mm2(4_000_000, 4_000_000), triangle));
    }

    [Fact]
    public void Locate_WithFewerThanThreeVertices_Throws()
    {
        Mm2[] segment = [new(0, 0), new(1, 1)];

        Assert.Throws<ArgumentException>(() => Predicates.Locate(new Mm2(0, 0), segment));
    }

    [Fact]
    public void CompareAngularOrder_SortsBranchesAnticlockwiseFromEast()
    {
        var node = new Mm2(4_000_000, 4_000_000);
        // East, then by way of north (-Z), west and south, with two branches inside each quadrant.
        (int X, int Z)[] anticlockwise =
        [
            (5, 0), (5, -1), (1, -5), (0, -5), (-1, -5), (-5, -1),
            (-5, 0), (-5, 1), (-1, 5), (0, 5), (1, 5), (5, 1),
        ];

        for (var i = 0; i < anticlockwise.Length; i++)
        {
            for (var j = 0; j < anticlockwise.Length; j++)
            {
                var first = new Mm2(node.X + anticlockwise[i].X, node.Z + anticlockwise[i].Z);
                var second = new Mm2(node.X + anticlockwise[j].X, node.Z + anticlockwise[j].Z);

                Assert.Equal(i.CompareTo(j), Predicates.CompareAngularOrder(node, first, second));
            }
        }
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(-3, 4)]
    [InlineData(-3, -4)]
    [InlineData(3, -4)]
    [InlineData(1, 0)]
    public void CompareAngularOrder_SameDirectionOfAnyLength_IsATie(int x, int z)
    {
        var node = new Mm2(0, 0);

        Assert.Equal(0, Predicates.CompareAngularOrder(node, new Mm2(x, z), new Mm2(x * 1_000_000, z * 1_000_000)));
    }

    // Branches 5 km long at 29.99, 30.01 and the nearest millimetre to 30 degrees, which falls just short.
    [Theory]
    [InlineData(5_000_000, 2_885_588, -1)]
    [InlineData(5_000_000, 2_887_915, 1)]
    [InlineData(5_000_000, -2_885_588, -1)]
    [InlineData(5_000_000, -2_887_915, 1)]
    [InlineData(5_000_000, 2_886_751, -1)]
    [InlineData(5_000_000, 2_886_752, 1)]
    public void CompareBetween_AroundTheMinimumAngle_DecidesWhichSide(int x, int z, int expected)
    {
        var minimum = IntegerAngle.FromDegrees(new Ratio(30, 1));
        var node = new Mm2(0, 0);
        var east = new Mm2(Far, 0);

        Assert.Equal(expected, minimum.CompareBetween(node, east, new Mm2(x, z)));
        Assert.Equal(expected, minimum.CompareBetween(node, new Mm2(x, z), east));
    }

    // The only angles that whole millimetres can form exactly.
    [Theory]
    [InlineData(45, 1000, 1000)]
    [InlineData(90, 0, 1000)]
    [InlineData(135, -1000, 1000)]
    public void CompareBetween_AtExactlyTheAngle_IsEqual(int degrees, int x, int z)
    {
        var angle = IntegerAngle.FromDegrees(new Ratio(degrees, 1));
        var node = new Mm2(Far / 2, Far / 2);
        var east = new Mm2(node.X + 1000, node.Z);

        Assert.Equal(0, angle.CompareBetween(node, east, new Mm2(node.X + x, node.Z + z)));
        Assert.Equal(-1, angle.CompareBetween(node, east, new Mm2(node.X + x + 1, node.Z + z)));
        Assert.Equal(1, angle.CompareBetween(node, east, new Mm2(node.X + x - 1, node.Z + z)));
    }

    [Theory]
    [InlineData(1, 1000)]
    [InlineData(179_999, 1000)]
    [InlineData(1, long.MaxValue)]
    public void CompareBetween_AtTheEndsOfTheRange_TellsOppositeFromParallel(long numerator, long denominator)
    {
        var angle = IntegerAngle.FromDegrees(new Ratio(numerator, denominator));
        var node = new Mm2(Far / 2, 0);

        Assert.Equal(-1, angle.CompareBetween(node, new Mm2(Far, 0), new Mm2(Far - 1, 0)));
        Assert.Equal(1, angle.CompareBetween(node, new Mm2(Far, 0), new Mm2(0, 0)));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-30, 1)]
    [InlineData(180, 1)]
    [InlineData(180_001, 1000)]
    [InlineData(390, 1)]
    public void FromDegrees_OutsideTheOpenHalfTurn_Throws(long numerator, long denominator)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => IntegerAngle.FromDegrees(new Ratio(numerator, denominator)));
    }

    // The determinism criterion: golden pair, cosine and sine of 30 degrees scaled by 2^30.
    [Fact]
    public void FromDegrees_GivesTheGoldenIntegerPair()
    {
        var angle = IntegerAngle.FromDegrees(new Ratio(30, 1));

        Assert.Equal((929_887_697, 536_870_912), (angle.ScaledCosine, angle.ScaledSine));
    }

    [Fact]
    public void CompareBetween_OnAnAngleNeverConverted_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => default(IntegerAngle).CompareBetween(new Mm2(0, 0), new Mm2(1, 0), new Mm2(0, 1)));
    }

    [Fact]
    public void NullVector_Throws()
    {
        var node = new Mm2(10, 10);
        var other = new Mm2(20, 10);
        var angle = IntegerAngle.FromDegrees(new Ratio(30, 1));

        Assert.Throws<ArgumentException>(() => Predicates.Side(node, node, other));
        Assert.Throws<ArgumentException>(() => Predicates.CompareAngularOrder(node, node, other));
        Assert.Throws<ArgumentException>(() => Predicates.CompareAngularOrder(node, other, node));
        Assert.Throws<ArgumentException>(() => angle.CompareBetween(node, node, other));
        Assert.Throws<ArgumentException>(() => angle.CompareBetween(node, other, node));
    }

    [Fact]
    public void Predicates_DoNotAllocate()
    {
        var angle = IntegerAngle.FromDegrees(new Ratio(30, 1));
        var warmUp = RunEveryPredicate(angle);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var measured = RunEveryPredicate(angle);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(warmUp, measured);
    }

    // The sum only keeps the calls from being optimised away.
    private static int RunEveryPredicate(IntegerAngle angle)
    {
        var node = new Mm2(100, 100);
        var east = new Mm2(Far, 100);
        var sum = 0;

        for (var i = 0; i < 100; i++)
        {
            var point = new Mm2(i, 2 * i);
            sum += Predicates.Side(node, east, point);
            sum += (int)Predicates.Locate(point, Notched);
            sum += Predicates.CompareAngularOrder(node, east, point);
            sum += angle.CompareBetween(node, east, point);
        }

        return sum;
    }
}
