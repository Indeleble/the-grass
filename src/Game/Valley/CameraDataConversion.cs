using TheGrass.Content;
using TheGrass.Presentation.Camera;

namespace TheGrass.Game.Valley;

/// <summary>Turns the camera parameters of data/ into the settings of the presentation: Content does not reference it.</summary>
public static class CameraDataConversion
{
    public static CameraSettings SettingsOf(CameraParameters data) => new()
    {
        PanSpeedFactor = 0,
        ZoomFactor = 0,
        MinDistanceM = 0,
        MaxDistanceCapM = 0,
        FullViewMargin = 0,
        FieldOfViewDeg = 0,
        RotationSpeedDegPerS = 0,
        PitchSpeedDegPerS = 0,
        MinPitchDeg = 0,
        InitialPitchDeg = 0,
        InitialDistanceM = 0,
        InitialYawDeg = 0,
        MinHeightAboveGroundM = 0,
        ViewDistanceM = 0,
        FarMinPitchDeg = 0,
        PitchRefDistanceM = 0,
        PitchFarDistanceM = 0,
        MinFlightDurationS = 0,
        MaxFlightDurationS = 0,
        FlightRefDistanceM = 0,
        OrbitSensitivityDegPerPx = 0,
        MinGrazingAngleDeg = 0,
        EdgeScroll = false,
        EdgeMarginPx = 0,
        SmoothingSeconds = 0,
        SightHysteresisDeg = 0,
    };
}
