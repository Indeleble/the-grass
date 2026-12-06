using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>Finds what is left of the Spanish technical names that ADR-0026 replaced.</summary>
internal static class SpanishRemnants
{
    // Short list of the old names (not a dictionary): the non-ASCII rule catches the rest of the Spanish.
    private static readonly Regex OldNames = new(
        @"_mundo\b|version_esquema|x-clase|x-flujo|x-duena|x-cita\b|\banadir\b|\bsustituir\b|\bparchear\b"
        + @"|\bpieza\b|\bpartida\b|\bfundador\b|paso_mundo|dias_por|hora_inicio|masa_por|\bunidad\b|\btiempo\b|_dias?\b",
        RegexOptions.CultureInvariant);

    // Proper names are data content, the same in every language, and carry accents; only these three fields.
    private static readonly Regex ProperNameLists = new(
        "(\"(?:female|male|neutral)_names\"\\s*:\\s*)\\[[^\\]]*\\]",
        RegexOptions.CultureInvariant);

    private static readonly Regex StringLiteral = new("\"(?:[^\"\\\\]|\\\\.)*\"", RegexOptions.CultureInvariant);

    /// <returns>Each remnant of the text: an old name or a character outside ASCII.</returns>
    public static IReadOnlyList<string> InText(string text)
    {
        var found = new List<string>();
        foreach (Match match in OldNames.Matches(text))
        {
            found.Add(match.Value);
        }

        foreach (var character in text)
        {
            if (character > 127)
            {
                found.Add(character.ToString());
            }
        }

        return found;
    }

    /// <returns>Each remnant of a data file; the values of the proper-name lists are skipped (ADR-0027 D1).</returns>
    public static IReadOnlyList<string> InData(string jsonc) => InText(ProperNameLists.Replace(jsonc, "$1[]"));

    /// <returns>Each remnant inside the string literals of the C# text; comments are not looked at.</returns>
    public static IReadOnlyList<string> InLiterals(string csharp)
    {
        var found = new List<string>();
        foreach (Match literal in StringLiteral.Matches(csharp))
        {
            found.AddRange(InText(literal.Value));
        }

        return found;
    }
}
