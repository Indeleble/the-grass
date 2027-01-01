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
    // A technical value, not a design one: the noise of the arithmetic.
    private const double RoundingM = 1e-6;

    // Technical too: heights are read at single precision, so over a few microns one step of it reads as a cliff. A
    // centimetre keeps that error to a few per cent, and no crest fits in it.
    private const double MinAlongM = 0.01;

    private readonly double _cellSideM = ground.Layout.CellSideMetres;
    private readonly double _widthM = ground.Layout.WidthCells * (double)ground.Layout.CellSideMetres;
    private readonly double _depthM = ground.Layout.HeightCells * (double)ground.Layout.CellSideMetres;

    public double LevelAt(double x, double z)
    {
        var point = new WorldPoint((float)x, (float)z);
        double level = ground.HeightAt(point);

        return water.CeilingAt(point) is { } surface ? Math.Max(level, surface) : level;
    }

    /// <summary>
    /// The smallest pitch, from a given one, at which nothing between them cuts the line from the ground at the pivot
    /// to the camera. Beyond the edge of the map the ground goes on at the height of the edge cell.
    /// </summary>
    /// <param name="view">Its pivot, yaw and distance; the pitch is not read.</param>
    /// <param name="pivotHeightM">The height the camera turns around, that may lag behind the ground.</param>
    public double ClearPitchDeg(CameraState view, double pivotHeightM, double fromDeg)
    {
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(view.YawDeg));
        var seenM = LevelAt(view.PivotX, view.PivotZ);
        var from = CameraFormulas.Radians(fromDeg);
        var pitch = from;
        var lagM = seenM - pivotHeightM;
        var line = new SightLine(view.DistanceM, lagM, from);

        var toStillM = DistanceToStillGroundM(view, -sinYaw, cosYaw);
        var samples = new Samples(view, -sinYaw, cosYaw, _cellSideM);

        // A higher camera reaches less far, so one walk away from the pivot finds the answer.
        for (var along = samples.Next(); along < line.BackM && along <= toStillM; along = samples.Next())
        {
            var riseM = LevelAt(view.PivotX - (sinYaw * along), view.PivotZ + (cosYaw * along)) - seenM - RoundingM;

            // Nearly every sample passes under the line: it is told without trigonometry, that costs more than the rest.
            if (line.ClearsOver(along, riseM))
            {
                continue;
            }

            var needed = PitchOverRad(along, riseM, view.DistanceM, lagM);
            if (needed > pitch)
            {
                pitch = needed;
                line = new SightLine(view.DistanceM, lagM, pitch);
            }
        }

        // Unchanged when nothing cuts, so that the trip through radians never reads as a limit.
        return pitch > from ? pitch * 180 / Math.PI : fromDeg;
    }

    // The pitch, in radians, at which the line to the camera passes over one point.
    private static double PitchOverRad(double alongM, double riseM, double distanceM, double lagM)
    {
        var slope = Math.Atan2(riseM, alongM);
        var lag = Math.Clamp(lagM * Math.Cos(slope) / distanceM, -1, 1);

        // Past the pitch that puts the camera right over the point, the point is behind it.
        return Math.Min(slope + Math.Asin(lag), Math.Acos(alongM / distanceM));
    }

    // How far from the pivot the ground under the walk stops changing: once it has left the map along both axes. Past
    // the first one it still changes, since the skirt follows the edge cells.
    private double DistanceToStillGroundM(CameraState view, double directionX, double directionZ) => Math.Max(
        DistanceToSideM(view.PivotX, directionX, _widthM), DistanceToSideM(view.PivotZ, directionZ, _depthM));

    // An axis the walk barely moves along never changes the ground: the sine of a half turn is not quite zero.
    private static double DistanceToSideM(double origin, double direction, double sideM) =>
        Math.Abs(direction) <= RoundingM ? 0 : ((direction > 0 ? sideM : 0) - origin) / direction;

    // The line from the ground seen at the pivot to the camera at one pitch.
    private readonly struct SightLine
    {
        private readonly double _riseM;
        private readonly bool _bounds;

        public SightLine(double distanceM, double lagM, double pitch)
        {
            var (sin, cos) = Math.SinCos(pitch);
            BackM = distanceM * cos;
            _riseM = (distanceM * sin) - lagM;

            // With the ground at the pivot further from its height than the camera is, pitch and slope part ways.
            _bounds = Math.Abs(lagM) < distanceM;
        }

        /// <summary>How far behind the pivot, in plan, the camera stands.</summary>
        public double BackM { get; }

        /// <returns>Whether a point that far back and that high over the ground seen stays under the line.</returns>
        public bool ClearsOver(double alongM, double riseM) => _bounds && riseM * BackM <= alongM * _riseM;
    }

    // The distances from the pivot to look at, in order: every half cell, and every line through the cell centres,
    // where the ground bends and a crest can stand.
    private struct Samples
    {
        private readonly double _spacingM;
        private readonly double _stepXM;
        private readonly double _stepZM;
        private double _halfCellM;
        private double _lineXM;
        private double _lineZM;

        public Samples(CameraState view, double directionX, double directionZ, double cellSideM)
        {
            _spacingM = cellSideM / 2;
            _halfCellM = _spacingM;
            _lineXM = TerrainPicker.NextLine(view.PivotX, directionX, MinAlongM, cellSideM, out _stepXM);
            _lineZM = TerrainPicker.NextLine(view.PivotZ, directionZ, MinAlongM, cellSideM, out _stepZM);
        }

        public double Next()
        {
            var next = Math.Min(_halfCellM, Math.Min(_lineXM, _lineZM));
            _halfCellM += _halfCellM <= next ? _spacingM : 0;
            _lineXM += _lineXM <= next ? _stepXM : 0;
            _lineZM += _lineZM <= next ? _stepZM : 0;

            return next;
        }
    }
}
