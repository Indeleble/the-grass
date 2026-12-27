using System;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Vegetation;
using Xunit;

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

        Assert.Equal((4, RegionSide, ChunkSide), (slots.LayerCount, slots.RegionSizeCells, slots.BlockSideCells));
        Assert.Equal(ChunkCells * GreeneryTextureSlots.BytesPerTexel, slots.BlockTexels.Length);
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
        var layers = new byte[slots.LayerCount][];
        for (var layer = 0; layer < layers.Length; layer++)
        {
            layers[layer] = new byte[RegionSide * RegionSide * GreeneryTextureSlots.BytesPerTexel];
        }

        for (var chunk = 0; chunk < (width / ChunkSide) * (height / ChunkSide); chunk++)
        {
            var (green, dry) = ChunkOf(layout, chunk);
            for (var ordinal = 0; ordinal < slots.BlockCountOf(chunk); ordinal++)
            {
                Copy(slots, slots.BlockOf(chunk, ordinal, green, dry), layers);
            }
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
                    (x, z, layers[layer][offset], layers[layer][offset + 1]));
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

        WriteAllBlocks(slots, chunk, new byte[ChunkCells], new byte[ChunkCells]);

        Assert.Equal(expected, Assert.Single(Changed(slots)));
        Assert.Empty(Changed(slots));
    }

    [Theory]
    [InlineData(ChunkCells - 1, ChunkCells)]
    [InlineData(ChunkCells, ChunkCells + 1)]
    public void BlockOf_AChunkOfAnotherSize_SaysHowManyCellsItHas(int greenCells, int dryCells)
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        var error = Assert.Throws<ArgumentException>(() => slots.BlockOf(0, 0, new byte[greenCells], new byte[dryCells]));

        Assert.Contains("256", error.Message, StringComparison.Ordinal);
        Assert.Empty(Changed(slots));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(9)]
    public void BlockOf_AChunkOutsideTheMap_IsRefused(int chunk)
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        Assert.Throws<ArgumentOutOfRangeException>(() => slots.BlockCountOf(chunk));
        Assert.Throws<ArgumentOutOfRangeException>(() => slots.BlockOf(chunk, 0, new byte[ChunkCells], new byte[ChunkCells]));
    }

    [Fact]
    public void BlockOf_AfterTheSlotsAreBuilt_DoesNotAllocate()
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);
        var green = new byte[ChunkCells];
        var dry = new byte[ChunkCells];
        WriteAllBlocks(slots, 8, green, dry);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var chunk = 0; chunk < 9; chunk++)
        {
            WriteAllBlocks(slots, chunk, green, dry);
            slots.TakeChanged(0);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(4, slots.LayerCount);
    }

    // A rebuild writes every chunk the replica holds, so it has to be of this map before anything is made.
    [Fact]
    public void RequireSameMap_AReplicaOfThisMap_IsAccepted()
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        slots.RequireSameMap(Replica(chunks: 9));

        Assert.Equal(9, slots.ChunkCount);
    }

    [Fact]
    public void RequireSameMap_AReplicaOfAnotherMap_IsRefused()
    {
        var slots = new GreeneryTextureSlots(Map, RegionSide);

        Assert.Throws<ArgumentException>(() => slots.RequireSameMap(Replica(chunks: 4)));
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

    private static void WriteAllBlocks(GreeneryTextureSlots slots, int chunk, byte[] green, byte[] dry)
    {
        for (var ordinal = 0; ordinal < slots.BlockCountOf(chunk); ordinal++)
        {
            slots.BlockOf(chunk, ordinal, green, dry);
        }
    }

    // What the engine side does with a block: it goes to its layer at its first cell.
    private static void Copy(GreeneryTextureSlots slots, GreeneryBlock block, byte[][] layers)
    {
        var rowBytes = slots.BlockSideCells * GreeneryTextureSlots.BytesPerTexel;
        for (var z = 0; z < slots.BlockSideCells; z++)
        {
            var offset = (((block.CellZ + z) * slots.RegionSizeCells) + block.CellX) * GreeneryTextureSlots.BytesPerTexel;
            slots.BlockTexels.AsSpan(z * rowBytes, rowBytes).CopyTo(layers[block.Layer].AsSpan(offset));
        }
    }

    private static int[] Changed(GreeneryTextureSlots slots) =>
        Enumerable.Range(0, slots.LayerCount).Where(slots.TakeChanged).ToArray();

    private static GreeneryReplica Replica(int chunks) => new(
        new MirrorLayer<byte>(VegetationViewLayers.GrassGreen, chunks),
        new MirrorLayer<byte>(VegetationViewLayers.GrassDry, chunks));
}
