using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// Where the height point of a cell is drawn: at the centre the sampler reads (ADR-0017 D2).
public class TerrainRenderGridTests
{
    private const int ChunkSide = 16;
    private const int MapCells = 2 * ChunkSide;
    private const int PeakUnits = 2_000_000;
    private const float PeakMetres = 200f;

    private static readonly LayerId Relief = new(1);
    private static readonly GridShape Shape = new(MapCells, MapCells, ChunkSide);

    [Theory]
    [InlineData(2f, 1f)]
    [InlineData(1f, 0.5f)]
    public void TheDrawOffset_IsHalfTheCellSide(float cellSideMetres, float expectedMetres)
    {
        var grid = new TerrainRenderGrid(LayoutOf(cellSideMetres), MapCells);

        Assert.Equal(expectedMetres, grid.DrawOffsetMetres);
    }

    [Theory]
    [InlineData(2f, 0, 0)]
    [InlineData(2f, 17, 9)]
    [InlineData(2f, MapCells - 1, MapCells - 1)]
    [InlineData(1f, 0, 0)]
    [InlineData(1f, MapCells - 1, MapCells - 1)]
    public void TheDrawnPointOfACell_IsTheCentreTheSamplerReads(float cellSideMetres, int cellX, int cellZ)
    {
        var layout = LayoutOf(cellSideMetres);
        var sampler = new TerrainHeightSampler(ReliefWithAPeakAt(cellX, cellZ), layout);
        var offset = new TerrainRenderGrid(layout, MapCells).DrawOffsetMetres;

        // The engine puts texel (x, z) at (x, z) cell sides; the shader adds the offset on both axes.
        var drawn = new WorldPoint((cellX * cellSideMetres) + offset, (cellZ * cellSideMetres) + offset);

        Assert.Equal(PeakMetres, sampler.HeightAt(drawn));
    }

    private static TerrainHeightLayout LayoutOf(float cellSideMetres) => new(MapCells, MapCells, ChunkSide, cellSideMetres);

    private static MirrorLayer<int> ReliefWithAPeakAt(int cellX, int cellZ)
    {
        var grid = new FakeGrid<int>(Relief, Shape.ChunkCount);
        var layer = new MirrorLayer<int>(Relief, Shape.ChunkCount);
        var registry = Registry(grid.Publish);
        var mirror = new ViewMirror(layer);

        var chunk = Shape.ChunkOf(Shape.IndexOf(new GridCell(cellX, cellZ))).Value;
        grid.Edit(1, chunk, (cellZ % ChunkSide * ChunkSide) + (cellX % ChunkSide), PeakUnits);
        registry.Publish(ContextOf(1));
        mirror.Apply(Take(registry.View));
        return layer;
    }
}
