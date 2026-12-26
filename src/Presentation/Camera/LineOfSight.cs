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
internal sealed class LineOfSight(TerrainHeightSampler ground, IWaterSurfaceView water, TerrainHeightLayout layout)
{
    // A technical value, not a design one: the noise of the arithmetic.
    private const double RoundingM = 1e-6;

    // Half a terrain cell: no patch of the ground is stepped over.
    private readonly double _sampleSpacingM = layout.CellSideMetres / 2.0;
    private readonly double _widthM = layout.WidthCells * (double)layout.CellSideMetres;
    private readonly double _depthM = layout.HeightCells * (double)layout.CellSideMetres;

    public double LevelAt(double x, double z)
    {
        var point = new WorldPoint((float)x, (float)z);
        double level = ground.HeightAt(point);

        return water.CeilingAt(point) is { } surface ? Math.Max(level, surface) : level;
    }

    /// <summary>
    /// The smallest pitch, from a given one, at which nothing between them cuts the line from the ground at the pivot
    /// to the camera. Beyond the edge of the map there is no ground to look across.
    /// </summary>
    /// <param name="view">Its pivot, yaw and distance; the pitch is not read.</param>
    /// <param name="pivotHeightM">The height the camera turns around, that may lag behind the ground.</param>
    public double ClearPitchDeg(CameraState view, double pivotHeightM, double fromDeg)
    {
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(view.YawDeg));
        var seenM = LevelAt(view.PivotX, view.PivotZ);
        var from = CameraFormulas.Radians(fromDeg);
        var pitch = from;

        var toEdgeM = DistanceToEdgeM(view, -sinYaw, cosYaw);

        // A higher camera reaches less far, so one walk away from the pivot finds the answer.
        for (var along = _sampleSpacingM;
            along < view.DistanceM * Math.Cos(pitch) && along <= toEdgeM;
            along += _sampleSpacingM)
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

    // How far from the pivot the walk leaves the map. The sides are widened by the noise, or a walk along one of them
    // would leave it at once: the sine of a half turn is not quite zero.
    private double DistanceToEdgeM(CameraState view, double directionX, double directionZ)
    {
        var (from, to) = (0.0, double.PositiveInfinity);
        TerrainPicker.ClipToSide(view.PivotX + RoundingM, directionX, _widthM + (2 * RoundingM), ref from, ref to);
        TerrainPicker.ClipToSide(view.PivotZ + RoundingM, directionZ, _depthM + (2 * RoundingM), ref from, ref to);

        return to;
    }
}
