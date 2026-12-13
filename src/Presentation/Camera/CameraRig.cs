using System;

namespace TheGrass.Presentation.Camera;

/// <summary>Moves the camera with the keyboard and the zoom steps, in real time (rules 2 to 5 and 9).</summary>
public sealed class CameraRig
{
    public CameraRig(CameraSettings settings, double mapSizeM, double viewAspect, CameraState initial) =>
        throw new NotImplementedException();

    /// <summary>Width over height of the world view.</summary>
    public double ViewAspect { get; set; }

    /// <summary>What the player last asked for.</summary>
    public CameraState Desired => throw new NotImplementedException();

    /// <summary>What is seen: the desired values within the limits.</summary>
    public CameraState Effective => throw new NotImplementedException();

    public void Update(CameraMoves moves, double zoomSteps, TimeSpan elapsed) => throw new NotImplementedException();
}
