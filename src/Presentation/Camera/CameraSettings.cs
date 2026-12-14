namespace TheGrass.Presentation.Camera;

/// <summary>
/// The camera parameters that come from data (camara-y-controles, parameters). No property has a default: every
/// value is written by the data.
/// </summary>
public sealed record CameraSettings
{
    public required double PanSpeedFactor { get; init; }

    public required double ZoomFactor { get; init; }

    public required double MinDistanceM { get; init; }

    public required double MaxDistanceCapM { get; init; }

    public required double FullViewMargin { get; init; }

    public required double FieldOfViewDeg { get; init; }

    public required double RotationSpeedDegPerS { get; init; }

    public required double PitchSpeedDegPerS { get; init; }

    public required double MinPitchDeg { get; init; }

    public required double InitialPitchDeg { get; init; }

    public required double InitialDistanceM { get; init; }

    public required double InitialYawDeg { get; init; }

    public required double MinHeightAboveGroundM { get; init; }

    public required double ViewDistanceM { get; init; }

    public required double FarMinPitchDeg { get; init; }

    public required double PitchRefDistanceM { get; init; }

    public required double PitchFarDistanceM { get; init; }

    public required double MinFlightDurationS { get; init; }

    public required double MaxFlightDurationS { get; init; }

    /// <summary>The travel from which a flight lasts the longest.</summary>
    public required double FlightRefDistanceM { get; init; }

    public required double OrbitSensitivityDegPerPx { get; init; }

    /// <summary>Below this angle with the ground a point under the cursor does not count (rule 10).</summary>
    public required double MinGrazingAngleDeg { get; init; }

    /// <summary>Whether a new player starts with the screen edges moving the camera.</summary>
    public required bool EdgeScroll { get; init; }

    public required double EdgeMarginPx { get; init; }

    /// <summary>How long the camera takes to come back once a limit stops acting.</summary>
    public required double SmoothingSeconds { get; init; }

    /// <summary>How far below the desired pitch the view has to be clear before it comes down from a hill.</summary>
    public required double SightHysteresisDeg { get; init; }
}
