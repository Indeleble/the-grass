using System;
using System.Globalization;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>Creates the explicit culture of a language; the machine's culture is never used (ADR-0027 D4).</summary>
public static class TextCulture
{
    public static CultureInfo Create(string folderCode, char decimalSeparator, char groupSeparator)
    {
        ArgumentNullException.ThrowIfNull(folderCode);
        if (folderCode.Length == 0 || !folderCode.All(IsCodeCharacter))
        {
            throw new ArgumentException($"'{folderCode}' is not a valid language code.", nameof(folderCode));
        }

        // CultureInfo.GetCultureInfo("pt_BR") does not throw but silently answers another culture, so the
        // folder code is converted to BCP 47 first (spike-traduccion-motor, 2026-12-06).
        var culture = new CultureInfo(folderCode.Replace('_', '-'), useUserOverride: false);
        var format = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
        format.NumberDecimalSeparator = decimalSeparator.ToString();
        format.NumberGroupSeparator = groupSeparator.ToString();
        culture.NumberFormat = format;
        return culture;
    }

    private static bool IsCodeCharacter(char character) =>
        character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '_' or '-';
}
