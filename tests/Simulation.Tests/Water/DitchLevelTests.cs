using System;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The free surface of a cell with a ditch (obras hidráulicas 007; ADR-0020 D1).</summary>
public sealed class DitchLevelTests
{
    // The elevation of the cell and the floor 0.3 m below, in water units of depth.
    private const long Bed = 400_000;
    private const long Floor = Bed - 12_000;

    // 1 m²: a quarter of the cell, so it holds 3,000 of the 12,000 units of depth.
    private static readonly DitchCell Ditch = new(Floor, 10_000);

    [Theory]
    [InlineData(0, Floor)]
    [InlineData(1, Floor + 4)]
    [InlineData(2_999, Bed - 4)]
    [InlineData(3_000, Bed)]
    [InlineData(3_001, Bed + 1)]
    public void Surface_AtTheBoundaries(int water, long expected) =>
        Assert.Equal(expected, DitchLevel.Surface(Bed, water, Ditch));

    [Fact]
    public void Surface_RoundsDown()
    {
        var ditch = new DitchCell(Floor, 15_000);

        Assert.Equal(Floor + 2, DitchLevel.Surface(Bed, 1, ditch));
    }

    // 0.7 m² and 7 units of depth: the ditch holds 1.2 units of water, so the second fills it up to the cell.
    [Fact]
    public void Surface_OfACapacityThatIsNotWhole_HasNoStep()
    {
        var ditch = new DitchCell(Bed - 7, 7_000);

        Assert.Equal(Bed - 2, DitchLevel.Surface(Bed, 1, ditch));
        Assert.Equal(Bed, DitchLevel.Surface(Bed, 2, ditch));
        Assert.Equal(Bed + 1, DitchLevel.Surface(Bed, 3, ditch));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_234)]
    public void Surface_WithoutDitch_IsTheBedAndTheWater(int water) =>
        Assert.Equal(Bed + water, DitchLevel.Surface(Bed, water));

    [Fact]
    public void Surface_IsMonotonicAndNeverBelowTheFloor()
    {
        var random = new Random(7);
        for (var pair = 0; pair < 10_000; pair++)
        {
            var ditch = new DitchCell(Bed - random.Next(1, 40_000), random.Next(1, 40_001));
            var water = random.Next(0, 100_000);

            var here = DitchLevel.Surface(Bed, water, ditch);

            Assert.True(here >= ditch.Floor);
            Assert.True(DitchLevel.Surface(Bed, water + 1, ditch) >= here);
        }
    }

    // A junction of long faces covers more than its cell of 40,000 cm² (obras hidráulicas 032).
    [Theory]
    [InlineData(40_001)]
    [InlineData(60_000)]
    [InlineData(102_280)]
    public void Surface_OfADitchLargerThanItsCell_RisesByAtMostOneUnitPerUnitOfWater(long areaCm2)
    {
        var ditch = new DitchCell(Floor, areaCm2);
        var surface = DitchLevel.Surface(Bed, 0, ditch);
        var passedTheCell = false;

        for (var water = 1; water <= 40_000; water++)
        {
            var next = DitchLevel.Surface(Bed, water, ditch);
            Assert.InRange(next - surface, 0, 1);
            passedTheCell |= next > Bed;
            surface = next;
        }

        Assert.True(passedTheCell);
    }

    [Fact]
    public void Surface_OfTheWholeCellAtTheHighestElevation_DoesNotOverflow()
    {
        var bed = (long)int.MaxValue * 4;
        var ditch = new DitchCell(bed - int.MaxValue, 40_000);

        Assert.Equal(bed, DitchLevel.Surface(bed, int.MaxValue, ditch));
        Assert.Equal(ditch.Floor + 1, DitchLevel.Surface(bed, 1, ditch));
    }
}
