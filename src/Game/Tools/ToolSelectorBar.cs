using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The selector of tools on the screen (story 017a): one button per tool and, under it, the mark of a pending plan
/// with an icon and a text. Pure presentation: the active tool and the pending plans are those of
/// <see cref="ToolSelector"/>, which this only reads and tells. Only the buttons take the mouse (rule 9 of the
/// camera: the wheel and the clicks over the rest go on to the valley).
/// </summary>
public partial class ToolSelectorBar : Control
{
    private static readonly TextKey RoadsKey = new("tools.selector.roads");
    private static readonly TextKey TerrainKey = new("tools.selector.terrain");
    private static readonly TextKey PendingPlanKey = new("tools.selector.pending_plan");

    private ToolSlot _roads = null!;
    private ToolSlot _terrain = null!;
    private ToolSelector? _selector;

    public override void _Ready()
    {
        _roads = new ToolSlot(GetNode<Control>("Panel/Row/Roads"), ToolKind.Roads);
        _terrain = new ToolSlot(GetNode<Control>("Panel/Row/Terrain"), ToolKind.Terrain);
        Visible = false;
    }

    /// <summary>Starts showing the tools of a game; before this the bar is hidden.</summary>
    public void Attach(ToolSelector selector, ITextCatalogue catalogue)
    {
        _selector = selector;
        _roads.Choose.Text = catalogue.Text(RoadsKey);
        _terrain.Choose.Text = catalogue.Text(TerrainKey);
        var pending = catalogue.Text(PendingPlanKey);
        _roads.PendingText.Text = pending;
        _terrain.PendingText.Text = pending;
        _roads.Choose.Pressed += () => selector.Select(ToolKind.Roads);
        _terrain.Choose.Pressed += () => selector.Select(ToolKind.Terrain);
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (_selector is null)
        {
            return;
        }

        _roads.Show(_selector);
        _terrain.Show(_selector);
    }

    // The nodes of one tool; the button is pressed only while its tool is the active one.
    private sealed class ToolSlot(Control root, ToolKind tool)
    {
        public Button Choose { get; } = root.GetNode<Button>("Button");

        public Label PendingText { get; } = root.GetNode<Label>("Mark/Text");

        private readonly Control _mark = root.GetNode<Control>("Mark");

        public void Show(ToolSelector selector)
        {
            Choose.SetPressedNoSignal(selector.Active == tool);
            _mark.Visible = selector.HasPendingPlan(tool);
        }
    }
}
