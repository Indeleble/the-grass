using System;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class RatioDefaultTests
{
    // CA-N012-1
    [Fact]
    public void Default_IsZeroOverOne()
    {
        Ratio ratio = default;

        Assert.Equal((0L, 1L), (ratio.Numerator, ratio.Denominator));
    }

    // CA-N012-1
    [Fact]
    public void NewArrayElement_IsZeroOverOne()
    {
        var ratios = new Ratio[1];

        Assert.Equal((0L, 1L), (ratios[0].Numerator, ratios[0].Denominator));
    }

    // CA-N012-1
    [Fact]
    public void UnassignedField_IsZeroOverOne()
    {
        var holder = new RatioHolder();

        Assert.Equal((0L, 1L), (holder.Factor.Numerator, holder.Factor.Denominator));
    }

    // CA-N012-1
    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(long.MaxValue)]
    public void Default_FloorOfAnyAmount_ReturnsZero(long amount)
    {
        Ratio ratio = default;

        var result = ratio.FloorOf(amount);

        Assert.Equal(0L, result);
    }

    // CA-N012-2
    [Fact]
    public void Default_EqualsConstructedZero()
    {
        Ratio unassigned = default;
        var constructed = new Ratio(0, 5);

        Assert.True(unassigned == constructed);
        Assert.True(unassigned.Equals(constructed));
        Assert.Equal(constructed.GetHashCode(), unassigned.GetHashCode());
    }

    // CA-N012-3. Guards the largest denominator against an offset that overflows when stored or read.
    [Fact]
    public void Constructor_LargestDenominator_IsPreserved()
    {
        var ratio = new Ratio(1, long.MaxValue);

        Assert.Equal((1L, long.MaxValue), (ratio.Numerator, ratio.Denominator));
    }

    // CA-N012-3
    [Fact]
    public void Constructor_MinValueOverMinusTwo_IsStillValid()
    {
        var ratio = new Ratio(long.MinValue, -2);

        Assert.Equal((4611686018427387904L, 1L), (ratio.Numerator, ratio.Denominator));
    }

    // CA-N012-3. The positive denominator 2^63 does not fit in a long.
    [Fact]
    public void Constructor_OneOverMinValue_ThrowsOverflowException()
    {
        Assert.Throws<OverflowException>(() => new Ratio(1, long.MinValue));
    }

    // CA-N012-4
    [Theory]
    [InlineData("-0.25")]
    [InlineData("+1")]
    [InlineData(" 1")]
    [InlineData("1 ")]
    [InlineData("0,25")]
    [InlineData("1e3")]
    [InlineData(".5")]
    [InlineData("5.")]
    [InlineData("1.2.3")]
    public void ParseDecimal_RejectedForm_ThrowsFormatException(string text)
    {
        Assert.Throws<FormatException>(() => Ratio.ParseDecimal(text));
    }

    // CA-N012-5. The product is exactly -1, so the floor must not step further down.
    [Fact]
    public void FloorOf_ExactNegativeProduct_DoesNotStepDown()
    {
        var ratio = new Ratio(1, 3);

        var result = ratio.FloorOf(-3);

        Assert.Equal(-1L, result);
    }

    private sealed class RatioHolder
    {
        public Ratio Factor { get; init; }
    }
}
