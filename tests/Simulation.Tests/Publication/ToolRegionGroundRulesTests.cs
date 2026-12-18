using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Publication;

// The occupancy and the channel lock of the chunks of the tool's region reach the view (ADR-0016 D8, TR-trazado-010).
public class ToolRegionGroundRulesTests
{
    private const int ChunkSide = 16;
    private const int ChunksWide = 3;
    private const int ChunksDeep = 2;
    private const int Cells = ChunkSide * ChunkSide * ChunksWide * ChunksDeep;
    private const int Surface = 100_000;
    private const int FillsDepthMax = 8;

    // Chunks by rows: 0 1 2 over 3 4 5. Chunk 4 has chunk 3 to the west and chunk 1 to the north.
    private static readonly GridShape Shape = new(ChunksWide * ChunkSide, ChunksDeep * ChunkSide, ChunkSide);

    private static readonly LayerId Occupancy = TerrainViewLayers.Occupancy;
    private static readonly LayerId Lock = TerrainViewLayers.ColumnLock;

    private readonly TerrainGrid _grid = new(Flat());
    private readonly PublisherRegistry _registry = new();
    private long _step;
    private StepPublication? _held;

    public ToolRegionGroundRulesTests() => _registry.Register(new TerrainPublisher(_grid, FillsDepthMax));

    [Fact]
    public void Publish_ARegionOfChunksThreeAndFour_CarriesTheOccupancyOfThoseTwoAndNoOther()
    {
        var publication = Run([3, 4]);

        Assert.Equal([3, 4], ChunksOf(publication, Occupancy));
    }

    [Fact]
    public void Publish_ARegionOfChunksThreeAndFour_CarriesTheLockOfThoseTwoAndNoOther()
    {
        var publication = Run([3, 4]);

        Assert.Equal([3, 4], ChunksOf(publication, Lock));
    }

    [Fact]
    public void Publish_TheOccupancyOfEachCell_IsThatOfTheReader()
    {
        Edit(TerrainEdit.CloseToWalking(new[] { At(3, 20), At(31, 31) }));
        Edit(Channel(Shape.EastFace(At(5, 18))));

        var publication = Run([3, 4]);

        foreach (var chunk in new[] { 3, 4 })
        {
            Assert.Equal(
                CellsOf(chunk).Select(cell => (byte)_grid.Occupancy(cell)),
                ValuesOf(publication, Occupancy, chunk));
        }
    }

    [Fact]
    public void Publish_TheLockOfEachCell_IsThatOfTheReader()
    {
        Edit(Channel(Shape.EastFace(At(5, 18))));
        Edit(Channel(Shape.SouthFace(At(20, 24))));

        var publication = Run([3, 4]);

        foreach (var chunk in new[] { 3, 4 })
        {
            Assert.Equal(
                CellsOf(chunk).Select(cell => _grid.IsColumnLocked(cell) ? (byte)1 : (byte)0),
                ValuesOf(publication, Lock, chunk));
        }
    }

    [Fact]
    public void Publish_AnOccupancyChangeWithoutAColumnChange_SendsTheChunkAgain()
    {
        Run([3, 4]);
        Edit(TerrainEdit.CloseToWalking(new[] { At(20, 20) }));

        var publication = Run([3, 4]);

        Assert.Equal([4], ChunksOf(publication, Occupancy));
        Assert.Empty(ChunksOf(publication, TerrainViewLayers.ColumnBottomSubstrate));
    }

    [Fact]
    public void Publish_ANewChannelInsideAChunk_SendsItsLockAgain()
    {
        Run([4]);
        Edit(Channel(Shape.EastFace(At(20, 20))));

        var publication = Run([4]);

        Assert.Equal([4], ChunksOf(publication, Lock));
        Assert.Equal(1, ValuesOf(publication, Lock, 4)[SlotOf(20, 20)]);
    }

    // The east face of (15, 20) belongs to chunk 3 and locks (16, 20), of chunk 4.
    [Fact]
    public void Publish_ANewChannelOnAFaceOfTheWesternChunk_SendsTheLockAgain()
    {
        Run([4]);
        Edit(Channel(Shape.EastFace(At(15, 20))));

        var publication = Run([4]);

        Assert.Equal([4], ChunksOf(publication, Lock));
        Assert.Equal(1, ValuesOf(publication, Lock, 4)[SlotOf(16, 20)]);
    }

    // The south face of (20, 15) belongs to chunk 1 and locks (20, 16), of chunk 4.
    [Fact]
    public void Publish_ANewChannelOnAFaceOfTheNorthernChunk_SendsTheLockAgain()
    {
        Run([4]);
        Edit(Channel(Shape.SouthFace(At(20, 15))));

        var publication = Run([4]);

        Assert.Equal([4], ChunksOf(publication, Lock));
        Assert.Equal(1, ValuesOf(publication, Lock, 4)[SlotOf(20, 16)]);
    }

