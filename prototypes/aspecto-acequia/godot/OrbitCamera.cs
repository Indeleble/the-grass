// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using Godot;

namespace SpikeGodot;

/// <summary>Simple orbit camera: right/middle mouse drag rotates, wheel zooms. Keeps looking at Target.</summary>
public partial class OrbitCamera : Camera3D
{
    public Vector3 Target;
    public float Distance = 100f, Yaw = 0.6f, Pitch = 0.6f;

    public override void _Ready() { Far = 20000f; Current = true; Place(); }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm && (mm.ButtonMask & (MouseButtonMask.Right | MouseButtonMask.Middle)) != 0)
        {
            Yaw -= mm.Relative.X * 0.005f;
            Pitch = Math.Clamp(Pitch + mm.Relative.Y * 0.005f, 0.05f, 1.5f);
            Place();
        }
        else if (e is InputEventMouseButton mb && mb.Pressed)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) Distance *= 0.9f;
            else if (mb.ButtonIndex == MouseButton.WheelDown) Distance *= 1.1f;
            Place();
        }
    }

    public void Place()
    {
        var dir = new Vector3(MathF.Cos(Pitch) * MathF.Sin(Yaw), MathF.Sin(Pitch), MathF.Cos(Pitch) * MathF.Cos(Yaw));
        Position = Target + dir * Distance;
        LookAt(Target);
    }
}
