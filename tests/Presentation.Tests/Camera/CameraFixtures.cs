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
        SightHysteresisDeg = 2,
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
    public static TerrainHeightSampler Relief(double mapSizeM, Func<double, double, double> heightM) =>
        new EditableRelief(mapSizeM, heightM).Sampler;

    /// <summary>A relief that can be terraformed afterwards, through publications as the game does it.</summary>
    public sealed class EditableRelief
    {
        private readonly double _cellSideM;
        private readonly FakeGrid<int> _grid;
        private readonly PublisherRegistry _registry;
        private readonly ViewMirror _mirror;
        private long _step;

        public EditableRelief(double mapSizeM, Func<double, double, double> heightM)
        {
            _cellSideM = mapSizeM / Cells;
            var layer = new LayerId(1);
            var chunks = new GridShape(Cells, Cells, ChunkSide).ChunkCount;
            _grid = new FakeGrid<int>(layer, chunks);
            var replica = new MirrorLayer<int>(layer, chunks);
            _registry = ViewFakes.Registry(_grid.Publish);
            _mirror = new ViewMirror(replica);
            Set(heightM);
            Sampler = new TerrainHeightSampler(replica, Layout(mapSizeM));
        }

        public TerrainHeightSampler Sampler { get; }

        public void Set(Func<double, double, double> heightM)
        {
            _step++;
            for (var z = 0; z < Cells; z++)
            {
                for (var x = 0; x < Cells; x++)
                {
                    var metres = heightM((x + 0.5) * _cellSideM, (z + 0.5) * _cellSideM);
                    var chunk = ((z / ChunkSide) * 2) + (x / ChunkSide);
                    _grid.Edit(_step, chunk, ((z % ChunkSide) * ChunkSide) + (x % ChunkSide), (int)Math.Round(metres * 10_000));
                }
            }

            _registry.Publish(ViewFakes.ContextOf(_step));
            var publication = ViewFakes.Take(_registry.View);
            _mirror.Apply(publication);
            _registry.View.Release(publication);
        }
    }
}
