using System;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Vegetation;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// Story 032: where the green and the dry grass of each cell land in the textures of the card.
public class GreeneryTextureSlotsTests
{
    private const int ChunkSide = 16;
    private const int ChunkCells = ChunkSide * ChunkSide;
    private const int RegionSide = 32;

    // 3 × 3 chunks and regions of 2 × 2: four regions, with a margin past the map on both far edges.
    private static readonly TerrainHeightLayout Map = new(48, 48, ChunkSide, 2f);

    [Fact]
    public void Slots_OfAMap_HaveOneSquareLayerForEachRegionThatCoversIt()
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        Assert.Equal((4, RegionSide), (slots.LayerCount, slots.RegionSizeCells));
        Assert.All(
            Enumerable.Range(0, slots.LayerCount),
            layer => Assert.Equal(RegionSide * RegionSide * GreeneryTextureSlots.BytesPerTexel, slots.TexelsOf(layer).Length));
    }

    // Every texel, inside the map and past it: the margin repeats the nearest edge cell, as the heights do (D125).
    [Theory]
    [InlineData(48, 48)]
    [InlineData(64, 32)]
    [InlineData(16, 80)]
    public void Write_EveryChunk_PutsEachCellInItsTexel(int width, int height)
    {
        var layout = new TerrainHeightLayout(width, height, ChunkSide, 2f);
        var slots = new GreeneryTextureSlots(layout, RegionSide);

        for (var chunk = 0; chunk < (width / ChunkSide) * (height / ChunkSide); chunk++)
        {
            var (green, dry) = ChunkOf(layout, chunk);
            slots.Write(chunk, green, dry);
        }

        var regionsX = (width + RegionSide - 1) / RegionSide;
        var regionsZ = (height + RegionSide - 1) / RegionSide;
        Assert.Equal(regionsX * regionsZ, slots.LayerCount);
        for (var z = 0; z < regionsZ * RegionSide; z++)
        {
            for (var x = 0; x < regionsX * RegionSide; x++)
            {
                var layer = (z / RegionSide * regionsX) + (x / RegionSide);
                var offset = (((z % RegionSide) * RegionSide) + (x % RegionSide)) * GreeneryTextureSlots.BytesPerTexel;
                var (column, row) = (Math.Min(x, width - 1), Math.Min(z, height - 1));
                Assert.Equal(
                    (x, z, Green(column, row), Dry(column, row)),
                    (x, z, slots.TexelsOf(layer)[offset], slots.TexelsOf(layer)[offset + 1]));
            }
        }
    }

    [Theory]
    // Chunk 0 is inside the first region; chunk 2 is the far end of X and fills the margin of the second one.
    [InlineData(0, 0)]
    [InlineData(2, 1)]
    // The corner chunk of the map also fills the margin past both far edges.
    [InlineData(8, 3)]
    public void TakeChanged_AfterAWrite_NamesOnlyTheLayerItTouched(int chunk, int expected)
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        slots.Write(chunk, new byte[ChunkCells], new byte[ChunkCells]);

        Assert.Equal(expected, Assert.Single(Changed(slots)));
        Assert.Empty(Changed(slots));
    }

    [Theory]
    [InlineData(ChunkCells - 1, ChunkCells)]
    [InlineData(ChunkCells, ChunkCells + 1)]
    public void Write_AChunkOfAnotherSize_SaysHowManyCellsItHas(int greenCells, int dryCells)
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        var error = Assert.Throws<ArgumentException>(() => slots.Write(0, new byte[greenCells], new byte[dryCells]));

        Assert.Contains("256", error.Message, StringComparison.Ordinal);
        Assert.Empty(Changed(slots));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(9)]
    public void Write_AChunkOutsideTheMap_IsRefused(int chunk)
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        Assert.Throws<ArgumentOutOfRangeException>(() => slots.Write(chunk, new byte[ChunkCells], new byte[ChunkCells]));
    }

    [Fact]
    public void Write_AfterTheSlotsAreBuilt_DoesNotAllocate()
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);
        var green = new byte[ChunkCells];
        var dry = new byte[ChunkCells];
        slots.Write(8, green, dry);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var chunk = 0; chunk < 9; chunk++)
        {
            slots.Write(chunk, green, dry);
            slots.TakeChanged(0);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(4, slots.LayerCount);
    }

    // A rebuild starts from blank textures: what the replica already holds goes in at once.
    [Fact]
    public void WriteAll_AReplica_FillsEveryLayerWithWhatItHolds()
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);
        var replica = Replica(chunks: 9);
        var (green, dry) = ChunkOf(Map, 4);
        Publish(replica, chunk: 4, green, dry);

        slots.WriteAll(replica);

        // Chunk 4 starts at cell (16, 16), inside the first region.
        var offset = ((16 * RegionSide) + 16) * GreeneryTextureSlots.BytesPerTexel;
        Assert.Equal((Green(16, 16), Dry(16, 16)), (slots.TexelsOf(0)[offset], slots.TexelsOf(0)[offset + 1]));
        Assert.Equal([0, 1, 2, 3], Changed(slots));
    }

    [Fact]
    public void WriteAll_AReplicaOfAnotherMap_IsRefused()
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        Assert.Throws<ArgumentException>(() => slots.WriteAll(Replica(chunks: 4)));
    }

    [Theory]
    [InlineData(false, "not been built")]
    [InlineData(true, "TerrainBuildSource.Greenery")]
    public void NotBuiltError_SaysWhatIsMissing(bool viewBuilt, string expected) =>
        Assert.Contains(expected, GreeneryTextureSlots.NotBuiltError(viewBuilt).Message, StringComparison.Ordinal);

    private static byte Green(int column, int row) => (byte)((column + (3 * row)) % 251);

    private static byte Dry(int column, int row) => (byte)(((7 * column) + row) % 241);

    private static (byte[] Green, byte[] Dry) ChunkOf(TerrainHeightLayout layout, int chunk)
    {
        var chunksX = layout.WidthCells / ChunkSide;
        var green = new byte[ChunkCells];
        var dry = new byte[ChunkCells];
        for (var cell = 0; cell < ChunkCells; cell++)
        {
            var column = (chunk % chunksX * ChunkSide) + (cell % ChunkSide);
            var row = (chunk / chunksX * ChunkSide) + (cell / ChunkSide);
            green[cell] = Green(column, row);
            dry[cell] = Dry(column, row);
        }

        return (green, dry);
    }

    private static int[] Changed(GreeneryTextureSlots slots) =>
        Enumerable.Range(0, slots.LayerCount).Where(slots.TakeChanged).ToArray();

    private static GreeneryReplica Replica(int chunks) => new(
        new MirrorLayer<byte>(VegetationViewLayers.GrassGreen, chunks),
        new MirrorLayer<byte>(VegetationViewLayers.GrassDry, chunks));

    // The replica is only written through publications, as in the game.
    private static void Publish(GreeneryReplica replica, int chunk, byte[] green, byte[] dry)
    {
        var mirror = new ViewMirror(replica.Green, replica.Dry);
        var registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            writer.AddChunk<byte>(VegetationViewLayers.GrassGreen, chunk, 1, green);
            writer.AddChunk<byte>(VegetationViewLayers.GrassDry, chunk, 1, dry);
        });
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        mirror.Apply(publication);
        registry.View.Release(publication);
    }
}
