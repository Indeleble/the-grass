using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What the root gives a view to evaluate a terrain plan (story tools 088c), with the data of data/.</summary>
public sealed class SessionTerrainPlanningTests
{
    // How many chunks around the trench the capture holds: more than the banks of a shallow trench reach.
    private const int Around = 2;

    [Fact]
    public void TheGame_GivesTheBatterReachOfItsData()
    {
        var session = GameSession.Build(SessionFixture.Request());

        var expected = SessionBase.TableOf<TerraformingParameters>(SessionFixture.Content).Get(0).MaxBatterWidthM;

        Assert.True(expected > 0);
        Assert.Equal(expected, session.RoadPlanning.MaxBatterWidthM);
    }

    [Fact]
    public void ATrench_IsPricedWithTheSubstrateUnderIt()
    {
        var session = GameSession.Build(SessionFixture.Request());
        SessionFixture.Run(session, 1);
        var shape = session.Terrain.Shape;
        var side = shape.ChunkSideCells;
        var (chunkX, chunkZ) = (shape.ChunksX / 2, shape.ChunksZ / 2);
        var first = new Mm2(
            ((chunkX * side) + (side / 2)) * GridResolve.CellSizeMm,
            ((chunkZ * side) + (side / 2)) * GridResolve.CellSizeMm);
        var capture = CaptureAround(session, chunkX, chunkZ);
        var plan = new TerraformingPlan(
            TerraformingAction.Excavate, TerraformingForm.Line,
            [new([first, new Mm2(first.X + (4 * GridResolve.CellSizeMm), first.Z)], 2_000, Elevation.UnitsPerMetre / 4)]);
        var result = new PlanEvaluation();

        session.RoadPlanning.Terraforming.Evaluate(plan, session.RoadPlanning.ReadersOf(capture), result);

        var cell = new CellIndex((first.Z / GridResolve.CellSizeMm * shape.WidthCells) + (first.X / GridResolve.CellSizeMm));
        var under = session.Terrain.SubstrateIds[session.Terrain.Column(cell).TopLayerSubstrate];
        Assert.Contains(TerraformingPlanEvaluator.CutCostPrefix + under, result.Costs.Select(cost => cost.ItemId));
    }

    internal static WorldCapture CaptureAround(GameSession session, int chunkX, int chunkZ)
    {
        var shape = session.Terrain.Shape;
        PublishedRoadNetwork? roads = null;
        PublishedEarthworks? earthworks = null;
        PublishedDitches? ditches = null;
        while (session.View.TryTakeNext(out var publication))
        {
            var network = publication.Shared<PublishedRoadNetwork>();
            roads = network.Length > 0 ? network[0] : roads;
            var orders = publication.Shared<PublishedEarthworks>();
            earthworks = orders.Length > 0 ? orders[0] : earthworks;
            var dug = publication.Shared<PublishedDitches>();
            ditches = dug.Length > 0 ? dug[0] : ditches;
            session.View.Release(publication);
        }

        Assert.NotNull(roads);
        Assert.NotNull(earthworks);
        var chunks =
            from z in Enumerable.Range(chunkZ - Around, (2 * Around) + 1)
            where z >= 0 && z < shape.ChunksZ
            from x in Enumerable.Range(chunkX - Around, (2 * Around) + 1)
            where x >= 0 && x < shape.ChunksX
            select ChunkOf(session.Terrain, new TerrainChunk((z * shape.ChunksX) + x));
        return new WorldCapture(1, shape, chunks.ToArray(), new CapturedObjects(roads, earthworks) { Ditches = ditches });
    }

    private static CapturedChunk ChunkOf(TerrainGrid terrain, TerrainChunk chunk)
    {
        var shape = terrain.Shape;
        var (count, side) = (ChunkDeltaSet.ValuesPerChunk, shape.ChunkSideCells);
        var (relief, occupancy, locks) = (new int[count], new byte[count], new byte[count]);
        var (topSubstrate, topThickness, bottomSubstrate) = (new byte[count], new int[count], new byte[count]);
        var (bottomTop, fillCount) = (new int[count], new ushort[count]);
        var first = (chunk.Value / shape.ChunksX * side * shape.WidthCells) + (chunk.Value % shape.ChunksX * side);
        for (var slot = 0; slot < count; slot++)
        {
            var cell = new CellIndex(first + (slot / side * shape.WidthCells) + (slot % side));
            relief[slot] = terrain.Surface(cell).Units;
            occupancy[slot] = (byte)terrain.Occupancy(cell);
            locks[slot] = terrain.IsColumnLocked(cell) ? (byte)1 : (byte)0;
            var column = terrain.Column(cell);
            (topSubstrate[slot], topThickness[slot]) = (column.TopLayerSubstrate, column.TopLayerThickness);
            (bottomSubstrate[slot], bottomTop[slot]) = (column.BottomSubstrate, column.BottomTop.Units);
        }

        return new CapturedChunk(
            chunk,
            new ChunkGroundLayers(relief, occupancy, locks),
            new ChunkColumnLayers(topSubstrate, topThickness, bottomSubstrate, bottomTop, fillCount, []));
    }
}
