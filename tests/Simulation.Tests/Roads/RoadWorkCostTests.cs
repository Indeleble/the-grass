using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The work, wood and plants of a plan (roads F5; historia 009, CA-22 count and CA-42). Work is in reference hours.
public class RoadWorkCostTests
{
    private const long Metre = 1_000;
    private const long SquareMetre = Metre * Metre;

    private static readonly RoadWorkRates Rates = new(
        PlantRemovalWork: Hours(2),
        DeckWorkPerM: Hours(4),
        PierWorkPerM2: Hours(1),
        DeckWoodPerM: new(150_000),
        PierWoodPerM2: new(50_000));

    private static readonly Duration DirtRoadWorkPerM2 = new(Hours(1).Milliseconds / 2);

    [Fact]
    public void Surface_DirtRoadOf100mBy2m_Is100Hours()
    {
        var cost = RoadWorkCost.Surface(100 * Metre * (2 * Metre), DirtRoadWorkPerM2);

        Assert.Equal(new RoadWorkCost(Hours(100), default), cost);
    }

    // CA-42: the pier area is the length by the mean height under the deck.
    [Theory]
    [InlineData(10, 10, 50, 2_000_000)]
    [InlineData(10, 30, 70, 3_000_000)]
    [InlineData(12, 78, 126, 5_700_000)]
    public void Footbridge_ChargesItsDeckAndItsPiers(int lengthM, int pierAreaM2, int hours, long woodCm3)
    {
        var cost = RoadWorkCost.Footbridge(lengthM * Metre, pierAreaM2 * SquareMetre, Rates);

        Assert.Equal(new RoadWorkCost(Hours(hours), new(woodCm3)), cost);
    }

    [Fact]
    public void Sum_OfRoadAndFootbridge_Is150HoursAnd2CubicMetres()
    {
        var cost = RoadWorkCost.Surface(200 * SquareMetre, DirtRoadWorkPerM2)
            + RoadWorkCost.Footbridge(10 * Metre, 10 * SquareMetre, Rates);

        Assert.Equal(new RoadWorkCost(Hours(150), new(2_000_000)), cost);
    }

    // CA-22: the plants the terraforming footprint already takes are not charged twice.
    [Fact]
    public void Plants_OnTheRoadAndOutsideTheEarthworks_AreCountedAndCharged()
    {
        CellRowRun[] road = [new(3, 0, 9)];
        CellRowRun[] earthworks = [new(3, 0, 1)];
        GridCell[] plants = [new(0, 3), new(1, 3), new(2, 3), new(4, 3), new(5, 3), new(7, 3), new(9, 3), new(4, 4)];

        var count = RoadWorkCost.PlantsToRemove(plants, road, earthworks);
        var cost = RoadWorkCost.PlantRemoval(count, Rates);

        Assert.Equal(5, count);
        Assert.Equal(new RoadWorkCost(Hours(10), default), cost);
    }

    // A thousandth of a square millimetre of work is no work; half a millisecond rounds up.
    [Theory]
    [InlineData(499_999, 0)]
    [InlineData(500_000, 1)]
    public void Surface_RoundsHalfUpToTheMillisecond(long areaMm2, long milliseconds)
    {
        var cost = RoadWorkCost.Surface(areaMm2, new Duration(1));

        Assert.Equal(milliseconds, cost.Work.Milliseconds);
    }

    // A whole map of road does not overflow on the way.
    [Fact]
    public void Surface_OfASquareKilometre_DoesNotOverflow()
    {
        var cost = RoadWorkCost.Surface(1_000_000 * SquareMetre, Hours(4));

        Assert.Equal(Hours(4_000_000), cost.Work);
    }

    private static Duration Hours(long hours) => new(hours * 3_600_000);
}
