using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// What a cut needs to leave its material somewhere, with doubles of the systems that are not there yet.
internal static class SurplusDoubles
{
    public static ContentTable<ResourceDefinition> Catalogue { get; } = new(
    [
        Entry("earth", ResourceDefinition.Create("earth", "m3", new Mass(1_000_000)) with
        {
            Attributes =
            [
                new DiscreteAttributeDefinition("substrate", ["gravel", "silt"]),
                new DiscreteAttributeDefinition("soil", ["with", "without"]),
                new ContinuousAttributeDefinition("organic_matter_pct", 0, 12),
                new ContinuousAttributeDefinition("ph", 3.5, 10),
            ],
        }),
        Entry("stone", ResourceDefinition.Create("stone", "m3", new Mass(1_000_000))),
        Entry("wood", ResourceDefinition.Create("wood", "m3", new Mass(1_000_000))),
    ]);

    // For the tests of the ground, which do not look at what is left.
    public static ApplySegmentHandler ApplyHandler(
        TerrainGrid terrain, ITerrainEditor editor, WorkOrders orders, IReadOnlyList<string> substrateIds,
        IReadOnlyList<Substrate> substrates, int side)
    {
        var resources = new ResourceState(Catalogue);
        var surplus = Surplus(terrain, orders, Empty(resources), substrateIds, substrates, side);
        return new ApplySegmentHandler(
            terrain, editor, orders, surplus, new StorageSites(resources), TerraformingSamples.Parameters);
    }

    public static CancelWorkOrderHandler CancelHandler(
        TerrainGrid terrain, WorkOrders orders, IReadOnlyList<string> substrateIds,
        IReadOnlyList<Substrate> substrates) =>
        new(
            orders,
            new StorageSites(new ResourceState(Catalogue)),
            new ExcavatedMaterials(Catalogue, substrates, substrateIds, new FixedSoil()),
            TerraformingSamples.Parameters);

    public static Stockpiles Empty(ResourceState resources) =>
        new(resources.Sites, new RecordedClosures(), TerraformingSamples.Parameters, visibleMinDepthM: 0.05);

    public static StockpileSurplus Surplus(
        ITerrainReader terrain, WorkOrders orders, Stockpiles stockpiles, IReadOnlyList<string> substrateIds,
        IReadOnlyList<Substrate> substrates, int side) =>
        new(
            stockpiles,
            new StockpilePlacement(terrain, new NoObstacles(), orders, stockpiles),
            new ExcavatedMaterials(Catalogue, substrates, substrateIds, new FixedSoil()),
            new SurplusGround(new BruteForceSearch(side), new NoRoads(), new Dry(), VisibleDepthMm: 20));

    private static ContentEntry<ResourceDefinition> Entry(string id, ResourceDefinition definition) =>
        new(id, definition, "base");

    internal sealed class FixedSoil : IExcavatedSoil
    {
        public const long OrganicMatter = 3_000;
        public const long Ph = 6_500;

        public SoilValues ValuesOf(ReadOnlyMemory<CellThickness> cut, byte substrate) => new(OrganicMatter, Ph);
    }

    internal sealed class BruteForceSearch(int side) : INearestFreeCell
    {
        private const int CellMm = 2_000;

        public bool TryFind(long xMm, long zMm, Func<CellIndex, bool> isFree, out CellIndex cell)
        {
            long Distance(int index)
            {
                var x = ((index % side) * CellMm) + (CellMm / 2) - xMm;
                var z = ((index / side) * CellMm) + (CellMm / 2) - zMm;
                return (x * x) + (z * z);
            }

            var found = Enumerable.Range(0, side * side)
                .OrderBy(Distance)
                .ThenBy(index => index)
                .Select(index => new CellIndex(index))
                .Where(isFree)
                .Take(1)
                .ToArray();
            cell = found.FirstOrDefault();
            return found.Length > 0;
        }
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class NoRoads : IAutomaticStockpileGround
    {
        public bool IsRoadOrWetPile(CellIndex cell) => false;
    }

    private sealed class Dry : IStockpileWater
    {
        public int DepthMm(CellIndex cell) => 0;
    }
}
