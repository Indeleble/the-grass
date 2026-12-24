using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>CA-100 (the minimum height): the query rejects the wall that the shape of the command rejects.
/// </summary>
public class WorkOrderValidationTests
{
    private const int Side = 32;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const byte Stone = 0;

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Evaluate_AWallWithoutHeight_IsTooLow(int heightUnits)
    {
        var evaluation = Evaluate(Wall(heightUnits));

        Assert.Equal(WorkOrderRejections.WallTooLow, evaluation.Reason);
        Assert.Empty(evaluation.Segments);
        Assert.Empty(evaluation.Walls);
    }

    [Fact]
    public void Evaluate_AWallOfOneUnitOfHeight_IsBuildable() =>
        Assert.Equal(ReasonCode.None, Evaluate(Wall(1)).Reason);

    [Fact]
    public void Evaluate_AWallWithoutHeightBesideATallOne_IsTooLow() =>
        Assert.Equal(
            WorkOrderRejections.WallTooLow,
            Evaluate(Wall(Elevation.UnitsPerMetre), Wall(0, z: 12)).Reason);

    private static WallLine Wall(int heightUnits, int z = 8) => new(
        [.. Enumerable.Range(8, 3).Select(x => new CellIndex((z * Side) + x))],
        StepDirection.North,
        Stone,
        heightUnits);

    private static WorkOrderEvaluation Evaluate(params WallLine[] walls)
    {
        var resources = new ResourceState(SurplusDoubles.Catalogue);
        var terrain = FlatTerrain();
        var orders = new WorkOrders(new WorkOrderSaveContent(
            SurplusDoubles.Catalogue,
            ["silt"],
            [.. TerraformingSamples.Parameters.WallMaterials.Select(material => material.ResourceId)]));
        Substrate silt = new()
        {
            Type = SubstrateType.Soil,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = 45,
        };
        var validation = new WorkOrderValidation(
            terrain,
            [silt],
            TerraformingSamples.Parameters,
            orders,
            SurplusDoubles.Surplus(
                terrain, orders, SurplusDoubles.Empty(resources), ["silt"], [silt], Side));

        return validation.Evaluate([], [.. walls]);
    }

    private static TerrainGrid FlatTerrain()
    {
        var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
        return new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(Side, Side, chunkSideCells: 16),
            SubstrateIds = ["silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[Side * Side],
            BottomSubstrate = new byte[Side * Side],
            BottomTop = surface.Select(top => top - (10 * Elevation.UnitsPerMetre)).ToArray(),
            Occupancy = new byte[Side * Side],
        });
    }
}
