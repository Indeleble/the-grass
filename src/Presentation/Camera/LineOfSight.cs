using System;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>What covers the world from above: a roof or a tall plant, which a field of heights cannot say.</summary>
public interface IViewCeiling
{
    /// <returns>The height in metres of the underside of what covers the point, or null with the sky open.</returns>
    double? UndersideHeightAt(WorldPoint point);
}

/// <summary>
/// What the camera stands over and looks across: the ground or the water above it, and whether it gets between the
/// camera and the pivot (rule 5). It allocates nothing.
/// </summary>
internal sealed class LineOfSight(TerrainHeightSampler ground, IWaterSurfaceView water)
{
    // Technical values, not design ones: half a terrain cell of 2 m, and the noise of the arithmetic.
    private const double SampleSpacingM = 1;
    private const double RoundingM = 1e-6;

    public double LevelAt(double x, double z)
    {
        var point = new WorldPoint((float)x, (float)z);
        double level = ground.HeightAt(point);

        return water.SurfaceHeightAt(point) is { } surface ? Math.Max(level, surface) : level;
    }

    /// <summary>
    /// The smallest pitch, from a given one, at which nothing between them cuts the line from the ground at the pivot
    /// to the camera.
    /// </summary>
    /// <param name="view">Its pivot, yaw and distance; the pitch is not read.</param>
    /// <param name="pivotHeightM">The height the camera turns around, that may lag behind the ground.</param>
    public double ClearPitchDeg(CameraState view, double pivotHeightM, double fromDeg)
    {
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(view.YawDeg));
        var seenM = LevelAt(view.PivotX, view.PivotZ);
        var from = CameraFormulas.Radians(fromDeg);
        var pitch = from;

        // A higher camera reaches less far, so one walk away from the pivot finds the answer.
        for (var along = SampleSpacingM; along < view.DistanceM * Math.Cos(pitch); along += SampleSpacingM)
        {
            var level = LevelAt(view.PivotX - (sinYaw * along), view.PivotZ + (cosYaw * along));
            var slope = Math.Atan2(level - seenM - RoundingM, along);
            var lag = Math.Clamp((seenM - pivotHeightM) * Math.Cos(slope) / view.DistanceM, -1, 1);

            // Past the pitch that puts the camera right over the sample, the sample is behind it.
            var needed = Math.Min(slope + Math.Asin(lag), Math.Acos(along / view.DistanceM));
            pitch = Math.Max(pitch, needed);
        }

        // Unchanged when nothing cuts, so that the trip through radians never reads as a limit.
        return pitch > from ? pitch * 180 / Math.PI : fromDeg;
    }
}
