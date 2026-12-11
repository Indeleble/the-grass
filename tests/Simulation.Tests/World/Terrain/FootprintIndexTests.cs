using System;
using System.Linq;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// The per-chunk index of the entities that touch the grid (ADR-0008 D6, ADR-0015 D1).
public class FootprintIndexTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 3 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const byte Building = 1;
    private const byte Wall = 2;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static InitialTerrain Flat() => new()
    {
        Shape = Shape,
        SubstrateIds = ["substrate.earth"],
        Surface = Filled(100_000),
        ReferenceSurface = Filled(100_000),
        TopLayerSubstrate = Filled((byte)0),
        BottomSubstrate = Filled((byte)0),
        BottomTop = Filled(97_000),
        Occupancy = Filled((byte)0),
    };

    private static CellIndex Cell(int x, int z) => new((z * MapSide) + x);

    private static GridFootprint Cover(params CellIndex[] cells) => GridFootprint.OfCells(cells);

    private static FootprintOwner Owner(long id, byte kind = Building) => new(kind, id);

    private static FootprintOwner[] In(TerrainGrid grid, int chunk) =>
        grid.EntitiesIn(new TerrainChunk(chunk)).ToArray();

    private static FootprintOwner[][] Snapshot(TerrainGrid grid) =>
        Enumerable.Range(0, Shape.ChunkCount).Select(chunk => In(grid, chunk)).ToArray();

    // Chunks 0 and 1 are side by side on the first row of chunks.
    private static GridFootprint AcrossTheFirstTwoChunks() => Cover(Cell(15, 3), Cell(16, 3), Cell(17, 3));

    [Fact]
    public void Add_AFootprintOnTwoChunks_ListsTheEntityInBothOnce()
    {
        var grid = new TerrainGrid(Flat());

        grid.Footprints.Add(Owner(7), AcrossTheFirstTwoChunks());

        Assert.Equal([Owner(7)], In(grid, 0));
        Assert.Equal([Owner(7)], In(grid, 1));
        Assert.Empty(In(grid, 2));
    }

    [Fact]
    public void Add_SeveralEntities_KeepsEachListInAscendingOrder()
    {
        var grid = new TerrainGrid(Flat());

        grid.Footprints.Add(Owner(1, Wall), Cover(Cell(0, 0)));
        grid.Footprints.Add(Owner(9), Cover(Cell(1, 0)));
        grid.Footprints.Add(Owner(2), Cover(Cell(2, 0)));

        Assert.Equal([Owner(2), Owner(9), Owner(1, Wall)], In(grid, 0));
    }

    [Fact]
    public void Add_AnEntityAlreadyThere_Throws()
    {
        var grid = new TerrainGrid(Flat());
        grid.Footprints.Add(Owner(1), Cover(Cell(0, 0)));

        Assert.Throws<InvalidOperationException>(() => grid.Footprints.Add(Owner(1), Cover(Cell(40, 40))));
        Assert.Empty(In(grid, Shape.ChunkCount - 1));
    }

    [Fact]
    public void Add_AFaceFootprint_ListsItInTheChunkOfTheOwnerCell()
    {
        var grid = new TerrainGrid(Flat());

        grid.Footprints.Add(Owner(3, Wall), GridFootprint.OfFaces([Shape.EastFace(Cell(15, 0))]));

        Assert.Equal([Owner(3, Wall)], In(grid, 0));
        Assert.Empty(In(grid, 1));
    }

    [Fact]
    public void Remove_AnEntity_LeavesNoTraceInItsChunks()
    {
        var grid = new TerrainGrid(Flat());
        grid.Footprints.Add(Owner(7), AcrossTheFirstTwoChunks());

        grid.Footprints.Remove(Owner(7));

        Assert.Empty(In(grid, 0));
        Assert.Empty(In(grid, 1));
    }

    [Fact]
    public void Remove_AnEntityThatIsNotThere_Throws()
    {
        var grid = new TerrainGrid(Flat());

        Assert.Throws<InvalidOperationException>(() => grid.Footprints.Remove(Owner(7)));
    }

    [Fact]
    public void Move_AnEntity_LeavesTheChunksItNoLongerTouches()
    {
        var grid = new TerrainGrid(Flat());
        grid.Footprints.Add(Owner(7), AcrossTheFirstTwoChunks());

        grid.Footprints.Move(Owner(7), Cover(Cell(20, 3), Cell(33, 3)));

        Assert.Empty(In(grid, 0));
        Assert.Equal([Owner(7)], In(grid, 1));
        Assert.Equal([Owner(7)], In(grid, 2));
    }

    [Fact]
    public void Move_ToAFootprintOffTheMap_ThrowsAndKeepsTheOldOne()
    {
        var grid = new TerrainGrid(Flat());
        grid.Footprints.Add(Owner(7), AcrossTheFirstTwoChunks());

        Assert.ThrowsAny<ArgumentException>(
            () => grid.Footprints.Move(Owner(7), Cover(Cell(0, 0), new CellIndex(Cells))));

        Assert.Equal([Owner(7)], In(grid, 0));
        Assert.Equal([Owner(7)], In(grid, 1));
    }

    [Fact]
    public void Rebuilt_AfterAddsMovesAndRemovesInAnyOrder_EqualsIncremental()
    {
        var incremental = new TerrainGrid(Flat());
        incremental.Footprints.Add(Owner(5), AcrossTheFirstTwoChunks());
        incremental.Footprints.Add(Owner(1), Cover(Cell(1, 1)));
        incremental.Footprints.Add(Owner(3, Wall), GridFootprint.OfFaces([Shape.SouthFace(Cell(40, 40))]));
        incremental.Footprints.Add(Owner(2), Cover(Cell(2, 2)));
        incremental.Footprints.Remove(Owner(1));
        incremental.Footprints.Move(Owner(2), Cover(Cell(40, 2)));

        var rebuilt = new TerrainGrid(Flat());
        rebuilt.Footprints.Add(Owner(2), Cover(Cell(40, 2)));
        rebuilt.Footprints.Add(Owner(3, Wall), GridFootprint.OfFaces([Shape.SouthFace(Cell(40, 40))]));
        rebuilt.Footprints.Add(Owner(5), AcrossTheFirstTwoChunks());

        Assert.Equal(Snapshot(rebuilt), Snapshot(incremental));
    }

    [Fact]
    public void Footprint_Empty_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => GridFootprint.OfCells([]));
        Assert.Throws<ArgumentException>(() => GridFootprint.OfFaces([]));
    }

    [Fact]
    public void Add_AFootprintOffTheMap_ThrowsAndAddsNothing()
    {
        var grid = new TerrainGrid(Flat());

        Assert.ThrowsAny<ArgumentException>(
            () => grid.Footprints.Add(Owner(1), Cover(Cell(0, 0), new CellIndex(Cells))));
        Assert.ThrowsAny<ArgumentException>(
            () => grid.Footprints.Add(Owner(2), GridFootprint.OfFaces([new FaceIndex(Shape.FaceCount)])));
        Assert.All(Snapshot(grid), Assert.Empty);
    }
}
