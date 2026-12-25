using System;

namespace TheGrass.Presentation.Tools;

/// <summary>A dialog over the tools that, while open, takes the input of what is below it (CA-H017b-4).</summary>
public interface IModalDialog
{
    bool IsOpen { get; }

    /// <summary>Does what the dialog asks about and closes it.</summary>
    void Accept();

    /// <summary>Closes it without doing anything.</summary>
    void Close();
}

/// <summary>
/// Stands between the keys of the valley and the tools while a dialog is open (camera and controls, rule 15): "back"
/// closes the dialog instead of going back, and confirming accepts it without confirming what is below (previa r646 M-1).
/// </summary>
public sealed class DialogInputGuard
{
    private readonly IModalDialog _dialog;
    private readonly Action<BackTrigger> _back;

    /// <param name="back">What "back" does with no dialog open.</param>
    public DialogInputGuard(IModalDialog dialog, Action<BackTrigger> back)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(back);
        (_dialog, _back) = (dialog, back);
    }

    /// <summary>While true, nothing below the dialog acts, not even on what was already held: the camera stays still.</summary>
    public bool Blocks => _dialog.IsOpen;

    /// <summary>Whether a key reaches what is below the dialog; releases always do, so that no key stays held.</summary>
    public bool Delivers(bool down) => !down || !Blocks;

    public void Back(BackTrigger trigger)
    {
        if (_dialog.IsOpen)
        {
            _dialog.Close();
            return;
        }

        _back(trigger);
    }

    /// <returns>Whether the confirmation was taken; always while the dialog is open, which takes it.</returns>
    public bool Confirm(Func<bool> confirm)
    {
        ArgumentNullException.ThrowIfNull(confirm);
        if (_dialog.IsOpen)
        {
            _dialog.Accept();
            return true;
        }

        return confirm();
    }
}
