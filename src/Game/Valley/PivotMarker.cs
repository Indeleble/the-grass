using Godot;
using TheGrass.Content;
using TheGrass.Game.Tools;

namespace TheGrass.Game.Valley;

/// <summary>The mark of the point of the ground an orbit turns around (camera rule 4): a ring that shows only while it lasts.</summary>
public partial class PivotMarker : MeshInstance3D
{
    private float _radiusPx;

    public override void _Ready()
    {
        CastShadow = ShadowCastingSetting.Off;
        Visible = false;
    }

    /// <summary>Takes its size on the screen and its look from data/.</summary>
    public void Attach(PlanViewParameters view)
    {
        _radiusPx = (float)view.OrbitMarkRadiusPx;
        Mesh = new TorusMesh { InnerRadius = 1f - (float)view.OrbitMarkThicknessRatio, OuterRadius = 1f };
        // The ring is drawn over the relief so that no hill hides it.
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = PlanMaterials.ColourOf(view.OrbitMarkColour, view.OrbitMarkOpacity),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true,
        };
    }

    /// <summary>Shows the mark on <paramref name="point"/>, as big on the screen whatever the distance.</summary>
    public void ShowAt(Vector3 point, float metresPerPixel)
    {
        Position = point;
        Scale = Vector3.One * (_radiusPx * metresPerPixel);
        Visible = true;
    }
}
