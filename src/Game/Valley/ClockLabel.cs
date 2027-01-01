using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Time;

namespace TheGrass.Game.Valley;

/// <summary>
/// The clock in the corner of the valley (story 027b): date, season, time and the state asked for. Pure presentation:
/// the readout and its texts come from the model of story 027a, and <see cref="ClockTextGate"/> decides when to
/// compose them. It never takes the clicks nor the wheel.
/// </summary>
public partial class ClockLabel : CanvasLayer
{
    // Technical value: separation between the label and the corner of the window, in pixels.
    private const int MarginPixels = 8;

    private readonly Label _label = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly MarginContainer _margin = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly ClockTextGate _gate = new();

    public override void _Ready()
    {
        _margin.AddThemeConstantOverride("margin_left", MarginPixels);
        _margin.AddThemeConstantOverride("margin_top", MarginPixels);
        _margin.AddChild(_label);
        AddChild(_margin);
        _margin.Visible = false;
    }

    /// <summary>Starts showing the clock of a game; before this nothing is shown.</summary>
    public void Attach(GameClock clock, ITextCatalogue catalogue) => _gate.Attach(() => clock.Readout, catalogue);

    public override void _ExitTree() => _gate.Detach();

    public override void _Process(double delta)
    {
        if (_gate.TextToShow() is not { } text)
        {
            return;
        }

        _label.Text = text;
        _margin.Visible = true;
    }
}
