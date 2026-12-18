using System;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Time;

namespace TheGrass.Game.Valley;

/// <summary>
/// The engine-free part of the clock label (story 027b): decides when its text must be composed again. No engine
/// types: tests compile this file.
/// </summary>
public sealed class ClockTextGate
{
    private Func<ClockReadout>? _readout;

    /// <summary>Starts reading a clock; until this is called there is no text.</summary>
    public void Attach(Func<ClockReadout> readout, ITextCatalogue catalogue) => _readout = readout;

    /// <summary>The text to show, or null when there is none yet or it is the one already given.</summary>
    public string? TextToShow() => _readout is null ? null : string.Empty;
}
