using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Camera;

/// <summary>One defect of the camera data; the parameter is the key of data it is about.</summary>
public sealed record CameraSettingsError(string Parameter, string Message);

/// <summary>Rejects camera data that contradicts itself (camara-y-controles, start-up validation).</summary>
public static class CameraSettingsValidator
{
    private const string MinHeight = "min_height_above_ground_m";
    private const string InitialPitch = "initial_pitch_deg";
    private const string InitialDistance = "initial_distance_m";

    // The ends of the safe ranges that give the smallest F4: they bound what data may say, they are not values.
    private const double NarrowestMargin = 1;
    private const double WidestFieldOfViewDeg = 90;

    // With it, F5 never asks for more than 30 degrees at the closest distance.
    private const double MaxHeightOfMinDistance = 0.5;

    public static IReadOnlyList<CameraSettingsError> Validate(CameraSettings settings, double mapSizeM)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var errors = new List<CameraSettingsError>();
        CheckHeights(settings, errors);
        CheckOrder(settings, errors);
        CheckInitialDistance(settings, mapSizeM, errors);
        CheckFarPitch(settings, errors);
        return errors;
    }

    private static void CheckHeights(CameraSettings settings, List<CameraSettingsError> errors)
    {
        if (settings.MinHeightAboveGroundM > MaxHeightOfMinDistance * settings.MinDistanceM)
        {
            Add(errors, MinHeight, "must be at most half of min_distance_m");
        }

        var startHeight = settings.InitialDistanceM * Math.Sin(CameraFormulas.Radians(settings.InitialPitchDeg));
        if (startHeight < settings.MinHeightAboveGroundM)
        {
            Add(errors, InitialDistance, $"with {InitialPitch} starts the camera below {MinHeight}");
        }
    }

    private static void CheckOrder(CameraSettings settings, List<CameraSettingsError> errors)
    {
        if (settings.MinPitchDeg > settings.InitialPitchDeg)
        {
            Add(errors, InitialPitch, "must be at least min_pitch_deg");
        }

        if (settings.MinPitchDeg > settings.FarMinPitchDeg)
        {
            Add(errors, "far_min_pitch_deg", "must be at least min_pitch_deg");
        }

        if (settings.MinFlightDurationS > settings.MaxFlightDurationS)
        {
            Add(errors, "min_flight_duration_s", "must be at most max_flight_duration_s");
        }

        if (settings.ViewDistanceM < settings.MaxDistanceCapM)
        {
            Add(errors, "view_distance_m", "must be at least max_distance_cap_m");
        }
    }

    private static void CheckInitialDistance(CameraSettings settings, double mapSizeM, List<CameraSettingsError> errors)
    {
        var smallestMax = CameraFormulas.MaxDistanceM(mapSizeM, NarrowestMargin, WidestFieldOfViewDeg, settings.MaxDistanceCapM);
        if (settings.InitialDistanceM < settings.MinDistanceM || settings.InitialDistanceM > smallestMax)
        {
            Add(errors, InitialDistance, "must be between min_distance_m and the smallest maximum distance of the map");
        }
    }

    // F7 means nothing when its two distances are not in order.
    private static void CheckFarPitch(CameraSettings settings, List<CameraSettingsError> errors)
    {
        if (settings.PitchRefDistanceM >= settings.PitchFarDistanceM)
        {
            Add(errors, "pitch_ref_distance_m", "must be less than pitch_far_distance_m");
        }
        else if (settings.InitialPitchDeg < CameraFormulas.FarPitchFloorDeg(settings, settings.InitialDistanceM))
        {
            Add(errors, InitialPitch, "is below the smallest pitch of the initial distance");
        }
    }

    private static void Add(List<CameraSettingsError> errors, string parameter, string defect) =>
        errors.Add(new(parameter, $"{parameter} {defect}"));
}
