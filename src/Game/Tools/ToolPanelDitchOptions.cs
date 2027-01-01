using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The rows of the options of the next ditch in <see cref="ToolPanel"/> (story obras-hidraulicas 016d): width, depth,
/// intake and slope, each with its name, a button that lowers it, its value and one that raises it, and under them
/// the button of "at one height" (016e). What they say and whether a button can move is <see cref="DitchSight"/>'s;
/// what a press does is <see cref="DitchOptions"/>', and for "at one height" <see cref="DitchSight.PressLevel"/>.
/// </summary>
internal sealed class ToolPanelDitchOptions
{
    private readonly DitchOptions _options;
    private readonly DitchSight _sight;
    private readonly ITextCatalogue _catalogue;
    private readonly List<(Label Name, Button Lower, Label Value, Button Raise)> _rows = [];
    // Owned by the scene tree, which frees it.
    private readonly Control _grid;
    private readonly Button _level;
    // The version of the options written; null when everything has to be written again.
    private int? _written;

    /// <summary>Adds the rows under <paramref name="above"/>.</summary>
    public ToolPanelDitchOptions(Control above, DitchOptions options, DitchSight sight, ITextCatalogue catalogue)
    {
        (_options, _sight, _catalogue) = (options, sight, catalogue);
        var grid = new GridContainer { Columns = 4, Visible = false };
        above.AddSibling(grid);
        _grid = grid;
        var level = new Button { ToggleMode = true, FocusMode = Control.FocusModeEnum.None, Visible = false };
        grid.AddSibling(level);
        _level = level;
        _level.Pressed += _sight.PressLevel;
        foreach (var row in sight.OptionRows())
        {
            var option = row.Option;
            var widgets = (
                Name: new Label(),
                Lower: ButtonOf(DitchSight.LowerSign),
                Value: new Label { HorizontalAlignment = HorizontalAlignment.Right },
                Raise: ButtonOf(DitchSight.RaiseSign));
            widgets.Lower.Pressed += () => _options.Lower(option);
            widgets.Raise.Pressed += () => _options.Raise(option);
            foreach (var widget in new Control[] { widgets.Name, widgets.Lower, widgets.Value, widgets.Raise })
            {
                _grid.AddChild(widget);
            }

            _rows.Add(widgets);
        }
    }

    /// <summary>Everything has to be written again: the language changed.</summary>
    public void Invalidate() => _written = null;

    /// <summary>Shown only while the ditch tool is open. Call it every frame.</summary>
    public void Show(bool isOpen)
    {
        _grid.Visible = isOpen;
        _level.Visible = isOpen;
        if (!isOpen || _written == _sight.OptionsVersion)
        {
            return;
        }

        _written = _sight.OptionsVersion;
        var shown = _sight.OptionRows();
        for (var i = 0; i < _rows.Count; i++)
        {
            var (name, lower, value, raise) = _rows[i];
            name.Text = _catalogue.Text(shown[i].Name);
            value.Text = shown[i].Value;
            lower.Disabled = !shown[i].CanLower;
            raise.Disabled = !shown[i].CanRaise;
        }

        ShowLevel(_sight.LevelButton());
    }

    private void ShowLevel(DitchLevelButton shown)
    {
        _level.Text = _catalogue.Text(shown.Name);
        _level.SetPressedNoSignal(shown.IsOn);
        _level.Disabled = !shown.IsEnabled;
        _level.TooltipText = shown.DisabledReason is { } reason ? _catalogue.Text(reason) : string.Empty;
    }

    // It takes no focus, so a later Enter confirms the plan instead of pressing it again.
    private static Button ButtonOf(string sign) => new() { Text = sign, FocusMode = Control.FocusModeEnum.None };
}
