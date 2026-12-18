#pragma warning disable CA1822 // Stub of the first commit: the implementation follows.
using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Time;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>What the camera stands over: the relief, the water, the size of the map and the size of the view.</summary>
public sealed record CameraWorld(
    TerrainHeightSampler Ground, TerrainHeightLayout Layout, IWaterSurfaceView Water, double MapSizeM, CameraViewport Viewport);

/// <summary>Joins the keys, the pointer and the wheel to the rig of the camera; the nodes of Godot only forward events.</summary>
public sealed class CameraController
{
    public CameraController(CameraSettings settings, ConvertedControls controls, CameraWorld world, IRealTimeSource time)
    {
        var limits = new CameraConstraints(settings, world.Ground, world.Water, world.MapSizeM);
        var start = CameraRig.NewGame(settings, world.MapSizeM / 2, world.MapSizeM / 2);
        Rig = new CameraRig(settings, limits, (double)world.Viewport.WidthPx / world.Viewport.HeightPx, start);
    }

    public CameraRig Rig { get; }

    public CameraState Effective => default;

    public ClipPlanes Clip => default;

    public Vector3? OrbitPoint => null;

    public void Resize(int widthPx, int heightPx)
    {
    }

    public void KeyChanged(KeyPress press, bool down)
    {
    }

    public void ButtonChanged(PointerButton button, ScreenPoint point, KeyModifiers modifiers, bool down)
    {
    }

    public void PointerMoved(ScreenPoint point)
    {
    }

    public void Wheel(float steps, KeyModifiers modifiers)
    {
    }

    public void LoseFocus()
    {
    }

    public void Tick(TimeSpan elapsed)
    {
    }
}
