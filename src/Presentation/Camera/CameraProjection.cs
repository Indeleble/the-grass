using System;
using System.Numerics;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>The world view: its vertical field of view and its size in logical pixels.</summary>
public readonly record struct CameraViewport(double FieldOfViewDeg, int WidthPx, int HeightPx);

/// <summary>A half line from the camera, with a unit direction.</summary>
public readonly record struct CameraRay(Vector3 Origin, Vector3 Direction);

/// <summary>
/// The effective camera of one frame (camara-y-controles, rule 10): where it stands and how a point of the world and a
/// pixel of the view relate. World axes are those of <see cref="CameraState"/>, with the height on +Y; pixels start at
/// the top left corner. It is a value, so building one per frame allocates nothing.
/// </summary>
public readonly struct CameraProjection
{
    // The four corners of the view: top left, top right, bottom left, bottom right.
    private const int CornerCount = 4;

    private readonly Vector3 _forward;
    private readonly Vector3 _right;
    private readonly Vector3 _up;
    private readonly float _tanHalfVertical;
    private readonly float _aspect;
    private readonly Vector2 _viewPx;
    private readonly float _groundHeight;
    private readonly float _farM;

    public CameraProjection(CameraState effective, double pivotHeightM, CameraViewport viewport, ClipPlanes planes)
    {
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(effective.YawDeg));
        var (sinPitch, cosPitch) = Math.SinCos(CameraFormulas.Radians(effective.PitchDeg));
        var ahead = new Vector3((float)sinYaw, 0, (float)-cosYaw);

        _forward = (ahead * (float)cosPitch) - (Vector3.UnitY * (float)sinPitch);
        // The up of the view leans ahead, so it stays defined when looking straight down.
        _up = (ahead * (float)sinPitch) + (Vector3.UnitY * (float)cosPitch);
        _right = Vector3.Cross(_forward, _up);

        _groundHeight = (float)pivotHeightM;
        _farM = (float)planes.FarM;
        var pivot = new Vector3((float)effective.PivotX, (float)pivotHeightM, (float)effective.PivotZ);
        Position = pivot - (_forward * (float)effective.DistanceM);

        var fieldOfView = CameraFormulas.Radians(viewport.FieldOfViewDeg);
        _tanHalfVertical = (float)Math.Tan(fieldOfView / 2);
        _viewPx = new Vector2(viewport.WidthPx, viewport.HeightPx);
        _aspect = _viewPx.X / _viewPx.Y;

        View = Matrix4x4.CreateLookAt(Position, Position + _forward, _up);
        Projection = Matrix4x4.CreatePerspectiveFieldOfView(
            (float)fieldOfView, _aspect, (float)planes.NearM, (float)planes.FarM);
    }

    public Vector3 Position { get; }

    /// <summary>World to camera, for row vectors (System.Numerics), with the camera looking along -Z.</summary>
    public Matrix4x4 View { get; }

    /// <summary>Camera to clip space, for row vectors.</summary>
    public Matrix4x4 Projection { get; }

    /// <summary>F3: the width a pixel covers at a depth, across the line of sight.</summary>
    public static double MetresPerPixel(double depthM, double fieldOfViewDeg, int viewHeightPx) =>
        2 * depthM * Math.Tan(CameraFormulas.Radians(fieldOfViewDeg) / 2) / viewHeightPx;

    /// <summary>The distance to a point along the direction of the view; negative behind the camera.</summary>
    public double DepthOf(Vector3 point) => Vector3.Dot(point - Position, _forward);

    /// <returns>The pixel of a point, which may fall outside the view; null if it is not in front of the camera.</returns>
    public Vector2? Project(Vector3 point)
    {
        // Relative to the camera instead of through the matrices: it keeps the precision far from the origin.
        var depth = (float)DepthOf(point);
        if (depth <= 0)
        {
            return null;
        }

        var offset = point - Position;
        var normalised = new Vector2(
            Vector3.Dot(offset, _right) / (depth * _tanHalfVertical * _aspect),
            -Vector3.Dot(offset, _up) / (depth * _tanHalfVertical));
        return (normalised + Vector2.One) / 2 * _viewPx;
    }

    /// <summary>
    /// The box of ground the view covers, in metres, cut to the map: the corners of the view cast on the plane of the
    /// pivot. A corner that looks at the horizon, or beyond the far plane, counts at the far plane.
    /// </summary>
    public (WorldPoint Min, WorldPoint Max) VisibleGround(double mapSizeM)
    {
        var (minX, minZ, maxX, maxZ) = (float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
        for (var corner = 0; corner < CornerCount; corner++)
        {
            var ray = RayThrough(new Vector2(corner % 2 * _viewPx.X, corner / 2 * _viewPx.Y));
            var reach = ray.Direction.Y < 0 ? Math.Min((_groundHeight - ray.Origin.Y) / ray.Direction.Y, _farM) : _farM;
            var point = ray.Origin + (ray.Direction * reach);
            (minX, minZ) = (Math.Min(minX, point.X), Math.Min(minZ, point.Z));
            (maxX, maxZ) = (Math.Max(maxX, point.X), Math.Max(maxZ, point.Z));
        }

        var side = (float)mapSizeM;
        return (
            new WorldPoint(Math.Clamp(minX, 0, side), Math.Clamp(minZ, 0, side)),
            new WorldPoint(Math.Clamp(maxX, 0, side), Math.Clamp(maxZ, 0, side)));
    }

    public CameraRay RayThrough(Vector2 pixel)
    {
        var normalised = (pixel / _viewPx * 2) - Vector2.One;
        var direction = _forward
            + (_right * (normalised.X * _tanHalfVertical * _aspect))
            - (_up * (normalised.Y * _tanHalfVertical));
        return new CameraRay(Position, Vector3.Normalize(direction));
    }
}
