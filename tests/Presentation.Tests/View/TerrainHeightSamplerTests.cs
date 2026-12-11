using System;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// The height of the ground in the view, from the replica of the relief (ADR-0017 D2).
public class TerrainHeightSamplerTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const float CellSide = 2f;
    private const float Tolerance = 0.001f;

    private static readonly LayerId Relief = new(1);
    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, CellSide);

    private readonly FakeGrid<int> _grid = new(Relief, Shape.ChunkCount);
    private readonly MirrorLayer<int> _mirrorLayer = new(Relief, Shape.ChunkCount);
    private readonly PublisherRegistry _registry;
    private readonly ViewMirror _mirror;
    private readonly TerrainHeightSampler _sampler;
    private long _step;

    public TerrainHeightSamplerTests()
    {
        _registry = Registry(_grid.Publish);
        _mirror = new ViewMirror(_mirrorLayer);
        _sampler = new TerrainHeightSampler(_mirrorLayer, Layout);
    }

    [Fact]
    public void HeightAt_TheCentreOfACell_IsExactlyItsHeightInMetres()
    {
        SetHeight(5, 7, 25_000);
        Publish();

        Assert.Equal(2.5f, _sampler.HeightAt(CentreOf(5, 7)));
    }

    [Fact]
    public void HeightAt_BetweenFourCentres_IsTheirBilinearMix()
    {
        SetHeight(2, 3, 0);
        SetHeight(3, 3, 10_000);
        SetHeight(2, 4, 20_000);
        SetHeight(3, 4, 30_000);
        Publish();

        var middle = new WorldPoint(CentreOf(2, 3).X + (CellSide / 2), CentreOf(2, 3).Z + (CellSide / 2));
        var quarter = new WorldPoint(CentreOf(2, 3).X + (CellSide / 4), CentreOf(2, 3).Z);

        Assert.Equal(1.5f, _sampler.HeightAt(middle), Tolerance);
        Assert.Equal(0.25f, _sampler.HeightAt(quarter), Tolerance);
    }

    [Fact]
    public void HeightAt_AcrossTheEdgeOfAChunk_MixesTheCellsOfBothChunks()
    {
        SetHeight(ChunkSide - 1, 5, 0);
        SetHeight(ChunkSide, 5, 10_000);
        Publish();

        var edge = new WorldPoint(ChunkSide * CellSide, CentreOf(0, 5).Z);

        Assert.Equal(0.5f, _sampler.HeightAt(edge), Tolerance);
    }

    [Theory]
    [InlineData(0.4f, 0.4f)] // inside the half cell of the edge
    [InlineData(-10f, -10f)] // beyond the north-west corner
    [InlineData(-3f, 1f)] // beyond the west edge
    [InlineData(1f, -3f)] // beyond the north edge
    public void HeightAt_TheEdgeStripAndBeyond_IsTheHeightOfTheNearestEdgeCell(float x, float z)
    {
        SetHeight(0, 0, 70_000);
        SetHeight(1, 0, 10_000);
        SetHeight(0, 1, 10_000);
        Publish();

        Assert.Equal(7f, _sampler.HeightAt(new WorldPoint(x, z)), Tolerance);
    }

    [Fact]
    public void HeightAt_BeyondTheFarCorner_IsTheHeightOfTheLastCell()
    {
        SetHeight(MapSide - 1, MapSide - 1, 40_000);
        Publish();

        var far = MapSide * CellSide;

        Assert.Equal(4f, _sampler.HeightAt(new WorldPoint(far + 50f, far + 50f)), Tolerance);
    }

    [Fact]
    public void HeightAt_AfterAPublicationThatChangesAChunk_IsTheNewHeight()
    {
        SetHeight(5, 7, 25_000);
        Publish();
        SetHeight(5, 7, 31_000);
        Publish();

        Assert.Equal(3.1f, _sampler.HeightAt(CentreOf(5, 7)), Tolerance);
    }

    [Fact]
    public void HeightAt_AllocatesNothing()
    {
        SetHeight(5, 7, 25_000);
        Publish();
        var point = new WorldPoint(11.3f, 15.7f);
        _ = _sampler.HeightAt(point);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var query = 0; query < 100; query++)
        {
            _ = _sampler.HeightAt(point);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void Constructor_AReplicaOfAnotherSize_Throws()
    {
        var other = new MirrorLayer<int>(Relief, Shape.ChunkCount + 1);

        Assert.Throws<ArgumentException>(() => new TerrainHeightSampler(other, Layout));
    }

    [Fact]
    public void Constructor_AMapThatIsNotWholeChunks_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new TerrainHeightSampler(_mirrorLayer, Layout with { WidthCells = MapSide + 1 }));
    }

    private static WorldPoint CentreOf(int x, int z) => new((x + 0.5f) * CellSide, (z + 0.5f) * CellSide);

    private void SetHeight(int x, int z, int units)
    {
        var chunk = Shape.ChunkOf(Shape.IndexOf(new GridCell(x, z))).Value;
        var cell = ((z % ChunkSide) * ChunkSide) + (x % ChunkSide);
        _grid.Edit(_step + 1, chunk, cell, units);
    }

    private void Publish()
    {
        _step++;
        _registry.Publish(ContextOf(_step));
        _mirror.Apply(Take(_registry.View));
    }
}
