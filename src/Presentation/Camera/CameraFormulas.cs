using System;

namespace TheGrass.Presentation.Camera;

/// <summary>The formulas of camara-y-controles. They are geometry: every design value comes in as an argument.</summary>
public static class CameraFormulas
{
    /// <summary>F4: the farthest distance, that shows the whole map from above unless the cap comes first.</summary>
    public static double MaxDistanceM(double mapSizeM, double fullViewMargin, double minFieldOfViewDeg, double capM)
    {
        var wholeMap = fullViewMargin * mapSizeM * Math.Sqrt(2) / (2 * Math.Tan(Radians(minFieldOfViewDeg) / 2));
        return Math.Min(capM, wholeMap);
    }

    /// <summary>The narrowest of the vertical and horizontal fields of view of a window.</summary>
    public static double MinFieldOfViewDeg(double verticalDeg, double viewAspect)
    {
        var horizontalDeg = 2 * Degrees(Math.Atan(Math.Tan(Radians(verticalDeg) / 2) * viewAspect));
        return Math.Min(verticalDeg, horizontalDeg);
    }

    /// <summary>F2 before its limits: positive steps come closer, and they may be fractions.</summary>
    public static double ZoomedDistanceM(double distanceM, double zoomFactor, double steps) =>
        distanceM * Math.Pow(zoomFactor, -steps);

    /// <summary>F5: the smallest pitch that keeps the camera at its height over flat ground.</summary>
    public static double MinPitchOnFlatDeg(double minPitchDeg, double minHeightM, double distanceM) =>
        Math.Max(minPitchDeg, Degrees(Math.Asin(Math.Min(1, minHeightM / distanceM))));

    /// <summary>F7: the smallest pitch at a distance, so that a far view shows the valley.</summary>
    public static double FarPitchFloorDeg(CameraSettings settings, double distanceM)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var reach = (distanceM - settings.PitchRefDistanceM) / (settings.PitchFarDistanceM - settings.PitchRefDistanceM);
        return settings.MinPitchDeg + ((settings.FarMinPitchDeg - settings.MinPitchDeg) * Math.Clamp(reach, 0, 1));
    }

    /// <summary>F6: a flight lasts longer the farther it goes, up to a reference travel.</summary>
    public static double FlightDurationS(CameraSettings settings, double travelM)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var reach = Math.Min(1, travelM / settings.FlightRefDistanceM);
        return settings.MinFlightDurationS + ((settings.MaxFlightDurationS - settings.MinFlightDurationS) * reach);
    }

    public static double Radians(double degrees) => degrees * Math.PI / 180;

    private static double Degrees(double radians) => radians * 180 / Math.PI;
}
