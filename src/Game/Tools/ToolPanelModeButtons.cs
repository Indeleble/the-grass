using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The buttons of the modes in plan of <see cref="ToolPanel"/> (story 048b): each with its icon and its text, and the
/// active one pressed.
/// </summary>
internal sealed class ToolPanelModeButtons
{
    // Technical values of the icons of the modes: each mode has its own shape, so it never reads by colour alone.
    private const string IconStart =
        "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='20' fill='none' stroke='#e0e0e0' stroke-width='2'>";
    private const string IconEnd = "</svg>";

    private static readonly (PlanMode Mode, TextKey Name, string Shapes)[] Looks =
    [
        (PlanMode.Straight, new("tools.mode.straight"), "<path d='M3 17 L17 3'/>"),
        (PlanMode.CurveTangent, new("tools.mode.curve_tangent"), "<path d='M2 17 H7 C13 17 17 13 17 3'/>"),
        (PlanMode.CurveThreePoints, new("tools.mode.curve_three_points"),
            "<path d='M3 16 Q10 -4 17 16'/><g fill='#e0e0e0' stroke='none'>"
            + "<circle cx='3' cy='16' r='2.5'/><circle cx='10' cy='6' r='2.5'/><circle cx='17' cy='16' r='2.5'/></g>"),
    ];

    private readonly List<(Button Button, PlanMode Mode, TextKey Name)> _buttons = [];
    // Owned by the scene tree, which frees it.
    private readonly Control _rows;

    /// <summary>Adds the buttons under <paramref name="above"/>; <paramref name="choose"/> gets the mode pressed.
    /// </summary>
    public ToolPanelModeButtons(Control above, Action<PlanMode> choose)
    {
        // One under another: side by side their texts would widen the panel over the valley. They take no focus, so a
        // later Enter confirms the plan instead of pressing one again.
        var rows = new VBoxContainer { Visible = false };
        above.AddSibling(rows);
        _rows = rows;
        foreach (var (mode, name, shapes) in Looks)
        {
            var button = new Button
            {
                ToggleMode = true,
                FocusMode = Control.FocusModeEnum.None,
                Alignment = HorizontalAlignment.Left,
                Icon = IconOf(shapes),
            };
            button.Pressed += () => choose(mode);
            _rows.AddChild(button);
            _buttons.Add((button, mode, name));
        }
    }

    /// <summary>Shown only with a mode, the active one pressed. The keys change it too: call it every frame.</summary>
    public void Show(PlanMode? active)
    {
        _rows.Visible = active is not null;
        foreach (var (button, mode, _) in _buttons)
        {
            button.SetPressedNoSignal(mode == active);
        }
    }

    public void Retext(ITextCatalogue catalogue)
    {
        foreach (var (button, _, name) in _buttons)
        {
            button.Text = catalogue.Text(name);
        }
    }

    private static ImageTexture IconOf(string shapes)
    {
        var image = new Image();
        var error = image.LoadSvgFromString(IconStart + shapes + IconEnd);
        return error == Error.Ok
            ? ImageTexture.CreateFromImage(image)
            : throw new InvalidOperationException($"The icon of a mode cannot be drawn: {error}.");
    }
}
