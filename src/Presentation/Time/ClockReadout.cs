using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Time;

/// <summary>
/// What the clock on screen shows (partida/tiempo, rules 1, 2 and 7). Two readouts with the same minute, state and
/// speed are equal, so a view only composes its texts again when the readout changes.
/// </summary>
/// <param name="Date">The date at the last step published.</param>
/// <param name="IsPaused">Whether time is asked not to run, even if the step in progress has not ended.</param>
/// <param name="Speed">The speed asked for.</param>
public readonly record struct ClockReadout(WorldDate Date, bool IsPaused, Ratio Speed)
{
    public string DateText(WorldDateFormatter formatter) => throw new NotImplementedException();

    public string StateText(ITextCatalogue catalogue) => throw new NotImplementedException();
}
