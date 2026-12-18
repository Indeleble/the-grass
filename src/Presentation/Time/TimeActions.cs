using System;
using System.Globalization;

namespace TheGrass.Presentation.Time;

/// <summary>
/// From the resolved action of the keyboard to the order of the clock (herramientas 026). The ids are behaviours of the
/// code; which key gives each one is data.
/// </summary>
public sealed class TimeActions
{
    private const string PauseToggle = "pause_toggle";
    private const string SpeedPrefix = "speed_";

    private readonly GameClock _clock;
    private readonly int _speedCount;

    /// <param name="speedCount">How many speeds there are: a key for one that does not exist asks nothing.</param>
    public TimeActions(GameClock clock, int speedCount)
    {
        ArgumentNullException.ThrowIfNull(clock);

        _clock = clock;
        _speedCount = speedCount;
    }

    /// <summary>Takes an action if it is one of the clock's and no text field has the focus.</summary>
    /// <returns>True if the action was the clock's and it was asked of it.</returns>
    public bool Handle(string action, bool textFieldHasFocus)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (textFieldHasFocus)
        {
            return false;
        }

        if (action == PauseToggle)
        {
            _clock.Toggle();
            return true;
        }

        if (TryParseSpeed(action, out var speed))
        {
            _clock.ChooseSpeed(speed);
            return true;
        }

        return false;
    }

    // 'speed_n' is the n-th speed, so its index is n - 1.
    private bool TryParseSpeed(string action, out int speed)
    {
        speed = -1;
        if (!action.StartsWith(SpeedPrefix, StringComparison.Ordinal)
            || !int.TryParse(action.AsSpan(SpeedPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        speed = number - 1;
        return speed >= 0 && speed < _speedCount;
    }
}
