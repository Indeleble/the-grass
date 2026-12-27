using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The one dialog of the tool panel (tools rules 7 and 15): it asks before discarding a plan or some marks, and before
/// erasing, breaking down what will be destroyed. It changes nothing: it tells what the player answered.
/// </summary>
public sealed class ToolPanelDialog : IModalDialog
{
    private static readonly TextKey EraseSectionsKey = new("tools.erase.sections");
    private static readonly TextKey EraseLengthKey = new("tools.erase.length");
    private static readonly TextKey EraseJunctionsKey = new("tools.erase.junctions");
    private static readonly TextKey DiscardPlanQuestionKey = new("tools.discard.question");
    private static readonly TextKey DiscardMarksQuestionKey = new("tools.discard_marks.question");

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

    // What is asked: erasing this or, if null, discarding the marks or the plan.
    private EraseSummary? _toErase;
    private bool _discardsMarks;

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

    public bool IsOpen => _root.Visible;

    /// <summary>As its first button (camera and controls, rule 15).</summary>
    public void Accept()
    {
        // Hidden first: accepting may ask again, if what was marked changed meanwhile.
        _root.Visible = false;
        if (_toErase is null)
        {
            DiscardConfirmed?.Invoke();
        }
        else
        {
            EraseConfirmed?.Invoke();
        }
    }

    /// <summary>As its second button: the plan or the marks stay (camera and controls, rule 15).</summary>
    public void Close()
    {
        _root.Visible = false;
        if (_toErase is not null)
        {
            EraseCancelled?.Invoke();
        }
    }

    public void AskToErase(ITextCatalogue catalogue, EraseSummary summary)
    {
        _toErase = summary;
        Open(catalogue);
    }

    /// <param name="marks">Whether what would be discarded are marks, not a plan.</param>
    public void AskToDiscard(ITextCatalogue catalogue, bool marks)
    {
        (_toErase, _discardsMarks) = (null, marks);
        Open(catalogue);
    }

    /// <summary>Closes the dialog of discarding, if it is open, with nothing discarded.</summary>
    public void CloseDiscard()
    {
        if (IsOpen && _toErase is null)
        {
            Close();
        }
    }

    /// <summary>Writes again what is asked, in the language of the catalogue.</summary>
    public void Retext(ITextCatalogue catalogue)
    {
        var (texts, question) = _toErase is { } erase
            ? (EraseTexts, string.Join('\n', LinesOf(catalogue, erase)))
            : _discardsMarks
                ? (DiscardMarksTexts, catalogue.Text(DiscardMarksQuestionKey))
                : (DiscardPlanTexts, catalogue.Text(DiscardPlanQuestionKey));
        _title.Text = catalogue.Text(texts.Title);
        _question.Text = question;
        _accept.Text = catalogue.Text(texts.Accept);
        _keep.Text = catalogue.Text(texts.Keep);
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
