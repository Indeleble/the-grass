using System;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tests.Camera;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// The water the camera must stay above, from the published ceiling of each chunk (ADR-0017 D12).
public class WaterCeilingMirrorTests
{
    private const int ChunkSide = 16;
    private const int ChunksAcross = 4;
    private const int MapSide = ChunksAcross * ChunkSide;
    private const float CellSide = 2f;
    private const float ChunkMetres = ChunkSide * CellSide;

    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, CellSide);

    private readonly ChunkWater[] _chunks = new ChunkWater[ChunksAcross * ChunksAcross];
    private readonly PublisherRegistry _registry = new();
    private readonly WaterCeilingMirror _water = new(Layout);
    private long _step;

    public WaterCeilingMirrorTests() =>
        _registry.Register(new WaterCeilingPublisher(() => new WaterChunkSummary(0, _chunks)));

    [Fact]
    public void SurfaceHeightAt_WithoutAnyPublication_IsNull() =>
        Assert.Null(_water.SurfaceHeightAt(CentreOfChunk(1, 1)));

    [Fact]
    public void SurfaceHeightAt_AWetChunk_IsItsCeilingInMetres()
    {
        Fill(1, 1, 25_000);
        Publish();

        Assert.Equal(2.5f, _water.SurfaceHeightAt(CentreOfChunk(1, 1)));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 2)]
    [InlineData(0, 1)]
    public void SurfaceHeightAt_NextToAWetChunk_IsItsCeiling(int x, int z)
    {
        Fill(1, 1, 25_000);
        Publish();

        Assert.Equal(2.5f, _water.SurfaceHeightAt(CentreOfChunk(x, z)));
    }

    [Theory]
    [InlineData(3, 1)]
    [InlineData(1, 3)]
    [InlineData(3, 3)]
    public void SurfaceHeightAt_TwoChunksAway_IsNull(int x, int z)
    {
        Fill(1, 1, 25_000);
        Publish();

        Assert.Null(_water.SurfaceHeightAt(CentreOfChunk(x, z)));
    }

    [Fact]
    public void SurfaceHeightAt_BetweenSeveralWetChunks_IsTheHighest()
    {
        Fill(0, 0, 10_000);
        Fill(2, 2, 30_000);
        Fill(1, 0, 20_000);
        Publish();

        Assert.Equal(3f, _water.SurfaceHeightAt(CentreOfChunk(1, 1)));
    }

    [Fact]
    public void SurfaceHeightAt_OutsideTheMap_IsThatOfTheNearestChunk()
    {
        Fill(0, 3, 25_000);
        Publish();

        Assert.Equal(2.5f, _water.SurfaceHeightAt(new WorldPoint(-500f, 5_000f)));
    }

    [Fact]
    public void Apply_AChunkThatDries_StopsLimiting()
    {
        Fill(1, 1, 25_000);
        Publish();
        _chunks[IndexOf(1, 1)] = default;
        Publish();

        Assert.Null(_water.SurfaceHeightAt(CentreOfChunk(1, 1)));
    }

    // CA-13: 0.8 m of water over a flat bed at zero.
    [Fact]
    public void Camera_OverWater_StaysAboveTheSurfaceAndItsPivotIsOnIt()
    {
        Fill(1, 1, 8_000);
        Publish();
        var camera = Camera();

        camera.Resolve(Wanted(), TimeSpan.Zero);

        Assert.Equal(0.8, camera.PivotHeightM, 0.001);
        Assert.True(HeightOf(camera) >= 0.8 + CameraFixtures.Initial.MinHeightAboveGroundM - 0.001);
    }

    // CA-13b: the surface rises 1 m in 0.1 s, published step by step.
    [Fact]
    public void Camera_OverWaterThatRises_StaysAboveItInEveryFrame()
    {
        var camera = Camera();
        for (var frame = 0; frame <= 10; frame++)
        {
            var surface = 8_000 + (frame * 1_000);
            Fill(1, 1, surface);
            Publish();

            camera.Resolve(Wanted(), TimeSpan.FromMilliseconds(10));

            var clearance = HeightOf(camera) - (surface / 10_000.0);
            Assert.True(clearance >= CameraFixtures.Initial.MinHeightAboveGroundM - 0.01, $"Frame {frame}: {clearance}");
        }
    }

    private static CameraState Wanted() =>
        new(PivotX: 1.5 * ChunkMetres, PivotZ: 1.5 * ChunkMetres, YawDeg: 0, PitchDeg: 5, DistanceM: 5);

    private static double HeightOf(CameraConstraints camera) =>
        camera.PivotHeightM + (Wanted().DistanceM * Math.Sin(camera.PitchDeg * Math.PI / 180));

    private static int IndexOf(int x, int z) => (z * ChunksAcross) + x;

    private static WorldPoint CentreOfChunk(int x, int z) => new((x + 0.5f) * ChunkMetres, (z + 0.5f) * ChunkMetres);

    private CameraConstraints Camera()
    {
        var relief = new MirrorLayer<int>(new LayerId(1), ChunksAcross * ChunksAcross);
        var ground = new TerrainHeightSampler(relief, Layout);

        return new CameraConstraints(CameraFixtures.Initial, ground, _water, MapSide * CellSide);
    }

    private void Fill(int x, int z, int surfaceUnits) =>
        _chunks[IndexOf(x, z)] = new ChunkWater(1, 1, 1, new Elevation(surfaceUnits));

    private void Publish()
    {
        var context = ContextOf(++_step);
        _registry.Publish(in context);
        var publication = Take(_registry.View);
        _water.Apply(publication);
        _registry.View.Release(publication);
    }
}
