using System;
using System.Globalization;

namespace TheGrass.Presentation.Text;

/// <summary>Creates the explicit culture of a language; the machine's culture is never used (ADR-0027 D4).</summary>
public static class TextCulture
{
    public static CultureInfo Create(string folderCode, char decimalSeparator, char groupSeparator)
    {
        _ = (folderCode, decimalSeparator, groupSeparator);
        throw new NotImplementedException();
    }
}
