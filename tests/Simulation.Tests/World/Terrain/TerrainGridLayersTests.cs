using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// The initial dense layers of the grid and their reading by chunk (ADR-0008 D2, D3, D8 and D9).
public class TerrainGridLayersTests
{
    private const int ChunkSide = 16;
    private const int ChunkCells = ChunkSide * ChunkSide;
    private const int Width = 3 * ChunkSide;
    private const int Height = 2 * ChunkSide;
    private const int Cells = Width * Height;
    private const int MaxSubstrates = 256;

    private static readonly GridShape Shape = new(Width, Height, ChunkSide);

    // Each layer follows its own sequence, so a layer read from the wrong array shows.
    private static int SurfaceOf(int cell) => cell - 100;

    private static byte TopOf(int cell) => (byte)(cell % 3);

    private static byte BottomOf(int cell) => (byte)((cell + 1) % 3);

    private static int BottomTopOf(int cell) => (2 * cell) - 5000;

    private static byte OccupancyOf(int cell) => (byte)(cell % 8);

    private static T[] Rows<T>(Func<int, T> value, int count = Cells) =>
        Enumerable.Range(0, count).Select(value).ToArray();

    private static string[] Ids(int count) =>
        Enumerable.Range(0, count).Select(index => $"substrate.{index}").ToArray();

    private static InitialTerrain Terrain() => new()
    {
        Shape = Shape,
        SubstrateIds = Ids(3),
        Surface = Rows(SurfaceOf),
        ReferenceSurface = Rows(SurfaceOf),
        TopLayerSubstrate = Rows(TopOf),
        BottomSubstrate = Rows(BottomOf),
        BottomTop = Rows(BottomTopOf),
        Occupancy = Rows(OccupancyOf),
    };

