using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Publication;

// The whole column of the chunks of the tool's region reaches the view (ADR-0010 D8, TR-trazado-010).
public class ToolRegionColumnTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Surface = 100_000;
    private const int TopLayerUnits = 3_000;
    private const int FillUnits = 200;
    private const int FillsDepthMax = 2;

    private const byte TopSoil = 0;
    private const byte Rock = 1;
    private const byte Rubble = 2;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private readonly TerrainGrid _grid = new(Flat());
    private readonly PublisherRegistry _registry = new();
    private long _step;
    private StepPublication? _held;

    public ToolRegionColumnTests() => _registry.Register(new TerrainPublisher(_grid, FillsDepthMax));

    [Fact]
    public void Publish_ARegionOfTwoChunks_CarriesTheColumnOfThoseTwoAndNoOther()
    {
        var publication = Run([1, 3]);

        Assert.Equal([1, 3], ChunksOf(publication, TerrainViewLayers.ColumnBottomSubstrate));
        Assert.Equal([1, 3], ChunksOf(publication, TerrainViewLayers.ColumnTopThickness));
    }

    [Fact]
    public void Publish_TheColumnOfAChunk_IsOneLayerPerPartOfTheColumn()
    {
        Edit(TerrainEdit.Fill(new[] { new CellThickness(At(1, 1), FillUnits) }, Rubble, hasSoil: true));

        var publication = Run([0]);

        Assert.Equal(TopSoil, ValueAt<byte>(publication, TerrainViewLayers.ColumnTopSubstrate, 0, 0));
        Assert.Equal(TopLayerUnits, ValueAt<int>(publication, TerrainViewLayers.ColumnTopThickness, 0, 0));
        Assert.Equal(Rock, ValueAt<byte>(publication, TerrainViewLayers.ColumnBottomSubstrate, 0, 0));
        Assert.Equal(Surface - TopLayerUnits, ValueAt<int>(publication, TerrainViewLayers.ColumnBottomTop, 0, 0));
        Assert.Equal<ushort>(0, ValueAt<ushort>(publication, TerrainViewLayers.ColumnFillCount, 0, 0));
        Assert.Equal<ushort>(1, ValueAt<ushort>(publication, TerrainViewLayers.ColumnFillCount, 0, ChunkSide + 1));
        Assert.Equal(
            new ColumnFill(Rubble, true, FillUnits),
            ValueAt<ColumnFill>(publication, TerrainViewLayers.ColumnFillAt(0), 0, ChunkSide + 1));
    }

    [Fact]
    public void Publish_AColumnWithMoreFillsThanTheCap_CarriesOnlyTheLayersOfTheCapAndTheRealCount()
    {
        var cell = At(1, 1);
        Edit(TerrainEdit.Fill(new[] { new CellThickness(cell, FillUnits) }, Rubble, hasSoil: true));
        Edit(TerrainEdit.Fill(new[] { new CellThickness(cell, FillUnits) }, Rubble, hasSoil: false));
        Edit(TerrainEdit.Fill(new[] { new CellThickness(cell, FillUnits) }, Rock, hasSoil: true));

        var publication = Run([0]);

        Assert.Equal<ushort>(FillsDepthMax + 1, ValueAt<ushort>(publication, TerrainViewLayers.ColumnFillCount, 0, ChunkSide + 1));
        Assert.Equal([0], ChunksOf(publication, TerrainViewLayers.ColumnFillAt(FillsDepthMax - 1)));
        Assert.Empty(ChunksOf(publication, TerrainViewLayers.ColumnFillAt(FillsDepthMax)));
    }

    [Fact]
    public void Publish_AChunkWithoutFills_CarriesNoFillLayer()
    {
        var publication = Run([0]);

        Assert.Empty(ChunksOf(publication, TerrainViewLayers.ColumnFillAt(0)));
    }

    [Fact]
    public void Publish_AColumnThatDidNotChange_IsNotSentAgain()
    {
        Run([1, 3]);

        var publication = Run([1, 3]);

        Assert.Empty(ChunksOf(publication, TerrainViewLayers.ColumnBottomSubstrate));
    }

    [Fact]
    public void Publish_AColumnThatChanged_IsSentAgainWithTheVersionOfItsEdit()
    {
        Run([3]);
        Edit(TerrainEdit.Fill(new[] { new CellThickness(At(17, 17), FillUnits) }, Rubble, hasSoil: false));

        var publication = Run([3]);

        var header = Assert.Single(
            publication.Chunks.Headers.ToArray(),
            found => found.Layer == TerrainViewLayers.ColumnFillCount);
        Assert.Equal((3, _step), (header.ChunkIndex, header.Version));
    }

    [Fact]
    public void Publish_ARegionThatWasEmptiedAndComesBack_IsSentAgain()
    {
        Run([3]);
        Run([]);

        var publication = Run([3]);

        Assert.Equal([3], ChunksOf(publication, TerrainViewLayers.ColumnBottomSubstrate));
    }

    [Fact]
    public void Publish_NoRegion_CarriesNoColumn()
    {
        var publication = Run([]);

        Assert.Empty(ChunksOf(publication, TerrainViewLayers.ColumnBottomSubstrate));
    }

    [Fact]
    public void PublishBetweenSteps_ANewRegion_DeliversItsColumnWithoutRunningAStep()
    {
        _registry.StandAt(StepContextAt(7));
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [2] });

        Assert.True(_registry.PublishBetweenSteps());

        Assert.True(_registry.View.TryTakeNext(out var publication));
        Assert.Equal(7, publication.Step);
        Assert.Equal([2], ChunksOf(publication, TerrainViewLayers.ColumnBottomSubstrate));
    }

    [Fact]
    public void Publish_AWholeSnapshot_CarriesNoColumn()
    {
        _registry.StandAt(StepContextAt(7));
        _registry.View.SetInterest(new ViewInterest([], true) { ToolRegionChunks = [2] });

        _registry.PublishBetweenSteps();

        Assert.True(_registry.View.TryTakeNext(out var publication));
        var snapshot = Assert.Single(publication.Shared<FullSnapshot>().ToArray());
        Assert.Empty(ChunksOf(snapshot.Chunks, TerrainViewLayers.ColumnBottomSubstrate));
    }

    [Fact]
    public void Publish_WithARegion_DoesNotChangeTheHashOfTheTerrain()
    {
        var before = new StateHasher([_grid]).Compute().Total;

        Run([0, 1, 2, 3]);

        Assert.Equal(before, new StateHasher([_grid]).Compute().Total);
    }

    private static StepContext StepContextAt(long step) => default(StepContext) with { Step = step };

    private static InitialTerrain Flat() => new()
    {
        Shape = Shape,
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

    private static int[] ChunksOf(StepPublication publication, LayerId layer) => ChunksOf(publication.Chunks, layer);

    private static int[] ChunksOf(ChunkDeltaSet chunks, LayerId layer) =>
        chunks.Headers.ToArray().Where(header => header.Layer == layer).Select(header => header.ChunkIndex).ToArray();

    private static T ValueAt<T>(StepPublication publication, LayerId layer, int chunk, int cell)
        where T : unmanaged
    {
        var header = publication.Chunks.Headers.ToArray().Single(found => found.Layer == layer && found.ChunkIndex == chunk);

        return publication.Chunks.Values<T>(in header)[cell];
    }

    private void Edit(TerrainEdit edit)
    {
        var editor = new TerrainEditor(_grid);
        Assert.True(editor.CanApply(edit, out var reason), reason.ToString());
        editor.Apply(edit);
        _grid.ChangeRecorder.Run(StepContextAt(++_step));
    }

    private StepPublication Run(ImmutableArray<int> region)
    {
        if (_held is { } previous)
        {
            _registry.View.Release(previous);
        }

        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = region });
        _registry.Publish(StepContextAt(_step));
        Assert.True(_registry.View.TryTakeNext(out var publication));
        _held = publication;

        return publication;
    }
}
