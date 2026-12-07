using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Routing;
using Xunit;

namespace TheGrass.Simulation.Tests.Routing;

public class StepCostTests
{
    private const int OneMetrePerSecond = 1000;

    private static readonly ToblerTable Tobler = new();

    // CA-GEO016-3
    [Fact]
    public void Table_HasOneEntryPerPermilleFromMinus1000To1000()
    {
        Assert.Equal(2001, Tobler.Count);
        Assert.Equal(-1000, ToblerTable.MinSlopePermille);
        Assert.Equal(1000, ToblerTable.MaxSlopePermille);
    }

    // CA-GEO016-3
    [Fact]
    public void Table_HasItsOnlyMinimumAtMinus50AndIsNeutralOnTheFlat()
    {
        var minimum = Tobler.InverseQ10(-50);

        Assert.All(Slopes().Where(slope => slope != -50), slope => Assert.True(Tobler.InverseQ10(slope) > minimum));
        Assert.Equal(StepCost.NeutralQ10, Tobler.InverseQ10(0));
        Assert.Equal(1024, StepCost.NeutralQ10);
    }

    // CA-GEO016-3
    [Fact]
    public void TwoBuilds_GiveTheSameIntegers()
    {
        var other = new ToblerTable();

        Assert.All(Slopes(), slope => Assert.Equal(Tobler.InverseQ10(slope), other.InverseQ10(slope)));
    }

    // CA-GEO016-3
    [Theory]
    [InlineData(-1001)]
    [InlineData(1001)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void SlopeOutsideTheTable_Throws(int slopePermille)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Tobler.InverseQ10(slopePermille));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Cost(OneMetrePerSecond).Milliseconds(StepDirection.East, StepCost.NeutralQ10, slopePermille));
    }

    // Determinism: golden vectors worked out outside the code under test.
    [Theory]
    [InlineData(-1000, 23896)]
    [InlineData(-500, 4153)]
    [InlineData(-100, 1024)]
    [InlineData(-51, 863)]
    [InlineData(-50, 860)]
    [InlineData(-49, 863)]
    [InlineData(-1, 1020)]
    [InlineData(0, 1024)]
    [InlineData(1, 1028)]
    [InlineData(50, 1220)]
    [InlineData(100, 1453)]
    [InlineData(500, 5893)]
    [InlineData(1000, 33910)]
    public void Table_MatchesItsGoldenVectors(int slopePermille, int expected)
    {
        Assert.Equal(expected, Tobler.InverseQ10(slopePermille));
    }

    // Determinism: the weighted sum also catches a change in any entry between the vectors above.
    [Fact]
    public void Table_MatchesItsGoldenChecksum()
    {
        Assert.Equal(16_053_782L, Slopes().Sum(slope => (long)Tobler.InverseQ10(slope)));
        Assert.Equal(18_143_099_676L, Slopes().Sum(slope => (long)(slope + 1001) * Tobler.InverseQ10(slope)));
    }

    // CA-GEO016-4
    [Theory]
    [InlineData(StepDirection.East, 2000)]
    [InlineData(StepDirection.SouthEast, 2828)]
    public void FlatNeutralStepAtOneMetrePerSecond_TakesItsLengthInMilliseconds(StepDirection direction, long expected)
    {
        Assert.Equal(expected, Cost(OneMetrePerSecond).Milliseconds(direction, StepCost.NeutralQ10, 0));
    }

    // CA-GEO016-4
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(100)]
    [InlineData(1000)]
    public void ClimbingAndDescendingTheSameSlope_CostDifferently(int slopePermille)
    {
        var cost = Cost(OneMetrePerSecond);

        Assert.NotEqual(
            cost.Milliseconds(StepDirection.East, StepCost.NeutralQ10, slopePermille),
            cost.Milliseconds(StepDirection.West, StepCost.NeutralQ10, -slopePermille));
    }

    // CA-GEO016-4 and determinism: golden costs.
    [Theory]
    [InlineData(StepDirection.North, 1024, 100, 1000, 2838)]
    [InlineData(StepDirection.North, 1024, -100, 1000, 2000)]
    [InlineData(StepDirection.North, 1024, -50, 1000, 1680)]
    [InlineData(StepDirection.NorthEast, 1536, 250, 1200, 8478)]
    [InlineData(StepDirection.West, 2731, -333, 800, 15073)]
    [InlineData(StepDirection.SouthWest, 1707, 1000, 500, 312227)]
    public void Cost_MatchesItsGoldenVectors(
        StepDirection direction, int slownessQ10, int slopePermille, int baseSpeed, long expected)
    {
        Assert.Equal(expected, Cost(baseSpeed).Milliseconds(direction, slownessQ10, slopePermille));
    }

    // CA-GEO016-4: one rounding to the nearest, after the whole product. Rounding slowness x tobler back to Q10
    // first would give 2840 here.
    [Fact]
    public void Cost_RoundsOnlyOnceAtTheEnd()
    {
        Assert.Equal(2841, Cost(OneMetrePerSecond).Milliseconds(StepDirection.East, 1025, 100));
    }

    // CA-GEO016-4: 2.5 ms goes up.
    [Fact]
    public void CostHalfwayBetweenTwoMilliseconds_RoundsUp()
    {
        Assert.Equal(3, Cost(800_000).Milliseconds(StepDirection.East, StepCost.NeutralQ10, 0));
    }

    // The largest inputs overflow 64 bits halfway through the product but not in the result.
    [Fact]
    public void LargestInputs_DoNotOverflow()
    {
        var cost = Cost(1).Milliseconds(StepDirection.SouthEast, int.MaxValue, 1000);

        Assert.Equal((long)((((Int128)2828 * int.MaxValue * 33910 * 1000) + 524_288) / 1_048_576), cost);
    }

    // CA-GEO016-4
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NonPositiveBaseSpeed_Throws(int baseSpeed)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Cost(baseSpeed));
    }

    // CA-GEO016-4
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NonPositiveSlowness_Throws(int slownessQ10)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Cost(OneMetrePerSecond).Milliseconds(StepDirection.East, slownessQ10, 0));
    }

    private static StepCost Cost(int baseSpeedMmPerSecond) => new(Tobler, baseSpeedMmPerSecond);

    private static int[] Slopes() => Enumerable.Range(-1000, 2001).ToArray();
}
