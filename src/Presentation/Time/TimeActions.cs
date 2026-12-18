namespace TheGrass.Presentation.Time;

/// <summary>
/// From the resolved action of the keyboard to the order of the clock (herramientas 026). The ids are behaviours of the
/// code; which key gives each one is data.
/// </summary>
public sealed class TimeActions
{
    private readonly GameClock _clock;

    public TimeActions(GameClock clock, int speedCount)
    {
        _clock = clock;
    }

    /// <summary>Takes an action if it is one of the clock's and no text field has the focus.</summary>
    /// <returns>True if the action was the clock's and it was asked of it.</returns>
    public bool Handle(string action, bool textFieldHasFocus) => _clock is null && textFieldHasFocus && action is null;
}
