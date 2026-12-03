using System;
using System.Globalization;
using TheGrass.Simulation.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class RatioTests
{
    // CA-N001-1
    [Theory]
    [InlineData(2L, 8L, 1L, 4L)]
    [InlineData(1L, -4L, -1L, 4L)]
    [InlineData(0L, 5L, 0L, 1L)]
    public void Constructor_ReducesWithPositiveDenominator(
        long numerator, long denominator, long expectedNumerator, long expectedDenominator)
    {
        var ratio = new Ratio(numerator, denominator);

        Assert.Equal((expectedNumerator, expectedDenominator), (ratio.Numerator, ratio.Denominator));
    }

    // CA-N001-1
    [Fact]
    public void Constructor_ZeroDenominator_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => new Ratio(1, 0));
    }

    // CA-N001-2. The last row is the largest value that still fits in a long.
    [Theory]
    [InlineData("0.25", 1L, 4L)]
    [InlineData("4", 4L, 1L)]
    [InlineData("0.000336", 21L, 62500L)]
    [InlineData("0.100000000000000001", 100000000000000001L, 1000000000000000000L)]
    [InlineData("9223372036854775807", long.MaxValue, 1L)]
    public void ParseDecimal_DecimalText_ReturnsExactReducedRatio(
        string text, long expectedNumerator, long expectedDenominator)
    {
        var ratio = Ratio.ParseDecimal(text);

        Assert.Equal((expectedNumerator, expectedDenominator), (ratio.Numerator, ratio.Denominator));
    }

    // CA-N001-2
    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    public void ParseDecimal_NotADecimal_ThrowsFormatException(string text)
    {
        Assert.Throws<FormatException>(() => Ratio.ParseDecimal(text));
    }

    // CA-N001-2. First row: long.MaxValue + 1. Second row: the irreducible denominator 10^19 does not fit.
    [Theory]
    [InlineData("9223372036854775808")]
    [InlineData("0.0000000000000000001")]
    public void ParseDecimal_DoesNotFitInLong_ThrowsOverflowException(string text)
    {
        Assert.Throws<OverflowException>(() => Ratio.ParseDecimal(text));
    }

    // CA-N001-3. The last row needs an intermediate product wider than 64 bits.
    [Theory]
    [InlineData(1461L, 240L, 1L, 6L)]
    [InlineData(1461L, 240L, 240L, 1461L)]
    [InlineData(1L, 3L, -1L, -1L)]
    [InlineData(3L, 4L, long.MaxValue, 6917529027641081855L)]
    public void FloorOf_ReturnsFloorOfProduct(long numerator, long denominator, long amount, long expected)
    {
        var ratio = new Ratio(numerator, denominator);

        var result = ratio.FloorOf(amount);

        Assert.Equal(expected, result);
    }

    // CA-N001-3
    [Fact]
    public void FloorOf_ResultDoesNotFitInLong_ThrowsOverflowException()
    {
        var ratio = new Ratio(long.MaxValue, 1);

        Assert.Throws<OverflowException>(() => ratio.FloorOf(2));
    }

    // CA-N001-4. In es-ES the dot is the group separator, so a culture-dependent parse would read 25.
    [Fact]
    public void ParseDecimal_SpanishCurrentCulture_ReadsDotAsDecimalPoint()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("es-ES");

            var ratio = Ratio.ParseDecimal("0.25");

            Assert.Equal((1L, 4L), (ratio.Numerator, ratio.Denominator));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }
}
