using System;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Time;

namespace TheGrass.Game.Valley;

/// <summary>
/// The engine-free part of the clock label (story 027b): decides when its text must be composed again, so most
/// frames reserve nothing. No engine types: tests compile this file.
/// </summary>
public sealed class ClockTextGate
{
    private Func<ClockReadout>? _readout;
    private ITextCatalogue? _catalogue;
    private WorldDateFormatter? _formatter;
    private ClockReadout _shown;
    private bool _hasShown;

    /// <summary>Starts reading a clock; until this is called there is no text.</summary>
    public void Attach(Func<ClockReadout> readout, ITextCatalogue catalogue)
    {
        _readout = readout;
        _catalogue = catalogue;
        _formatter = new WorldDateFormatter(catalogue);
        _hasShown = false;
    }

    /// <summary>The text to show, or null when there is none yet or it is the one already given.</summary>
    public string? TextToShow()
    {
        if (_readout is null || _catalogue is null || _formatter is null)
        {
            return null;
        }

        var readout = _readout();
        if (_hasShown && readout.Equals(_shown))
        {
            return null;
        }

        _shown = readout;
        _hasShown = true;
        return $"{readout.DateText(_formatter)}\n{readout.StateText(_catalogue)}";
    }
}
