using System;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Tests.Publicacion;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// What the terrain sends to the view: relief and the substrate in sight, by dirty chunk (ADR-0010 D3 and D4).
public class TerrainPublisherTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Surface = 100_000;
    private const int TopLayerUnits = 3_000;
    private const int FillsDepthMax = 8;

    private const byte TopSoil = 0;
    private const byte Rock = 1;
    private const byte Rubble = 2;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private readonly TerrainGrid _grid = new(Flat(Shape));
    private readonly PublisherRegistry _registry = new();
    private long _step;

    public TerrainPublisherTests() => _registry.Register(new TerrainPublisher(_grid, FillsDepthMax));

    [Fact]
    public void Publish_AStepThatMovesTwoChunks_SendsThoseTwoReliefChunksWithItsStep()
    {
        Run();

        var publication = Run(Dig(100, At(1, 0), At(17, 17)));

        Assert.Equal(
            [(0, _step), (3, _step)],
            HeadersOf(publication.Chunks, TerrainViewLayers.Relief));
    }

    [Fact]
    public void Publish_ARiseOfAnObstacle_SendsTheReliefAndNoSubstrate()
    {
        var publication = Run(TerrainEdit.ObstacleRise(On(500, At(1, 0))));

        Assert.Equal([(0, _step)], HeadersOf(publication.Chunks, TerrainViewLayers.Relief));
        Assert.Empty(HeadersOf(publication.Chunks, TerrainViewLayers.Substrate));
    }

    [Fact]
    public void Publish_WholeLayers_SendsEveryChunkOfBothLayersWithTheStepOfItsLastEdit()
    {
        Run(Dig(100, At(0, 0)));
        Run(Dig(100, At(16, 0)));
        _registry.View.SetInterest(new ViewInterest([], true));

        Assert.True(_registry.PublishBetweenSteps());

        var publication = Take();
        var snapshot = Assert.Single(publication.Shared<FullSnapshot>().ToArray());
        (int, long)[] expected = [(0, 1), (1, 2), (2, 0), (3, 0)];
        Assert.Equal(expected, HeadersOf(snapshot.Chunks, TerrainViewLayers.Relief));
        Assert.Equal(expected, HeadersOf(snapshot.Chunks, TerrainViewLayers.Substrate));
    }

    [Fact]
    public void Publish_Relief_IsTheSurfaceOfTheGridRowByRow()
    {
        // Cell (18, 17) is the third of the second row of chunk 3.
        var publication = Run(Dig(70, At(18, 17)));

        var heights = ValuesOf<int>(publication.Chunks, TerrainViewLayers.Relief, 3);

        var expected = Enumerable.Repeat(Surface, ChunkDeltaSet.ValuesPerChunk).ToArray();
        expected[ChunkSide + 2] = Surface - 70;
        Assert.Equal(expected, heights);
    }

    [Fact]
    public void Publish_Substrate_IsTheLayerInSightOfEachCell()
    {
        var publication = Run(
            TerrainEdit.Fill(On(200, At(1, 0)), Rubble, hasSoil: true),
            Dig(TopLayerUnits, At(2, 0)),
            Dig(TopLayerUnits - 1, At(3, 0)));

        var substrates = ValuesOf<byte>(publication.Chunks, TerrainViewLayers.Substrate, 0);

        Assert.Equal([TopSoil, Rubble, Rock, TopSoil], substrates[..4]);
    }

    [Fact]
    public void Publish_AStepWithoutTerrainChanges_SendsNoChunk()
    {
        Run(Dig(100, At(0, 0)));

        var publication = Run();

        Assert.True(publication.Chunks.Headers.IsEmpty);
    }

    [Fact]
    public void Publish_DoesNotChangeTheStateOfTheTerrain()
    {
        Run(Dig(100, At(0, 0)));
        var before = new StateHasher([_grid]).Compute().Total;
        _registry.View.SetInterest(new ViewInterest([], true));

        _registry.PublishBetweenSteps();

        Assert.Equal(before, new StateHasher([_grid]).Compute().Total);
    }

    [Fact]
    public void Publish_AStepOnItsWarmPath_AllocatesNothingPerChunk()
    {
        var publisher = new TerrainPublisher(_grid, FillsDepthMax);
        var registry = new PublisherRegistry();
        registry.Register(publisher);
        for (var step = 0; step < 3; step++)
        {
            Edit(Dig(100, At(1, 0), At(17, 17)));
            PublishAndRelease(registry);
        }

        Edit(Dig(100, At(1, 0), At(17, 17)));
        var before = GC.GetAllocatedBytesForCurrentThread();
        PublishAndRelease(registry);

        PublicationFakes.AssertAllocatesNoArrays(GC.GetAllocatedBytesForCurrentThread() - before, releases: 1);
    }

    [Fact]
    public void Constructor_AGridWithChunksOfAnotherSide_Throws()
    {
        var grid = new TerrainGrid(Flat(new GridShape(MapSide, MapSide, ChunkSide / 2)));

        Assert.Throws<ArgumentException>(() => new TerrainPublisher(grid, FillsDepthMax));
    }

    [Fact]
    public void Layers_HaveDifferentIds() =>
        Assert.NotEqual(TerrainViewLayers.Relief, TerrainViewLayers.Substrate);

    private static InitialTerrain Flat(GridShape shape) => new()
    {
        Shape = shape,
        SubstrateIds = ["substrate.earth", "substrate.rock", "substrate.rubble"],
        Surface = Filled(Surface),
        ReferenceSurface = Filled(Surface),
        TopLayerSubstrate = Filled(TopSoil),
        BottomSubstrate = Filled(Rock),
        BottomTop = Filled(Surface - TopLayerUnits),
        Occupancy = Filled((byte)0),
    };

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static CellIndex At(int x, int z) => Shape.IndexOf(new(x, z));

    private static CellThickness[] On(int units, params CellIndex[] cells) =>
        cells.Select(cell => new CellThickness(cell, units)).ToArray();

    private static TerrainEdit Dig(int units, params CellIndex[] cells) => TerrainEdit.Excavation(On(units, cells));

    private static (int Chunk, long Version)[] HeadersOf(ChunkDeltaSet chunks, LayerId layer) =>
        chunks.Headers.ToArray()
            .Where(header => header.Layer == layer)
            .Select(header => (header.ChunkIndex, header.Version))
            .ToArray();

    private static T[] ValuesOf<T>(ChunkDeltaSet chunks, LayerId layer, int chunk)
        where T : unmanaged
    {
        var header = chunks.Headers.ToArray().Single(found => found.Layer == layer && found.ChunkIndex == chunk);

        return chunks.Values<T>(in header).ToArray();
    }

    private void Edit(params TerrainEdit[] edits)
    {
        var editor = new TerrainEditor(_grid);
        foreach (var edit in edits)
        {
            Assert.True(editor.CanApply(edit, out var reason), reason.ToString());
            editor.Apply(edit);
        }

        var context = default(StepContext) with { Step = ++_step };
        _grid.ChangeRecorder.Run(in context);
    }

    private void PublishAndRelease(PublisherRegistry registry)
    {
        var context = default(StepContext) with { Step = _step };
        registry.Publish(in context);
        if (registry.View.TryTakeNext(out var publication))
        {
            registry.View.Release(publication);
        }
    }

    private StepPublication Run(params TerrainEdit[] edits)
    {
        Edit(edits);
        var context = default(StepContext) with { Step = _step };
        _registry.Publish(in context);

        return Take();
    }

    private StepPublication Take()
    {
        Assert.True(_registry.View.TryTakeNext(out var publication));

        return publication;
    }
}
