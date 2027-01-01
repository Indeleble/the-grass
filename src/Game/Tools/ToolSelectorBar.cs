using System;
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
    // Technical value: where the scene of the panel lives in the project.
    private const string PanelScene = "res://Tools/ToolPanel.tscn";

    private static readonly TextKey RoadsKey = new("tools.selector.roads");
    private static readonly TextKey TerrainKey = new("tools.selector.terrain");
    private static readonly TextKey DitchesKey = new("tools.selector.ditches");
    private static readonly TextKey PendingPlanKey = new("tools.selector.pending_plan");

    private ToolSlot _roads = null!;
    private ToolSlot _terrain = null!;
    private ToolSlot _ditches = null!;
    private ToolSelector? _selector;
    private ITextCatalogue? _catalogue;
    private bool _textsStale;

    public override void _Ready()
    {
        _roads = new ToolSlot(GetNode<Control>("Panel/Row/Roads"), ToolKind.Roads);
        _terrain = new ToolSlot(GetNode<Control>("Panel/Row/Terrain"), ToolKind.Terrain);
        _ditches = new ToolSlot(CopyOfTheTerrainSlot(), ToolKind.Ditches);
        _roads.Choose.Pressed += () => _selector?.Select(ToolKind.Roads);
        _terrain.Choose.Pressed += () => _selector?.Select(ToolKind.Terrain);
        _ditches.Choose.Pressed += () => _selector?.Select(ToolKind.Ditches);
        Panel = GD.Load<PackedScene>(PanelScene).Instantiate<ToolPanel>();
        AddChild(Panel);
        Visible = false;
    }

    // The button of the ditches is made like that of the terrain, next to it.
    private Control CopyOfTheTerrainSlot()
    {
        var terrain = GetNode<Control>("Panel/Row/Terrain");
        var copy = (Control)terrain.Duplicate();
        copy.Name = "Ditches";
        terrain.AddSibling(copy);
        return copy;
    }

    /// <summary>The panel of the active tool, for whoever owns the plan to feed and listen to.</summary>
    public ToolPanel Panel { get; private set; } = null!;

    /// <summary>Starts showing the tools of a game; before this the bar is hidden. Once only.</summary>
    public void Attach(ToolSelector selector, ITextCatalogue catalogue)
    {
        if (_selector is not null)
        {
            throw new InvalidOperationException("The selector bar is already attached.");
        }

        _selector = selector;
        _catalogue = catalogue;
        Panel.Attach(selector, catalogue);
        catalogue.LanguageChanged += MarkTextsStale;
        WriteTexts(catalogue);
        Visible = true;
    }

    public override void _ExitTree()
    {
        if (_catalogue is not null)
        {
            _catalogue.LanguageChanged -= MarkTextsStale;
        }
    }

    private void MarkTextsStale() => _textsStale = true;

    public override void _Process(double delta)
    {
        if (_selector is null || _catalogue is null)
        {
            return;
        }

        if (_textsStale)
        {
            WriteTexts(_catalogue);
            _textsStale = false;
        }

        _roads.Show(_selector);
        _terrain.Show(_selector);
        _ditches.Show(_selector);
    }

    private void WriteTexts(ITextCatalogue catalogue)
    {
        _roads.Choose.Text = catalogue.Text(RoadsKey);
        _terrain.Choose.Text = catalogue.Text(TerrainKey);
        _ditches.Choose.Text = catalogue.Text(DitchesKey);
        var pending = catalogue.Text(PendingPlanKey);
        _roads.PendingText.Text = pending;
        _terrain.PendingText.Text = pending;
        _ditches.PendingText.Text = pending;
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
