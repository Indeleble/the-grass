using TheGrass.Content;
using TheGrass.Presentation.Camera;

namespace TheGrass.Game.Valley;

/// <summary>Turns the camera parameters of data/ into the settings of the presentation: Content does not reference it.</summary>
public static class CameraDataConversion
{
    public static CameraSettings SettingsOf(CameraParameters data) => new()
    {
        PanSpeedFactor = data.PanSpeedFactor,
        ZoomFactor = data.ZoomFactor,
        MinDistanceM = data.MinDistanceM,
        MaxDistanceCapM = data.MaxDistanceCapM,
        FullViewMargin = data.FullViewMargin,
        FieldOfViewDeg = data.FieldOfViewDeg,
        RotationSpeedDegPerS = data.RotationSpeedDegPerS,
        PitchSpeedDegPerS = data.PitchSpeedDegPerS,
        MinPitchDeg = data.MinPitchDeg,
        InitialPitchDeg = data.InitialPitchDeg,
        InitialDistanceM = data.InitialDistanceM,
        InitialYawDeg = data.InitialYawDeg,
        MinHeightAboveGroundM = data.MinHeightAboveGroundM,
        ViewDistanceM = data.ViewDistanceM,
        FarMinPitchDeg = data.FarMinPitchDeg,
        PitchRefDistanceM = data.PitchRefDistanceM,
        PitchFarDistanceM = data.PitchFarDistanceM,
        MinFlightDurationS = data.MinFlightDurationS,
        MaxFlightDurationS = data.MaxFlightDurationS,
        FlightRefDistanceM = data.FlightRefDistanceM,
        OrbitSensitivityDegPerPx = data.OrbitSensitivityDegPerPx,
        MinGrazingAngleDeg = data.MinGrazingAngleDeg,
        EdgeScroll = data.EdgeScroll,
        EdgeMarginPx = data.EdgeMarginPx,
        SmoothingSeconds = data.SmoothingSeconds,
        SightHysteresisDeg = data.SightHysteresisDeg,
    };
}
