using System;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Time;

namespace TheGrass.Game.Valley;

/// <summary>
/// The engine-free part of the clock label (story 027b): decides when its text must be composed again (the readout
/// or the language changed), so most frames reserve nothing. No engine types: tests compile this file.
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
        Detach();
        _readout = readout;
        _catalogue = catalogue;
        _catalogue.LanguageChanged += Forget;
        _formatter = new WorldDateFormatter(catalogue);
        Forget();
    }

    // The text given so far no longer counts: the next one is composed whatever the readout says.
    private void Forget() => _hasShown = false;

    /// <summary>Stops listening to the catalogue.</summary>
    public void Detach()
    {
        if (_catalogue is not null)
        {
            _catalogue.LanguageChanged -= Forget;
        }

        _readout = null;
        _catalogue = null;
        _formatter = null;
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
