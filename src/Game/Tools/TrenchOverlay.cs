using System.Collections.Generic;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// What the terrain tool puts on screen besides the plan: the label next to the cursor, the warnings of the trench and
/// its ghost (story 097). It draws what <see cref="TerrainToolNode"/> hands it and decides nothing.
/// </summary>
public partial class TrenchOverlay : Node3D
{
    private readonly List<Label3D> _warnings = [];
    private PlanDrawing _ghost = null!;
    private Label _cursor = null!;
    private TerrainHeightSampler _ground = null!;
    private TrenchViewParameters _textLook = null!;
    private string? _written;

    public override void _Ready()
    {
        _ghost = new PlanDrawing();
        AddChild(_ghost);
        var layer = new CanvasLayer();
        AddChild(layer);
        _cursor = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _cursor.AddThemeColorOverride("font_outline_color", Colors.Black);
        layer.AddChild(_cursor);
    }

    /// <summary>Takes the ground and the look of the valley; nothing is shown before.</summary>
    public void Attach(PlanDrawingSetup drawing, TrenchViewParameters textLook)
    {
        _ground = drawing.Ground;
        _textLook = textLook;
        _cursor.AddThemeConstantOverride("outline_size", textLook.CursorOutlinePx);
        _ghost.Attach(drawing);
    }

    /// <summary>Makes the next label be written again, after a change of language.</summary>
    public void Retext() => _written = null;

    /// <summary>Shows the label beside the pointer. The same text object is not written twice.</summary>
    public void ShowLabel(string text, Vector2 beside)
    {
        _cursor.Visible = true;
        if (!ReferenceEquals(text, _written))
        {
            _written = text;
            _cursor.Text = text;
        }

        _cursor.Position = beside + (Vector2.One * _textLook.CursorOffsetPx);
    }

    public void HideLabel() => _cursor.Visible = false;

    /// <summary>Shows these warnings and no others.</summary>
    public void ShowWarnings(IReadOnlyList<TrenchWarning> warnings)
    {
        for (var index = 0; index < warnings.Count; index++)
        {
            ShowWarning(index, warnings[index]);
        }

        for (var index = warnings.Count; index < _warnings.Count; index++)
        {
            _warnings[index].Visible = false;
        }
    }

    public void DrawGhost(PlanPieceSet ghost) => _ghost.Redraw([], ghost, ghost: true);

    private void ShowWarning(int index, TrenchWarning warning)
    {
        if (index == _warnings.Count)
        {
            // It keeps its size on screen: the trench is traced from high up, where a size in metres could not be read.
            var created = new Label3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                FixedSize = true,
                PixelSize = (float)_textLook.WarningPixelSizeRatio,
                FontSize = _textLook.WarningFontSizePx,
                OutlineSize = _textLook.WarningOutlinePx,
            };
            AddChild(created);
            _warnings.Add(created);
        }

        var at = warning.Metres;
        var label = _warnings[index];
        label.Text = warning.Text;
        label.GlobalPosition = new Vector3(
            at.X, _ground.HeightAt(new WorldPoint(at.X, at.Y)) + (float)_textLook.WarningLiftM, at.Y);
        label.Visible = true;
    }
}
