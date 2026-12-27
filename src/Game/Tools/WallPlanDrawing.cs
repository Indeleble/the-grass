using System.Linq;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The elevation of the wall plan (story 088d3b1): what <see cref="WallSight"/> gives, in two translucent meshes, the
/// strokes placed and the ghost, each panel with the material of its class. It decides nothing.
/// </summary>
public partial class WallPlanDrawing : Node3D
{
    private WallRibbon _placed = null!;
    private WallRibbon _ghost = null!;
    // Each mesh its own: fading the pending plan must not leave the next ghost faint.
    private PlanMaterials _placedMaterials = null!;
    private PlanMaterials _ghostMaterials = null!;
    // Null until it is attached.
    private ViewScreenScale? _screen;
    private double _scale = 1;

    /// <summary>Takes the ground and the look of the valley; nothing is shown before.</summary>
    public void Attach(TerrainHeightSampler ground, PlanViewParameters look)
    {
        _screen = new ViewScreenScale(ground, look);
        _placedMaterials = new PlanMaterials(look, fillsBlendOnce: false);
        _ghostMaterials = new PlanMaterials(look, fillsBlendOnce: false);
        _placed = new WallRibbon { PatternTileM = (float)look.PatternTileM };
        _ghost = new WallRibbon { PatternTileM = (float)look.PatternTileM };
        AddChild(_placed);
        AddChild(_ghost);
    }

    /// <summary>Draws the strokes placed, faint while the plan is pending.</summary>
    public void Draw(WallElevation elevation)
    {
        _placedMaterials.Fade(elevation.IsPending);
        _placed.Draw(SheetsOf(elevation, _placedMaterials, ghost: false));
    }

    /// <summary>Draws the stretch up to the cursor.</summary>
    public void DrawGhost(WallElevation elevation) => _ghost.Draw(SheetsOf(elevation, _ghostMaterials, ghost: true));

    // From far away the patterns widen, as those of the rest of the plan (story 149b).
    public override void _Process(double delta)
    {
        // With nothing drawn the ray of the scale is not cast.
        if (_screen is null || (_placed.IsBlank && _ghost.IsBlank))
        {
            return;
        }

        var scale = _screen.Of(this, _scale);
        if (scale == _scale)
        {
            return;
        }

        _scale = scale;
        _placedMaterials.Widen(scale);
        _ghostMaterials.Widen(scale);
    }

    // The ghost with no class yet has the fainter border, as that of the rest of the plan (story 046b).
    private static WallSheet[] SheetsOf(WallElevation elevation, PlanMaterials materials, bool ghost) =>
        [.. elevation.Spans.Select(span => new WallSheet(
            span.Stations,
            materials.Fill(span.Class),
            materials.Border(span.Class, ghost && span.Class == PlanMarkClass.Unknown)))];
}
