using System;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class WeightedChoiceTests
{
    // Leisure F2 weights of ocio CA-17.
    private static readonly double[] LeisureWeights = [2.15, 0.63, 1.0];

    // Funerary species of ciclo-de-vida F7, in species id order: poplar, tamarisk.
    private static readonly double[] FuneraryWeights = [0.9, 0.6];

    private static readonly double LargestUnit = Math.BitDecrement(1.0);

    [Fact]
    public void Choose_WithZeroRoll_TakesTheFirst()
    {
        Assert.Equal(0, WeightedChoice.Choose(LeisureWeights, 0.0));
    }

    [Fact]
    public void Choose_WhenTheThresholdEqualsTheFirstWeight_TakesTheSecond()
    {
        var total = 2.15 + 0.63 + 1.0;
        var u = 2.15 / total;
        Assert.Equal(2.15, u * total);

        Assert.Equal(1, WeightedChoice.Choose(LeisureWeights, u));
        Assert.Equal(0, WeightedChoice.Choose(LeisureWeights, Math.BitDecrement(u)));
    }

    [Fact]
    public void Choose_WithTheLargestRollBelowOne_TakesTheLast()
    {
        Assert.Equal(2, WeightedChoice.Choose(LeisureWeights, LargestUnit));
    }

    // Leisure CA-18.
    [Theory]
    [InlineData(0.10, 0)]
    [InlineData(0.60, 1)]
    [InlineData(0.90, 2)]
    public void Choose_ReproducesTheLeisureDraw(double u, int expected)
    {
        Assert.Equal(expected, WeightedChoice.Choose(LeisureWeights, u));
    }

    // The border is where u * 1.5 reaches the double 0.9. The double nearest to 0.6 times 1.5 is a tie
    // that rounds down, below 0.9, so it still takes the poplar; the next double takes the tamarisk.
    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(0.59, 0)]
    [InlineData(0.59999999999999987, 0)]
    [InlineData(0.6, 0)]
    [InlineData(0.60000000000000009, 1)]
    [InlineData(0.601, 1)]
    [InlineData(0.99, 1)]
    public void Choose_SplitsPoplarAndTamariskAtSixTenths(double u, int expected)
    {
        Assert.Equal(expected, WeightedChoice.Choose(FuneraryWeights, u));
    }

    [Fact]
    public void Choose_FollowsTheOrderOfTheWeights()
    {
        Assert.Equal(0, WeightedChoice.Choose([0.9, 0.6], 0.5));
        Assert.Equal(1, WeightedChoice.Choose([0.6, 0.9], 0.5));
    }

    [Theory]
    [InlineData(0.0, 1)]
    [InlineData(0.49999999999999994, 1)]
    [InlineData(0.5, 3)]
    [InlineData(0.99999999999999989, 3)]
    public void Choose_NeverTakesAZeroWeight(double u, int expected)
    {
        Assert.Equal(expected, WeightedChoice.Choose([0.0, 1.0, 0.0, 1.0, 0.0], u));
    }

    // With a subnormal sum, u * sum rounds up to the sum itself and no running sum exceeds it.
    [Fact]
    public void Choose_WhenTheThresholdRoundsUpToTheSum_TakesTheLastPositiveWeight()
    {
        Assert.Equal(1, WeightedChoice.Choose([0.0, double.Epsilon, 0.0], LargestUnit));
    }

    [Fact]
    public void Choose_WithoutWeights_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => WeightedChoice.Choose([], 0.5));
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(-double.Epsilon)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Choose_WithAnInvalidWeight_Throws(double invalid)
    {
        Assert.ThrowsAny<ArgumentException>(() => WeightedChoice.Choose([1.0, invalid, 1.0], 0.0));
    }

    [Fact]
    public void Choose_WhenTheWeightsAddUpToZero_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => WeightedChoice.Choose([0.0, -0.0], 0.5));
    }

    [Fact]
    public void Choose_WhenTheSumOverflows_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(
            () => WeightedChoice.Choose([double.MaxValue, double.MaxValue], 0.5));
    }

    [Theory]
    [InlineData(-double.Epsilon)]
    [InlineData(1.0)]
    [InlineData(double.NaN)]
    public void Choose_WithARollOutsideTheUnitInterval_Throws(double u)
    {
        Assert.ThrowsAny<ArgumentException>(() => WeightedChoice.Choose(LeisureWeights, u));
    }

    [Fact]
    public void Choose_WithTheSameWeightsAndRoll_TakesTheSame()
    {
        const int Rolls = 1000;
        double[] copy = [.. LeisureWeights];

        for (var i = 0; i < Rolls; i++)
        {
            var u = (double)i / Rolls;

            Assert.Equal(WeightedChoice.Choose(LeisureWeights, u), WeightedChoice.Choose(copy, u));
        }
    }
}
