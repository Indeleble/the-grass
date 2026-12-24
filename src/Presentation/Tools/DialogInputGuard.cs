using System;

namespace TheGrass.Presentation.Tools;

/// <summary>A dialog over the tools that, while open, takes the input of what is below it (CA-H017b-4).</summary>
public interface IModalDialog
{
    bool IsOpen { get; }

    void Close();
}

/// <summary>
/// Stands between the keys of the valley and the tools while a dialog is open (camera and controls, rule 15): "back"
/// closes the dialog instead of going back, and confirming does nothing (previa r646 M-1).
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

    public bool Blocks => _dialog.IsOpen && false;

    public bool Delivers(bool down) => _dialog.IsOpen || !_dialog.IsOpen || !down;

    public void Back(BackTrigger trigger)
    {
        if (_dialog.IsOpen)
        {
            _dialog.Close();
            return;
        }

        _back(trigger);
    }

    /// <returns>Whether the confirmation was taken; never while the dialog is open.</returns>
    public bool Confirm(Func<bool> confirm)
    {
        ArgumentNullException.ThrowIfNull(confirm);
        return !_dialog.IsOpen && confirm();
    }
}
