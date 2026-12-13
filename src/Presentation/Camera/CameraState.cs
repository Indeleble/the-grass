using System;

namespace TheGrass.Presentation.Camera;

/// <summary>
/// The four values of the camera (rule 1). The pivot is in metres from the corner (0, 0) of the map, with north at
/// -Z; the yaw grows clockwise seen from above, from 0 with north up.
/// </summary>
public readonly record struct CameraState(double PivotX, double PivotZ, double DistanceM, double YawDeg, double PitchDeg);

/// <summary>The moves held by the keyboard; two keys of the same move set one flag, so they never add.</summary>
[Flags]
public enum CameraMoves
{
    None = 0,
    Forward = 1,
    Back = 2,
    Left = 4,
    Right = 8,
    RotateLeft = 16,
    RotateRight = 32,
    TiltUp = 64,
    TiltDown = 128,
}
