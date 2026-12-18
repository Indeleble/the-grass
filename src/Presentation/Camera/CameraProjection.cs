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
    private readonly Vector3 _forward;
    private readonly Vector3 _right;
    private readonly Vector3 _up;
    private readonly float _tanHalfVertical;
    private readonly float _aspect;
    private readonly Vector2 _viewPx;

    public CameraProjection(CameraState effective, double pivotHeightM, CameraViewport viewport, ClipPlanes planes)
    {
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(effective.YawDeg));
        var (sinPitch, cosPitch) = Math.SinCos(CameraFormulas.Radians(effective.PitchDeg));
        var ahead = new Vector3((float)sinYaw, 0, (float)-cosYaw);

        _forward = (ahead * (float)cosPitch) - (Vector3.UnitY * (float)sinPitch);
        // The up of the view leans ahead, so it stays defined when looking straight down.
        _up = (ahead * (float)sinPitch) + (Vector3.UnitY * (float)cosPitch);
        _right = Vector3.Cross(_forward, _up);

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

    /// <summary>The box of ground the view covers; stub until story 032 gives it.</summary>
    public (WorldPoint Min, WorldPoint Max) VisibleGround(double mapSizeM) =>
        (new WorldPoint(Position.X, Position.Z), new WorldPoint(Position.X, Position.Z));

    public CameraRay RayThrough(Vector2 pixel)
    {
        var normalised = (pixel / _viewPx * 2) - Vector2.One;
        var direction = _forward
            + (_right * (normalised.X * _tanHalfVertical * _aspect))
            - (_up * (normalised.Y * _tanHalfVertical));
        return new CameraRay(Position, Vector3.Normalize(direction));
    }
}
