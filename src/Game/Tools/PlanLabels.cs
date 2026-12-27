using System.Collections.Generic;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The text over each mark of a <see cref="PlanDrawing"/>: its class and its reasons. The labels are children of the
/// drawing, so they are seen with it, and stand at points of the map wherever its mesh puts it.
/// </summary>
internal sealed class PlanLabels(
    Node3D owner, ITextCatalogue catalogue, TerrainHeightSampler ground, PlanViewParameters view,
    PlanMaterials materials)
{
    private readonly List<string> _lines = [];
    private readonly List<Label3D> _labels = [];
    private int _used;

    /// <summary>Writes the text of each mark that has one, and no other.</summary>
    public void Show(IReadOnlyList<PlanMark> marks)
    {
        foreach (var label in _labels)
        {
            label.Visible = false;
        }

        _used = 0;
        foreach (var mark in marks)
        {
            ShowOne(mark);
        }
    }

    private void ShowOne(PlanMark mark)
    {
        if (mark.Texts.Count == 0)
        {
            return;
        }

        if (_used == _labels.Count)
        {
            _labels.Add(NewLabel());
        }

        var label = _labels[_used++];
        var middle = mark.LabelMetres is { } inside ? ToGodot(inside) : MiddleOf(mark.Metres);
        label.Text = TextOf(mark);
        label.Modulate = materials.ColourOf(mark.Class);
        var heightM = ground.HeightAt(new WorldPoint(middle.X, middle.Y)) + (float)view.LabelLiftM;
        label.GlobalPosition = new Vector3(middle.X, heightM, middle.Y);
        label.Visible = true;
    }

    private string TextOf(PlanMark mark)
    {
        _lines.Clear();
        foreach (var key in mark.Texts)
        {
            _lines.Add(catalogue.Text(key));
        }

        return string.Join('\n', _lines);
    }

    private Label3D NewLabel()
    {
        // It keeps its size on screen, as the warnings of the trench: a plan is looked at from high up (story 028c).
        var label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FixedSize = true,
            PixelSize = (float)view.LabelPixelSizeRatio,
            FontSize = view.LabelFontSizePx,
            OutlineSize = view.LabelOutlinePx,
            Visible = false,
            // Its place is a point of the map: it stays when the mesh arrives and moves the drawing to its origin.
            TopLevel = true,
        };
        owner.AddChild(label);
        return label;
    }

    // The middle point of a stroke, or the middle of its middle line.
    private static Vector2 MiddleOf(IReadOnlyList<System.Numerics.Vector2> points)
    {
        var (before, after) = (ToGodot(points[(points.Count - 1) / 2]), ToGodot(points[points.Count / 2]));
        return before.Lerp(after, 0.5f);
    }

    private static Vector2 ToGodot(System.Numerics.Vector2 metres) => new(metres.X, metres.Y);
}
