using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>
/// The camera parameters as the data says them. The presentation converts them to its own settings, because
/// Content does not reference it; its start-up validator checks the rules between them.
/// </summary>
public sealed record CameraParameters(
    double PanSpeedFactor,
    double ZoomFactor,
    double MinDistanceM,
    double MaxDistanceCapM,
    double FullViewMargin,
    double FieldOfViewDeg,
    double RotationSpeedDegPerS,
    double PitchSpeedDegPerS,
    double MinPitchDeg,
    double InitialPitchDeg,
    double InitialDistanceM,
    double InitialYawDeg,
    double MinHeightAboveGroundM,
    double ViewDistanceM,
    double FarMinPitchDeg,
    double PitchRefDistanceM,
    double PitchFarDistanceM,
    double MinFlightDurationS,
    double MaxFlightDurationS,
    double FlightRefDistanceM,
    double OrbitSensitivityDegPerPx,
    double MinGrazingAngleDeg,
    bool EdgeScroll,
    double EdgeMarginPx,
    double SmoothingSeconds,
    double SightHysteresisDeg);

/// <summary>How the camera parameters are loaded from data/.</summary>
public static class CameraBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "camera";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/camera/camera.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    private static CameraParameters Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        var values = entry.Value;
        return new CameraParameters(
            Number(values, "pan_speed_factor"),
            Number(values, "zoom_factor"),
            Number(values, "min_distance_m"),
            Number(values, "max_distance_cap_m"),
            Number(values, "full_view_margin"),
            Number(values, "field_of_view_deg"),
            Number(values, "rotation_speed_deg_per_s"),
            Number(values, "pitch_speed_deg_per_s"),
            Number(values, "min_pitch_deg"),
            Number(values, "initial_pitch_deg"),
            Number(values, "initial_distance_m"),
            Number(values, "initial_yaw_deg"),
            Number(values, "min_height_above_ground_m"),
            Number(values, "view_distance_m"),
            Number(values, "far_min_pitch_deg"),
            Number(values, "pitch_ref_distance_m"),
            Number(values, "pitch_far_distance_m"),
            Number(values, "min_flight_duration_s"),
            Number(values, "max_flight_duration_s"),
            Number(values, "flight_ref_distance_m"),
            Number(values, "orbit_sensitivity_deg_per_px"),
            Number(values, "min_grazing_angle_deg"),
            values["edge_scroll"]!.GetValue<bool>(),
            Number(values, "edge_margin_px"),
            Number(values, "smoothing_s"),
            Number(values, "sight_hysteresis_deg"));
    }

    // Read as decimal so that '0.1' is exactly that text and not a nearby binary value, then widened.
    private static double Number(JsonObject values, string name) => (double)values[name]!.GetValue<decimal>();
}
