using TheGrass.Presentation.Camera;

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
    };
}
