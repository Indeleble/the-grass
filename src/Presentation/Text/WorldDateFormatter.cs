using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>Writes the world's date and time with the patterns of the active language (ADR-0027 D4).</summary>
public sealed class WorldDateFormatter
{
    public WorldDateFormatter(ITextCatalogue catalogue) => throw new NotImplementedException();

    public IReadOnlyList<TextDiagnostic> Diagnostics => throw new NotImplementedException();

    public string ShortDate(WorldDate date) => throw new NotImplementedException();

    public string DateWithTime(WorldDate date) => throw new NotImplementedException();

    public string Year(WorldDate date) => throw new NotImplementedException();

    public string Time(int hour, int minute) => throw new NotImplementedException();
}
