using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometria;

public class GeoRoundTests
{
    // CA-GEO001-1
    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(2.0, 2)]
    [InlineData(2.4, 2)]
    [InlineData(2.6, 3)]
    [InlineData(-2.4, -2)]
    [InlineData(-2.6, -3)]
    [InlineData(0.5, 1)]
    [InlineData(-0.5, -1)]
    [InlineData(1.5, 2)]
    [InlineData(-1.5, -2)]
    [InlineData(2.5, 3)]
    [InlineData(-2.5, -3)]
    [InlineData(0.49999999999999994, 0)]
    [InlineData(-0.49999999999999994, 0)]
    [InlineData(8_000_000.5, 8_000_001)]
    public void Value_RoundsToNearestWithTiesAwayFromZero(double value, int expected)
    {
        Assert.Equal(expected, GeoRound.ToInt32(value));
    }

    // CA-GEO001-1 and 2: the range is checked on the rounded value.
    [Theory]
    [InlineData(2147483647.0, int.MaxValue)]
    [InlineData(2147483647.4999, int.MaxValue)]
    [InlineData(-2147483648.0, int.MinValue)]
    [InlineData(-2147483648.4999, int.MinValue)]
    public void ValueThatRoundsIntoInt32_IsAccepted(double value, int expected)
    {
        Assert.Equal(expected, GeoRound.ToInt32(value));
    }

    // CA-GEO001-2
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(2147483647.5)]
    [InlineData(-2147483648.5)]
    [InlineData(2147483648.0)]
    [InlineData(-2147483649.0)]
    [InlineData(double.MaxValue)]
    [InlineData(double.MinValue)]
    public void NotANumberInfiniteOrOutsideInt32_IsRejected(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GeoRound.ToInt32(value));
    }

    // CA-GEO001-3
    [Fact]
    public void DefaultPoint_IsTheOrigin()
    {
        Mm2 point = default;

        Assert.Equal(0, point.X);
        Assert.Equal(0, point.Z);
        Assert.Equal(new Mm2(0, 0), point);
    }

    // CA-GEO001-3
    [Fact]
    public void PointsWithTheSameComponents_AreEqual()
    {
        var first = new Mm2(1_500, -20);
        var second = new Mm2(1_500, -20);

        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    // CA-GEO001-3
    [Theory]
    [InlineData(1_501, -20)]
    [InlineData(1_500, -21)]
    [InlineData(-20, 1_500)]
    public void PointsDifferingInAComponent_AreNotEqual(int x, int z)
    {
        Assert.True(new Mm2(1_500, -20) != new Mm2(x, z));
    }

    // CA-GEO001-4
    [Theory]
    [InlineData(1, 1_000, 1)]
    [InlineData(9, 10_000, 1)]
    [InlineData(1, 10_000, 1)]
    [InlineData(1, long.MaxValue, 1)]
    [InlineData(14, 10_000, 1)]
    [InlineData(15, 10_000, 2)]
    [InlineData(25, 10_000, 3)]
    [InlineData(1, 100, 10)]
    [InlineData(1, 1, 1_000)]
    [InlineData(2_147_483_647, 1_000, int.MaxValue)]
    public void PositiveTolerance_ConvertsToWholeMillimetresNeverBelowOne(long numerator, long denominator, int expected)
    {
        Assert.Equal(expected, GeometryTolerance.MillimetresFromMetres(new Ratio(numerator, denominator)));
    }

    // CA-GEO001-4: a tolerance that does not fit in int32 millimetres is rejected like any bad value.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1_000)]
    [InlineData(-1, 1)]
    [InlineData(long.MinValue, 1)]
    [InlineData(2_147_483_648, 1_000)]
    [InlineData(long.MaxValue, 1)]
    public void ZeroNegativeOrTooLargeTolerance_IsRejected(long numerator, long denominator)
    {
        var metres = new Ratio(numerator, denominator);

        Assert.Throws<ArgumentOutOfRangeException>(() => GeometryTolerance.MillimetresFromMetres(metres));
    }

    // Performance criterion: no allocations.
    [Fact]
    public void RoundingComparingAndConverting_DoNotAllocate()
    {
        var tolerance = new Ratio(1, 1_000);
        UseGeometry(tolerance);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var used = UseGeometry(tolerance);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.NotEqual(0, used);
    }

    private static long UseGeometry(Ratio tolerance)
    {
        long used = 0;
        for (var i = 1; i <= 1_000; i++)
        {
            var point = new Mm2(GeoRound.ToInt32(i + 0.5), GeoRound.ToInt32(-i - 0.5));
            used += point.Equals(default) ? 0 : point.X;
            used += GeometryTolerance.MillimetresFromMetres(tolerance);
        }

        return used;
    }
}
