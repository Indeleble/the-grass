using System;

namespace TheGrass.Presentation.Camera;

/// <summary>The distances of the near and far planes of the camera, in metres.</summary>
public readonly record struct ClipPlanes(double NearM, double FarM);

/// <summary>The clipping planes of a frame, so that paths, trenches and water do not flicker far away (ADR-0017 D6).</summary>
public static class CameraClipping
{
    // Technical values of depth precision, not design ones. The near plane stays far below any distance to the
    // ground, and the cap keeps the depth buffer able to tell apart surfaces a few centimetres from each other.
    public const double MaxFarToNearRatio = 100_000;
    private const double NearPerDistance = 0.01;

    public static ClipPlanes For(CameraSettings settings, double effectiveDistanceM)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var near = Math.Max(NearPerDistance * effectiveDistanceM, settings.ViewDistanceM / MaxFarToNearRatio);
        return new ClipPlanes(near, settings.ViewDistanceM);
    }
}
