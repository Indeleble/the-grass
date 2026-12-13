using System;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>The initial values of the specification's parameter table.</summary>
internal static class CameraFixtures
{
    public static CameraSettings Initial { get; } = new()
    {
        PanSpeedFactor = 0.5,
        ZoomFactor = 1.25,
        MinDistanceM = 5,
        MaxDistanceCapM = 15_000,
        FullViewMargin = 1.05,
        FieldOfViewDeg = 50,
        RotationSpeedDegPerS = 90,
        PitchSpeedDegPerS = 60,
        MinPitchDeg = 5,
        InitialPitchDeg = 45,
        InitialDistanceM = 150,
        MinHeightAboveGroundM = 1.5,
        ViewDistanceM = 20_000,
        FarMinPitchDeg = 30,
        PitchRefDistanceM = 1000,
        PitchFarDistanceM = 6000,
        MinFlightDurationS = 0.3,
        MaxFlightDurationS = 1.0,
        SmoothingSeconds = 0.3,
        InitialYawDeg = 0,
        FlightRefDistanceM = 2000,
        OrbitSensitivityDegPerPx = 0.25,
        MinGrazingAngleDeg = 2,
        EdgeScroll = false,
        EdgeMarginPx = 8,
    };

    private const int ChunkSide = 16;
    private const int Cells = 2 * ChunkSide;

    public static TerrainHeightLayout Layout(double mapSizeM) =>
        new(Cells, Cells, ChunkSide, (float)(mapSizeM / Cells));

    /// <summary>A square map whose height in metres is given at the centre of each of its 32 × 32 cells.</summary>
    public static TerrainHeightSampler Relief(double mapSizeM, Func<double, double, double> heightM)
    {
        var cellSideM = mapSizeM / Cells;
        var layer = new LayerId(1);
        var chunks = new GridShape(Cells, Cells, ChunkSide).ChunkCount;
        var grid = new FakeGrid<int>(layer, chunks);
        var replica = new MirrorLayer<int>(layer, chunks);
        var registry = ViewFakes.Registry(grid.Publish);

        for (var z = 0; z < Cells; z++)
        {
            for (var x = 0; x < Cells; x++)
            {
                var metres = heightM((x + 0.5) * cellSideM, (z + 0.5) * cellSideM);
                var chunk = ((z / ChunkSide) * 2) + (x / ChunkSide);
                grid.Edit(1, chunk, ((z % ChunkSide) * ChunkSide) + (x % ChunkSide), (int)Math.Round(metres * 10_000));
            }
        }

        registry.Publish(ViewFakes.ContextOf(1));
        new ViewMirror(replica).Apply(ViewFakes.Take(registry.View));

        return new TerrainHeightSampler(replica, Layout(mapSizeM));
    }
}
