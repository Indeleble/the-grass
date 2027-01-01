using Godot;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;

namespace TheGrass.Game.Tools;

/// <summary>The ground under a point of the screen, seen by the camera of the engine: what the tools click on.</summary>
internal static class CursorGround
{
    public static System.Numerics.Vector3? Under(Camera3D camera, TerrainPicker picker, double reachM, ScreenPoint point) =>
        picker.PointUnder(RayThrough(camera, point), reachM);

    public static CameraRay RayThrough(Camera3D camera, ScreenPoint point)
    {
        var screen = new Vector2(point.X, point.Y);
        var origin = camera.ProjectRayOrigin(screen);
        var direction = camera.ProjectRayNormal(screen);
        return new CameraRay(
            new System.Numerics.Vector3(origin.X, origin.Y, origin.Z),
            new System.Numerics.Vector3(direction.X, direction.Y, direction.Z));
    }
}
