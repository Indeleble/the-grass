using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>What the dialog of discarding would throw away.</summary>
public enum DiscardKind
{
    Plan,
    Marks,
    Walls,
}

/// <summary>
/// The one dialog of the tool panel (tools rules 7 and 15): it asks before discarding a plan or some marks, and before
/// erasing or demolishing walls, breaking down what will be destroyed. It changes nothing: it tells what the player answered.
/// </summary>
public sealed class ToolPanelDialog : IModalDialog
{
    private static readonly TextKey EraseSectionsKey = new("tools.erase.sections");
    private static readonly TextKey EraseLengthKey = new("tools.erase.length");
    private static readonly TextKey EraseJunctionsKey = new("tools.erase.junctions");
    private static readonly TextKey DiscardPlanQuestionKey = new("tools.discard.question");
    private static readonly TextKey DiscardMarksQuestionKey = new("tools.discard_marks.question");

    private static readonly TextKey DemolishWallsKey = new("tools.demolish.walls");
    private static readonly TextKey DiscardWallsQuestionKey = new("tools.discard_walls.question");

    private static readonly FixedTexts DemolishTexts =
        new(new("tools.demolish.title"), new("tools.demolish.confirm"), new("tools.demolish.cancel"));

    private static readonly FixedTexts DiscardPlanTexts =
        new(new("tools.discard.title"), new("tools.discard.confirm"), new("tools.discard.keep"));

    private static readonly FixedTexts DiscardMarksTexts =
        new(new("tools.discard_marks.title"), new("tools.discard.confirm"), new("tools.discard_marks.keep"));

    private static readonly FixedTexts EraseTexts =
        new(new("tools.erase.title"), new("tools.erase.confirm"), new("tools.erase.cancel"));

    // Technical value: the decimals of a length shown, as those of the costs.
    private const int ShownDecimals = 1;

    private readonly Control _root;
    private readonly Label _title;
    private readonly Label _question;
    private readonly Button _accept;
    private readonly Button _keep;

    // What is asked: erasing this, demolishing so many walls or, with both null, discarding.
    private EraseSummary? _toErase;
    private int? _wallsToDemolish;
    private DiscardKind _discards;

    /// <param name="root">The node of the dialog in the scene of the panel, hidden.</param>
    public ToolPanelDialog(Control root)
    {
        _root = root;
        _title = root.GetNode<Label>("Center/Window/Box/Title");
        _question = root.GetNode<Label>("Center/Window/Box/Question");
        _accept = root.GetNode<Button>("Center/Window/Box/Buttons/Discard");
        _keep = root.GetNode<Button>("Center/Window/Box/Buttons/Keep");
        _accept.Pressed += Accept;
        _keep.Pressed += Close;
    }

    public event Action? DiscardConfirmed;

    public event Action? EraseConfirmed;

    /// <summary>The player closed the dialog of erasing: nothing is erased.</summary>
    public event Action? EraseCancelled;

    public event Action? DemolitionConfirmed;

    /// <summary>The player closed the dialog of demolishing: the walls stay.</summary>
    public event Action? DemolitionCancelled;

    public bool IsOpen => _root.Visible;

    /// <summary>As its first button (camera and controls, rule 15).</summary>
    public void Accept()
    {
        // Hidden first: accepting may ask again, if what was marked changed meanwhile.
        _root.Visible = false;
        var confirmed = _toErase is not null ? EraseConfirmed
            : _wallsToDemolish is not null ? DemolitionConfirmed
            : DiscardConfirmed;
        confirmed?.Invoke();
    }

    /// <summary>As its second button: the plan or the marks stay (camera and controls, rule 15).</summary>
    public void Close()
    {
        _root.Visible = false;
        var cancelled = _toErase is not null ? EraseCancelled
            : _wallsToDemolish is not null ? DemolitionCancelled
            : null;
        cancelled?.Invoke();
    }

    public void AskToErase(ITextCatalogue catalogue, EraseSummary summary)
    {
        (_toErase, _wallsToDemolish) = (summary, null);
        Open(catalogue);
    }

    public void AskToDemolish(ITextCatalogue catalogue, int walls)
    {
        (_toErase, _wallsToDemolish) = (null, walls);
        Open(catalogue);
    }

    public void AskToDiscard(ITextCatalogue catalogue, DiscardKind discards)
    {
        (_toErase, _wallsToDemolish, _discards) = (null, null, discards);
        Open(catalogue);
    }

    /// <summary>Closes the dialog of discarding, if it is open, with nothing discarded.</summary>
    public void CloseDiscard()
    {
        if (IsOpen && _toErase is null && _wallsToDemolish is null)
        {
            Close();
        }
    }

    /// <summary>Writes again what is asked, in the language of the catalogue.</summary>
    public void Retext(ITextCatalogue catalogue)
    {
        var (texts, question) = Asked(catalogue);
        _title.Text = catalogue.Text(texts.Title);
        _question.Text = question;
        _accept.Text = catalogue.Text(texts.Accept);
        _keep.Text = catalogue.Text(texts.Keep);
    }

    // What the dialog says and its question, for whatever is asked.
    private (FixedTexts Texts, string Question) Asked(ITextCatalogue catalogue)
    {
        if (_toErase is { } erase)
        {
            return (EraseTexts, string.Join('\n', LinesOf(catalogue, erase)));
        }

        if (_wallsToDemolish is { } walls)
        {
            return (DemolishTexts, catalogue.Format(DemolishWallsKey, TextArguments.Of(("count", walls))));
        }

        return _discards switch
        {
            DiscardKind.Plan => (DiscardPlanTexts, catalogue.Text(DiscardPlanQuestionKey)),
            DiscardKind.Marks => (DiscardMarksTexts, catalogue.Text(DiscardMarksQuestionKey)),
            DiscardKind.Walls => (DiscardMarksTexts, catalogue.Text(DiscardWallsQuestionKey)),
            _ => throw new ArgumentOutOfRangeException(nameof(catalogue), _discards, "Unknown thing to discard."),
        };
    }

    /// <summary>What is destroyed, one thing per line; with no junction taken away, nothing is said of them.</summary>
    public static IReadOnlyList<string> LinesOf(ITextCatalogue catalogue, EraseSummary erase)
    {
        var length = Math.Round((decimal)erase.LengthM, ShownDecimals);
        var lines = new List<string>(3)
        {
            catalogue.Format(EraseSectionsKey, TextArguments.Of(("count", erase.Sections))),
            catalogue.Format(EraseLengthKey, TextArguments.Of(("amount", length))),
        };
        if (erase.Junctions > 0)
        {
            lines.Add(catalogue.Format(EraseJunctionsKey, TextArguments.Of(("count", erase.Junctions))));
        }

        return lines;
    }

    // The focus is let go: a button below that keeps it would take the Enter that accepts the dialog.
    private void Open(ITextCatalogue catalogue)
    {
        Retext(catalogue);
        _root.GetViewport().GuiReleaseFocus();
        _root.Visible = true;
    }

    // What a dialog says besides its question.
    private sealed record FixedTexts(TextKey Title, TextKey Accept, TextKey Keep);
}
