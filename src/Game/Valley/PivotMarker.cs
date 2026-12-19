using Godot;

namespace TheGrass.Game.Valley;

/// <summary>The mark of the point of the ground an orbit turns around (camera rule 4): a ring that shows only while it lasts.</summary>
public partial class PivotMarker : MeshInstance3D
{
    // Technical values of the mark until the colours of the interface have their own story: its size on the screen
    // and its look. The ring is drawn over the relief so that no hill hides it.
    private const float RadiusPx = 24f;
    private const float RingThickness = 0.2f;
    private static readonly Color MarkColour = new(1f, 0.85f, 0.2f, 0.9f);

    public override void _Ready()
    {
        Mesh = new TorusMesh { InnerRadius = 1f - RingThickness, OuterRadius = 1f };
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = MarkColour,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true,
        };
        CastShadow = ShadowCastingSetting.Off;
        Visible = false;
    }

    /// <summary>Shows the mark on <paramref name="point"/>, as big on the screen whatever the distance.</summary>
    public void ShowAt(Vector3 point, float metresPerPixel)
    {
        Position = point;
        Scale = Vector3.One * (RadiusPx * metresPerPixel);
        Visible = true;
    }
}