    [Theory]
    [InlineData(0)]
    [InlineData(Width - 1)]
    [InlineData(Width)]
    [InlineData(Cells - 1)]
    public void Surface_OfACell_IsTheGivenValue(int cell)
    {
        var grid = new TerrainGrid(Terrain());

        Assert.Equal(new Elevation(SurfaceOf(cell)), grid.Surface(new CellIndex(cell)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(Cells - 1)]
    public void Occupancy_OfACell_IsTheGivenBits(int cell)
    {
        var grid = new TerrainGrid(Terrain());

        Assert.Equal((CellOccupancy)OccupancyOf(cell), grid.Occupancy(new CellIndex(cell)));
    }

    [Fact]
    public void Shape_IsTheOneOfTheInitialTerrain()
    {
        Assert.Equal(Shape, new TerrainGrid(Terrain()).Shape);
    }

    [Fact]
    public void Grid_IsReadThroughTheReader()
    {
        Assert.IsAssignableFrom<ITerrainReader>(new TerrainGrid(Terrain()));
    }

    [Fact]
    public void ChangingTheSourceArrays_DoesNotChangeTheGrid()
    {
        var surface = Rows(SurfaceOf);
        var top = Rows(TopOf);
        var bottom = Rows(BottomOf);
        var bottomTop = Rows(BottomTopOf);
        var occupancy = Rows(OccupancyOf);
        var grid = new TerrainGrid(Terrain() with
        {
            Surface = surface,
            TopLayerSubstrate = top,
            BottomSubstrate = bottom,
            BottomTop = bottomTop,
            Occupancy = occupancy,
        });

        Array.Fill(surface, 1);
        Array.Fill(top, (byte)2);
        Array.Fill(bottom, (byte)2);
        Array.Fill(bottomTop, 1);
        Array.Fill(occupancy, (byte)7);

        Assert.Equal(new Elevation(SurfaceOf(0)), grid.Surface(new CellIndex(0)));
        Assert.Equal(TopOf(0), Copy(grid, TerrainLayers.TopLayerSubstrate)[0]);
        Assert.Equal(BottomOf(0), Copy(grid, TerrainLayers.BottomSubstrate)[0]);
        Assert.Equal(BottomTopOf(0), Copy(grid, TerrainLayers.BottomTop)[0]);
        Assert.Equal(OccupancyOf(0), Copy(grid, TerrainLayers.Occupancy)[0]);
    }

    [Theory]
    [InlineData(nameof(InitialTerrain.Surface), Cells - 1)]
    [InlineData(nameof(InitialTerrain.Surface), Cells + 1)]
    [InlineData(nameof(InitialTerrain.ReferenceSurface), Cells - 1)]
    [InlineData(nameof(InitialTerrain.TopLayerSubstrate), Cells - 1)]
    [InlineData(nameof(InitialTerrain.BottomSubstrate), Cells + 1)]
    [InlineData(nameof(InitialTerrain.BottomTop), 0)]
    [InlineData(nameof(InitialTerrain.Occupancy), Cells - 1)]
    public void ArrayThatDoesNotFitTheShape_IsRefused(string layer, int length)
    {
        var terrain = WithLength(layer, length);

        Assert.Throws<ArgumentException>(() => new TerrainGrid(terrain));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SubstrateBeyondTheListOfIds_IsRefused(bool inTheTopLayer)
    {
        var substrates = Rows(TopOf);
        substrates[Cells - 1] = 3;
        var terrain = inTheTopLayer
            ? Terrain() with { TopLayerSubstrate = substrates }
            : Terrain() with { BottomSubstrate = substrates };

        Assert.Throws<ArgumentException>(() => new TerrainGrid(terrain));
    }

    [Fact]
    public void ListOfIds_HoldsAsManyAsAByteCanName()
    {
        var top = Rows(TopOf);
        top[0] = byte.MaxValue;

        var grid = new TerrainGrid(Terrain() with { SubstrateIds = Ids(MaxSubstrates), TopLayerSubstrate = top });

        Assert.Equal(byte.MaxValue, Copy(grid, TerrainLayers.TopLayerSubstrate)[0]);
    }

    [Fact]
    public void ListOfIds_LongerThanAByteCanName_IsRefused()
    {
        var terrain = Terrain() with { SubstrateIds = Ids(MaxSubstrates + 1) };

        Assert.Throws<ArgumentException>(() => new TerrainGrid(terrain));
    }

    [Theory]
    [InlineData("substrate.0", "substrate.1", "substrate.0")]
    [InlineData("substrate.0", "", "substrate.2")]
    [InlineData("substrate.0", "substrate.1", "  ")]
    public void ListOfIds_WithARepeatedOrBlankId_IsRefused(string first, string second, string third)
    {
        var terrain = Terrain() with { SubstrateIds = [first, second, third] };

        Assert.Throws<ArgumentException>(() => new TerrainGrid(terrain));
    }

    // Chunk 4 is the second of the second row of chunks: its first cell is (16, 16).
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(2, 32, 0)]
    [InlineData(4, 16, 16)]
    [InlineData(5, 32, 16)]
    public void CopyChunk_GivesSixteenRunsOfSixteenValues_RowByRow(int chunk, int left, int top)
    {
        var grid = new TerrainGrid(Terrain());
        var destination = new int[ChunkCells];

        grid.CopyChunk(new TerrainChunk(chunk), TerrainLayers.Surface, destination);

        var expected = Rows(
            index => SurfaceOf((((index / ChunkSide) + top) * Width) + left + (index % ChunkSide)),
            ChunkCells);
        Assert.Equal(expected, destination);
    }

    [Fact]
    public void CopyChunk_ReadsEveryDenseLayer()
    {
        var grid = new TerrainGrid(Terrain());
        var cell = (ChunkSide * Width) + ChunkSide;
        var chunk = new TerrainChunk(4);

        Assert.Equal(SurfaceOf(cell), Copy(grid, TerrainLayers.Surface, chunk)[0]);
        Assert.Equal(TopOf(cell), Copy(grid, TerrainLayers.TopLayerSubstrate, chunk)[0]);
        Assert.Equal(BottomOf(cell), Copy(grid, TerrainLayers.BottomSubstrate, chunk)[0]);
        Assert.Equal(BottomTopOf(cell), Copy(grid, TerrainLayers.BottomTop, chunk)[0]);
        Assert.Equal(OccupancyOf(cell), Copy(grid, TerrainLayers.Occupancy, chunk)[0]);
    }

    [Fact]
    public void CopyChunk_IntoALargerDestination_LeavesTheRestAlone()
    {
        var grid = new TerrainGrid(Terrain());
        var destination = new int[ChunkCells + 1];
        destination[ChunkCells] = int.MaxValue;

        grid.CopyChunk(new TerrainChunk(0), TerrainLayers.Surface, destination);

        Assert.Equal(int.MaxValue, destination[ChunkCells]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ChunkCells - 1)]
    public void CopyChunk_IntoASmallerDestination_IsRefused(int length)
    {
        var grid = new TerrainGrid(Terrain());

        Assert.Throws<ArgumentException>(
            () => grid.CopyChunk(new TerrainChunk(0), TerrainLayers.Surface, new int[length]));
    }

    [Fact]
    public void CopyChunk_BeyondTheMap_IsRefused()
    {
        var grid = new TerrainGrid(Terrain());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => grid.CopyChunk(new TerrainChunk(Shape.ChunkCount), TerrainLayers.Surface, new int[ChunkCells]));
    }

    [Fact]
    public void CopyChunk_OfNoLayer_IsRefused()
    {
        var grid = new TerrainGrid(Terrain());

        Assert.Throws<ArgumentException>(
            () => grid.CopyChunk(new TerrainChunk(0), default(DenseLayer<int>), new int[ChunkCells]));
    }

    // Six layers: surface, F3 reference and top of the bottom layer (int), two substrates and occupancy (byte).
    // At 15 B per cell they are 60 MB on a map of 4 km and 240 MB on one of 8 km.
    [Fact]
    public void DenseLayers_TakeFifteenBytesPerCell()
    {
        var bytesPerCell = typeof(TerrainGrid)
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(field => field.FieldType.IsArray)
            .Sum(field => SizeOfElement(field.FieldType.GetElementType()!));

        Assert.Equal(15, bytesPerCell);
        Assert.True(bytesPerCell * 4_000_000L <= 60_000_000L);
        Assert.True(bytesPerCell * 16_000_000L <= 240_000_000L);
    }

    private static int SizeOfElement(Type element) => element switch
    {
        _ when element == typeof(int) => Unsafe.SizeOf<int>(),
        _ when element == typeof(byte) || element == typeof(CellOccupancy) => Unsafe.SizeOf<byte>(),
        _ => throw new InvalidOperationException($"Unexpected dense layer of {element.Name}."),
    };

    private static T[] Copy<T>(TerrainGrid grid, DenseLayer<T> layer, TerrainChunk chunk = default)
        where T : unmanaged
    {
        var destination = new T[ChunkCells];
        grid.CopyChunk(chunk, layer, destination);

        return destination;
    }

    private static InitialTerrain WithLength(string layer, int length)
    {
        var terrain = Terrain();
        var ints = new int[length];
        var bytes = new byte[length];

        return layer switch
        {
            nameof(InitialTerrain.Surface) => terrain with { Surface = ints },
            nameof(InitialTerrain.ReferenceSurface) => terrain with { ReferenceSurface = ints },
            nameof(InitialTerrain.TopLayerSubstrate) => terrain with { TopLayerSubstrate = bytes },
            nameof(InitialTerrain.BottomSubstrate) => terrain with { BottomSubstrate = bytes },
            nameof(InitialTerrain.BottomTop) => terrain with { BottomTop = ints },
            nameof(InitialTerrain.Occupancy) => terrain with { Occupancy = bytes },
            _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null),
        };
    }
}
