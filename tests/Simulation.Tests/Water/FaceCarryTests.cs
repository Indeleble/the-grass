using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The whole units a face moves and the fraction it keeps, with the carry done on integers so that the
/// remainder never goes through floating point (hidrología 043, D40).
/// </summary>
public sealed class FaceCarryTests
{
    private const int Scale = 1 << 30;
    private const int Quarter = Scale / 4;
    private const int Half = Scale / 2;
    private const int NoCap = int.MaxValue;

    [Theory]
    [InlineData(2.5, 2, Half)]
    [InlineData(0.25, 0, Quarter)]
    [InlineData(-2.25, -2, -Quarter)]
    [InlineData(-0.5, 0, -Half)]
    public void NoRemainder_SplitsTheMovementAsBefore(double movement, int units, int remainder)
    {
        Assert.Equal((units, remainder), FaceCarry.Apply(movement, 0, NoCap));
    }

    [Theory]
    [InlineData(3 * Quarter, 1.5, 2, Quarter)]
    [InlineData(-3 * Quarter, -1.5, -2, -Quarter)]
    [InlineData(Half, 0.5, 1, 0)]
    [InlineData(Scale - 1, 1.75, 2, (3 * Quarter) - 1)]
    public void RemainderAndFractionOfTheSameSign_CarryOneUnit(int remainder, double movement, int units, int left)
    {
        Assert.Equal((units, left), FaceCarry.Apply(movement, remainder, NoCap));
    }

    [Theory]
    [InlineData(-Half, 1.25, 1, -Quarter)]
    [InlineData(Half, -1.25, -1, Quarter)]
    [InlineData(-Quarter, 0.75, 0, Half)]
    public void RemainderAndFractionOfOppositeSigns_DoNotCarry(int remainder, double movement, int units, int left)
    {
        Assert.Equal((units, left), FaceCarry.Apply(movement, remainder, NoCap));
    }

    [Theory]
    [InlineData(3.0, 5, 3, 5)]
    [InlineData(-3.0, -5, -3, -5)]
    [InlineData(0.0, Quarter, 0, Quarter)]
    public void WholeMovement_KeepsTheRemainder(double movement, int remainder, int units, int left)
    {
        Assert.Equal((units, left), FaceCarry.Apply(movement, remainder, NoCap));
    }

    [Theory]
    [InlineData(10.5, 0, 4)]
    [InlineData(-10.5, 0, -4)]
    [InlineData(4.5, 3 * Quarter, 4)]
    public void AboveTheDonorCap_MovesTheCapAndDropsTheRemainder(double movement, int remainder, int units)
    {
        Assert.Equal((units, 0), FaceCarry.Apply(movement, remainder, 4));
    }

    [Fact]
    public void ReachingTheDonorCapByTheCarry_KeepsTheRemainder()
    {
        Assert.Equal((4, Quarter), FaceCarry.Apply(3.5, 3 * Quarter, 4));
    }

    [Theory]
    [InlineData(Scale - 1, 0.999999999)]
    [InlineData(-(Scale - 1), -0.999999999)]
    [InlineData(Scale - 1, 7.9999999999)]
    public void LeftRemainder_StaysBelowOneUnit(int remainder, double movement)
    {
        var (_, left) = FaceCarry.Apply(movement, remainder, NoCap);

        Assert.InRange(left, -(Scale - 1), Scale - 1);
    }

    // P1 on a smaller map: a dam of 2 m breaks on a 25 % slope with a step of 3 m, and settles. Steps of 2 s keep
    // the substeps of a hundred thousand steps within minutes; with steps of 60 s it takes hours.
    [Fact]
    [Trait("Category", "Slow")]
    public void DamBreak_AfterAHundredThousandSteps_KeepsItsWaterAndRemaindersBelowOneUnit()
    {
        const int side = 16;
        using var valley = new WaterTestValley(
            side,
            side,
            (_, z) => (0.5 * (side - z)) + (z < side / 2 ? 3 : 0),
            (_, z) => z < 2 ? 2 : 0,
            WaterTestValley.Parameters with { StepSeconds = 2 });

        for (var block = 0; block < 100; block++)
        {
            valley.Run(1_000);

            Assert.Equal(valley.InitialTotal, valley.Total);
            Assert.All(valley.Remainders(), left => Assert.InRange(left, -(Scale - 1), Scale - 1));
        }

        Assert.Contains(valley.Remainders(), left => left != 0);
    }
}
