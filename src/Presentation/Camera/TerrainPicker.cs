using System;
using System.Numerics;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>
/// The ground under a ray of the view (camara-y-controles, rule 10), worked out over the replica of the relief and not
/// with the collisions of the engine (ADR-0017 D4). It walks the ray in plan from one patch of the bilinear ground to the
/// next, so the first cut is never skipped, and it allocates nothing.
/// </summary>
public sealed class TerrainPicker
{
    // A technical value: how far to each side of the hit the slope is read, as a part of a cell.
    private const double SlopeStepCells = 0.05;

    private readonly TerrainHeightSampler _ground;
    private readonly double _cellSideM;
    private readonly double _widthM;
    private readonly double _depthM;
    private readonly double _minGrazingSine;

    public TerrainPicker(TerrainHeightSampler ground, TerrainHeightLayout layout, double minGrazingAngleDeg)
    {
        ArgumentNullException.ThrowIfNull(ground);

        _ground = ground;
        _cellSideM = layout.CellSideMetres;
        _widthM = layout.WidthCells * _cellSideM;
        _depthM = layout.HeightCells * _cellSideM;
        _minGrazingSine = Math.Sin(CameraFormulas.Radians(minGrazingAngleDeg));
    }

    /// <summary>A picker of the first cut whatever its angle, for what needs a distance and not a point to click on.</summary>
    public TerrainPicker(TerrainHeightSampler ground)
        : this(ground, ground.Layout, minGrazingAngleDeg: 0)
    {
    }

    /// <param name="reachM">How far along the ray the ground is looked for.</param>
    /// <returns>
    /// The first point where the ray meets the ground; null for "outside the map": the sky, beyond the map or the reach,
    /// or a ray that grazes the ground.
    /// </returns>
    public Vector3? PointUnder(CameraRay ray, double reachM)
    {
        var (from, to) = (0.0, reachM);
        ClipToSide(ray.Origin.X, ray.Direction.X, _widthM, ref from, ref to);
        ClipToSide(ray.Origin.Z, ray.Direction.Z, _depthM, ref from, ref to);

        // Under the ground where it enters the map: what it met, it met outside.
        if (from > to || Clearance(ray, from) < 0)
        {
            return null;
        }

        return FirstCut(ray, from, to) is { } distance ? Accepted(ray, distance) : null;
    }

    // Keeps the part of the ray between the two edges of the map along one axis.
    private static void ClipToSide(double origin, double direction, double sideM, ref double from, ref double to)
    {
        if (direction == 0)
        {
            if (origin < 0 || origin > sideM)
            {
                to = double.NegativeInfinity;
            }

            return;
        }

        var (first, second) = (-origin / direction, (sideM - origin) / direction);
        from = Math.Max(from, Math.Min(first, second));
        to = Math.Min(to, Math.Max(first, second));
    }

    private double? FirstCut(CameraRay ray, double from, double to)
    {
        var nextX = NextLine(ray.Origin.X, ray.Direction.X, from, _cellSideM, out var stepX);
        var nextZ = NextLine(ray.Origin.Z, ray.Direction.Z, from, _cellSideM, out var stepZ);
        var start = from;
        var atStart = Clearance(ray, start);

        while (true)
        {
            var end = Math.Min(Math.Min(nextX, nextZ), to);
            var atEnd = Clearance(ray, end);
            var part = FirstRoot(atStart, Clearance(ray, (start + end) / 2), atEnd);
            if (part <= 1)
            {
                return start + ((end - start) * part);
            }

            if (end >= to)
            {
                return null;
            }

            nextX += nextX <= end ? stepX : 0;
            nextZ += nextZ <= end ? stepZ : 0;
            (start, atStart) = (end, atEnd);
        }
    }

    // The ground bends at the lines through the cell centres: the distance to the next one ahead, and between two.
    internal static double NextLine(double origin, double direction, double from, double cellSideM, out double step)
    {
        if (direction == 0)
        {
            step = double.PositiveInfinity;
            return double.PositiveInfinity;
        }

        step = cellSideM / Math.Abs(direction);
        var position = ((origin + (direction * from)) / cellSideM) - 0.5;
        var line = direction > 0 ? Math.Floor(position) + 1 : Math.Ceiling(position) - 1;

        return from + ((line - position) * cellSideM / direction);
    }

    // Along a straight line a bilinear patch is a parabola, so three samples give it exactly. The result is the first
    // part of the stretch, from 0 to 1, where the ray is no longer above the ground; over 1 if there is none.
    private static double FirstRoot(double atStart, double atMiddle, double atEnd)
    {
        if (atStart <= 0)
        {
            return 0;
        }

        var a = 2 * (atEnd + atStart - (2 * atMiddle));
        var b = (4 * atMiddle) - atEnd - (3 * atStart);
        var discriminant = (b * b) - (4 * a * atStart);
        if (discriminant < 0)
        {
            return double.PositiveInfinity;
        }

        // The stable form of the quadratic formula: it holds when the stretch is nearly straight (a close to zero).
        var q = -0.5 * (b + Math.CopySign(Math.Sqrt(discriminant), b));
        var first = q / a;
        var second = atStart / q;

        return Math.Min(Ahead(first), Ahead(second));
    }

    private static double Ahead(double root) => root >= 0 ? root : double.PositiveInfinity;

    private double Clearance(CameraRay ray, double distance) =>
        ray.Origin.Y + (ray.Direction.Y * distance) - HeightAt(
            ray.Origin.X + (ray.Direction.X * distance), ray.Origin.Z + (ray.Direction.Z * distance));

    private double HeightAt(double x, double z) => _ground.HeightAt(new WorldPoint((float)x, (float)z));

    private Vector3? Accepted(CameraRay ray, double distance)
    {
        var x = ray.Origin.X + (ray.Direction.X * distance);
        var z = ray.Origin.Z + (ray.Direction.Z * distance);
        var step = SlopeStepCells * _cellSideM;
        var slopeX = (HeightAt(x + step, z) - HeightAt(x - step, z)) / (2 * step);
        var slopeZ = (HeightAt(x, z + step) - HeightAt(x, z - step)) / (2 * step);

        // The sine of the angle between the ray and the ground: against the normal (-slopeX, 1, -slopeZ).
        var into = (ray.Direction.X * slopeX) + (ray.Direction.Z * slopeZ) - ray.Direction.Y;
        var sine = into / Math.Sqrt((slopeX * slopeX) + (slopeZ * slopeZ) + 1);

        return sine < _minGrazingSine ? null : new Vector3((float)x, (float)HeightAt(x, z), (float)z);
    }
}
