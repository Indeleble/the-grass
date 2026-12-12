using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Work of a segment and material of its walls (terraforming, F3 and F5).
public class SegmentWorkTests
{
    private const int Metre = 10_000;
    private const long HourMs = 3_600_000;
    private const long SquareMetreCm2 = 10_000;
    private const long CubicMetreCm3 = 1_000_000;

    private static readonly TerraformingParameters Parameters = TerraformingSamples.Parameters;
    private static readonly Duration PlantRemoval = new(HourMs / 2);

    private static Volume CubicMetres(long metres) => new(metres * CubicMetreCm3);

    private static Duration Hours(long hours) => new(hours * HourMs);

    private static Duration Work(SegmentQuantities quantities) =>
        SegmentWork.Of(Parameters, quantities, PlantRemoval);

    // 5 m3 of outcrop rock above its base, over 1 m2.
    private static ExactWork FiveCubicMetresOfOutcrop() => RockWork.Of(
        Parameters,
        new RockCut(new Elevation(105 * Metre), new Elevation(100 * Metre), new Elevation(100 * Metre), true, new Volume(100)));

    // CA-25 and the first example of F3
    [Fact]
    public void Of_TheExampleSegment_Costs116Hours()
    {
        var quantities = new SegmentQuantities
        {
            SoilCut = CubicMetres(10),
            RockCut = FiveCubicMetresOfOutcrop(),
            Fill = CubicMetres(20),
            WallsBuilt = [new WallFace("wood", 8 * SquareMetreCm2)],
        };

        Assert.Equal(Hours(116), Work(quantities));
    }

    // CA-25
    [Fact]
    public void Of_NothingToDo_CostsNothing()
    {
        Assert.Equal(Hours(0), Work(new SegmentQuantities()));
    }

    [Fact]
    public void Of_DemolitionAndPlants_AddTheirOwnWork()
    {
        var quantities = new SegmentQuantities
        {
            WallsDemolished = [new WallFace("stone", 10 * SquareMetreCm2)],
            PlantCount = 6,
        };

        Assert.Equal(Hours(23), Work(quantities));
    }

    // CA-15
    [Fact]
    public void Of_ThirtyMetresOfStoneWall_Takes22AndAHalfCubicMetresAnd180Hours()
    {
        var stone = Wall("stone");
        var height = WallMaterial.HeightUnits(stone, 3 * Metre / 2);

        var area = WallMaterial.FaceAreaCm2(30_000, height);

        Assert.Equal(45 * SquareMetreCm2, area);
        Assert.Equal(new Volume(45 * CubicMetreCm3 / 2), WallMaterial.MaterialFor(stone, area));
        Assert.Equal(Hours(180), Work(new SegmentQuantities { WallsBuilt = [new WallFace("stone", area)] }));
    }

    [Theory]
    [InlineData("stone", 0, 0)]
    [InlineData("stone", 3 * Metre, 3 * Metre)]
    [InlineData("stone", 4 * Metre, 3 * Metre)]
    [InlineData("wood", 15_001, 15_000)]
    public void HeightUnits_ADrop_IsHeldUpToTheMaximumOfTheMaterial(string material, int drop, int height)
    {
        Assert.Equal(height, WallMaterial.HeightUnits(Wall(material), drop));
    }

    private static WallMaterialParameters Wall(string id) => TerraformingSamples.Wall(id);
}
