using System;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Tests.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// Shape and indices of the terrain grid (ADR-0008 D1, D2 and D5).
public class GridShapeTests
{
    private const int Side = 2000;
    private const int ChunkSide = 16;
    private const int Cells = Side * Side;
    private const int SideMm = Side * GridResolve.CellSizeMm;

    private static GridShape Map() => new(Side, Side, ChunkSide);

    // Wider than high is wrong in one axis and right in the other: a swap of width and height shows.
    private static GridShape Rectangle() => new(32, 48, ChunkSide);

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1999, 0, 1999)]
    [InlineData(0, 1, 2000)]
    [InlineData(1999, 1999, 3_999_999)]
    public void CellIndex_IsRowMajor_BothWays(int x, int z, int index)
    {
        Assert.Equal(new CellIndex(index), Map().IndexOf(new GridCell(x, z)));
        Assert.Equal(new GridCell(x, z), Map().CellAt(new CellIndex(index)));
    }

    [Fact]
    public void CellIndex_OnARectangle_UsesTheWidth()
    {
        Assert.Equal(new CellIndex(65), Rectangle().IndexOf(new GridCell(1, 2)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2001)]
    [InlineData(Cells - 1)]
    public void OwnFaces_OfACell_AreEastThenSouth(int index)
    {
        Assert.Equal(new FaceIndex(2 * index), Map().EastFace(new CellIndex(index)));
        Assert.Equal(new FaceIndex((2 * index) + 1), Map().SouthFace(new CellIndex(index)));
    }

    [Fact]
    public void Counts_FollowTheShape()
    {
        var shape = Rectangle();

        Assert.Equal((32, 48, 16), (shape.WidthCells, shape.HeightCells, shape.ChunkSideCells));
        Assert.Equal(1536, shape.CellCount);
        Assert.Equal(3072, shape.FaceCount);
        Assert.Equal((2, 3, 6), (shape.ChunksX, shape.ChunksZ, shape.ChunkCount));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1999, 1999, 0)]
    [InlineData(2000, 0, 1)]
    [InlineData(0, 2000, Side)]
    [InlineData(SideMm - 1, SideMm - 1, Cells - 1)]
    public void CellOfAPosition_IsTheIntegerDivisionOfEachAxis(int xMm, int zMm, int index)
    {
        Assert.Equal(new CellIndex(index), Map().CellContaining(new Mm2(xMm, zMm)));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(SideMm, 0)]
    [InlineData(0, SideMm)]
    public void PositionOutsideTheMap_IsRefused(int xMm, int zMm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Map().CellContaining(new Mm2(xMm, zMm)));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(15, 15, 0)]
    [InlineData(16, 0, 1)]
    [InlineData(0, 16, 125)]
    [InlineData(1999, 1999, 15_624)]
    public void ChunksAreNumberedByRows(int x, int z, int chunk)
    {
        var shape = Map();

        Assert.Equal(new TerrainChunk(chunk), shape.ChunkOf(shape.IndexOf(new GridCell(x, z))));
    }

    [Theory]
    [InlineData(17, 32, ChunkSide)]
    [InlineData(32, 17, ChunkSide)]
    [InlineData(8, 32, ChunkSide)]
    public void SideThatIsNotAMultipleOfTheChunkSide_IsRefused(int width, int height, int chunkSide)
    {
        Assert.Throws<ArgumentException>(() => new GridShape(width, height, chunkSide));
    }

    [Theory]
    [InlineData(0, 32, ChunkSide)]
    [InlineData(32, 0, ChunkSide)]
    [InlineData(32, 32, 0)]
    [InlineData(-32, 32, ChunkSide)]
    [InlineData(32, -32, ChunkSide)]
    [InlineData(32, 32, -16)]
    public void SizeThatIsNotPositive_IsRefused(int width, int height, int chunkSide)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridShape(width, height, chunkSide));
    }

    [Fact]
    public void MapWhoseFacesDoNotFitAnIndex_IsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridShape(32_768, 32_768, ChunkSide));
    }

    [Fact]
    public void NegativeIndex_IsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CellIndex(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaceIndex(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainChunk(-1));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(Side, 0)]
    [InlineData(0, Side)]
    public void CellOutsideTheMap_IsRefused(int x, int z)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Map().IndexOf(new GridCell(x, z)));
    }

    [Fact]
    public void IndexBeyondTheMap_IsRefused()
    {
        var beyond = new CellIndex(Cells);

        Assert.Throws<ArgumentOutOfRangeException>(() => Map().CellAt(beyond));
        Assert.Throws<ArgumentOutOfRangeException>(() => Map().EastFace(beyond));
        Assert.Throws<ArgumentOutOfRangeException>(() => Map().SouthFace(beyond));
        Assert.Throws<ArgumentOutOfRangeException>(() => Map().ChunkOf(beyond));
    }

    [Fact]
    public void Defaults_AreTheFirstCellItsEastFaceAndLevelZero()
    {
        Assert.Equal(Map().IndexOf(new GridCell(0, 0)), default(CellIndex));
        Assert.Equal(Map().EastFace(default), default(FaceIndex));
        Assert.Equal(new Elevation(0), default(Elevation));
    }

    [Fact]
    public void Elevation_CanBeBelowZero()
    {
        Assert.Equal(-1, new Elevation(-1).Units);
    }

    // A guard, not a driver: it holds from the first skeleton on.
    [Fact]
    public void TerrainModule_UsesNoFloatingPoint()
    {
        const string prefix = "TheGrass.Simulation.World.Terrain.";
        var simulation = Assembly.Load("TheGrass.Simulation");
        var types = simulation.GetTypes()
            .Where(type => type.FullName!.StartsWith(prefix, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(types);
        Assert.Empty(GeometryRules.InexactUses(simulation, prefix));
        Assert.Empty(GeometryRules.PublicDoubles(types));
    }
}
