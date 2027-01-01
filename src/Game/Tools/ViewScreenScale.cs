using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The scale of the patterns for what the camera sees now: one for the whole screen, that of the ground at the centre
/// of the view, so every drawing of the tools widens at once (stories 149 and 149b).
/// </summary>
internal sealed class ViewScreenScale(TerrainHeightSampler ground, PlanViewParameters look)
{
    private readonly TerrainPicker _sight = new(ground);

    /// <param name="drawing">A node in the tree: the camera is that of its viewport.</param>
    /// <param name="last">The scale kept while there is no camera.</param>
    public double Of(Node drawing, double last)
    {
        var viewport = drawing.GetViewport();
        if (viewport.GetCamera3D() is not { } camera)
        {
            return last;
        }

        var from = camera.GlobalPosition;
        var ahead = -camera.GlobalBasis.Z;
        var distance = ScreenPattern.ViewDistanceM(
            _sight,
            new System.Numerics.Vector3(from.X, from.Y, from.Z),
            new System.Numerics.Vector3(ahead.X, ahead.Y, ahead.Z),
            camera.Far);
        var metresPerPixel = CameraProjection.MetresPerPixel(distance, camera.Fov, (int)viewport.GetVisibleRect().Size.Y);
        return ScreenPattern.Scale(metresPerPixel, look.PatternTileM, look.PatternMinTilePx);
    }
}
