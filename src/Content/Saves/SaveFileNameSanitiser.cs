using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TheGrass.Content.Saves;

/// <summary>Turns a visible name into a file-name stem, the same on every operating system (ADR-0025 D2).</summary>
internal static class SaveFileNameSanitiser
{
    // Technical constants of the file format, not design values.
    private const string FallbackStem = "game";
    private const string ReservedPrefix = "_";
    private const char Replacement = '_';
    private static readonly char[] ForbiddenCharacters = { '<', '>', ':', '"', '/', '\\', '|', '?', '*' };
    private static readonly char[] EdgeCharacters = { ' ', '.' };

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>The stem without extension or length limit; never empty.</summary>
    public static string Stem(string visibleName)
    {
        var replaced = new string(visibleName.Normalize(NormalizationForm.FormC)
            .Select(c => char.IsControl(c) || ForbiddenCharacters.Contains(c) ? Replacement : c)
            .ToArray());
        var trimmed = replaced.TrimStart(EdgeCharacters).TrimEnd(EdgeCharacters);
        if (trimmed.Length == 0)
        {
            return FallbackStem;
        }

        return IsReserved(trimmed) ? ReservedPrefix + trimmed : trimmed;
    }

    /// <summary>Cuts at a UTF-8 byte limit without splitting a character, then drops edge dots and spaces the cut exposed.</summary>
    public static string CutToBytes(string stem, int maxBytes)
    {
        var cut = new StringBuilder();
        var bytes = 0;
        foreach (var rune in stem.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
            if (bytes > maxBytes)
            {
                break;
            }

            cut.Append(rune.ToString());
        }

        return cut.ToString().TrimEnd(EdgeCharacters);
    }

    private static bool IsReserved(string stem)
    {
        var dot = stem.IndexOf('.');
        return ReservedNames.Contains(dot < 0 ? stem : stem[..dot]);
    }
}
