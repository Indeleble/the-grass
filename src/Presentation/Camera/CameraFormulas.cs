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
    public static double MinFieldOfViewDeg(double verticalDeg, double viewAspect) => throw new NotImplementedException();

    /// <summary>F7: the smallest pitch at a distance, so that a far view shows the valley.</summary>
    public static double FarPitchFloorDeg(CameraSettings settings, double distanceM)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var reach = (distanceM - settings.PitchRefDistanceM) / (settings.PitchFarDistanceM - settings.PitchRefDistanceM);
        return settings.MinPitchDeg + ((settings.FarMinPitchDeg - settings.MinPitchDeg) * Math.Clamp(reach, 0, 1));
    }

    public static double Radians(double degrees) => degrees * Math.PI / 180;
}