    [Theory]
    [InlineData(15, 20, true)]
    [InlineData(20, 15, false)]
    [InlineData(20, 20, true)]
    public void Publish_AChannelTakenAway_SendsTheLockAgainUnlocked(int x, int z, bool isEast)
    {
        var face = isEast ? Shape.EastFace(At(x, z)) : Shape.SouthFace(At(x, z));
        Edit(Channel(face));
        Run([4]);
        Edit(TerrainEdit.ChannelRemoval(new[] { face }));

        var publication = Run([4]);

        Assert.Equal([4], ChunksOf(publication, Lock));
        Assert.All(ValuesOf(publication, Lock, 4), value => Assert.Equal(0, value));
    }

    [Fact]
    public void Publish_NothingChanged_SendsNothingAgain()
    {
        Edit(Channel(Shape.EastFace(At(20, 20))));
        var first = ChunksOf(Run([3, 4]), Lock);

        var publication = Run([3, 4]);

        Assert.Equal([3, 4], first);
        Assert.Empty(ChunksOf(publication, Occupancy));
        Assert.Empty(ChunksOf(publication, Lock));
    }

    [Fact]
    public void Publish_ARegionThatWasEmptiedAndComesBack_SendsBothAgain()
    {
        Run([4]);
        Run([]);

        var publication = Run([4]);

        Assert.Equal([4], ChunksOf(publication, Occupancy));
        Assert.Equal([4], ChunksOf(publication, Lock));
    }

    [Fact]
    public void Publish_AnEmptyRegion_CarriesNeitherLayer()
    {
        var withRegion = ChunksOf(Run([4]), Lock);

        var publication = Run([]);

        Assert.Equal([4], withRegion);
        Assert.Empty(ChunksOf(publication, Occupancy));
        Assert.Empty(ChunksOf(publication, Lock));
    }

    [Fact]
    public void PublishBetweenSteps_ANewRegion_DeliversBothWithoutRunningAStep()
    {
        _registry.StandAt(StepContextAt(7));
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [4] });

        Assert.True(_registry.PublishBetweenSteps());

        Assert.True(_registry.View.TryTakeNext(out var publication));
        Assert.Equal(7, publication.Step);
        Assert.Equal([4], ChunksOf(publication, Occupancy));
        Assert.Equal([4], ChunksOf(publication, Lock));
    }

    [Fact]
    public void Publish_WithARegion_GivesTheSameHashAsWithoutOne()
    {
        Edit(Channel(Shape.EastFace(At(20, 20))));
        Run([]);
        var without = Hash();

        var sent = ChunksOf(Run([3, 4]), Lock);

        Assert.Equal([3, 4], sent);
        Assert.Equal(without, Hash());
    }

    private static StepContext StepContextAt(long step) => default(StepContext) with { Step = step };

    private static TerrainEdit Channel(FaceIndex face) =>
        TerrainEdit.ChannelPlacement(new[] { new FaceChannelRow(face, 100, Surface - 500, 1_000, 1_000, false) });

    private static InitialTerrain Flat() => new()
    {
        Shape = Shape,
        SubstrateIds = ["substrate.earth"],
        Surface = Filled(Surface),
        ReferenceSurface = Filled(Surface),
        TopLayerSubstrate = Filled((byte)0),
        BottomSubstrate = Filled((byte)0),
        BottomTop = Filled(Surface - 3_000),
        Occupancy = Filled((byte)0),
    };

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static CellIndex At(int x, int z) => Shape.IndexOf(new(x, z));

    private static int SlotOf(int x, int z) => ((z % ChunkSide) * ChunkSide) + (x % ChunkSide);

    private static CellIndex[] CellsOf(int chunk) => Enumerable.Range(0, ChunkSide * ChunkSide)
        .Select(slot => At(
            (chunk % ChunksWide * ChunkSide) + (slot % ChunkSide),
            (chunk / ChunksWide * ChunkSide) + (slot / ChunkSide)))
        .ToArray();

    private static int[] ChunksOf(StepPublication publication, LayerId layer) =>
        publication.Chunks.Headers.ToArray()
            .Where(header => header.Layer == layer)
            .Select(header => header.ChunkIndex)
            .ToArray();

    private static byte[] ValuesOf(StepPublication publication, LayerId layer, int chunk)
    {
        var header = Assert.Single(
            publication.Chunks.Headers.ToArray(),
            found => found.Layer == layer && found.ChunkIndex == chunk);

        return publication.Chunks.Values<byte>(in header).ToArray();
    }

    private UInt128 Hash() => new StateHasher([_grid]).Compute().Total;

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
