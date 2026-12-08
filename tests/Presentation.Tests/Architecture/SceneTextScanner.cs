using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>A hand-written text, or a key that cannot be checked, and where it is.</summary>
internal sealed record LiteralFinding(string File, int Line, string Expression, string Problem)
{
    public override string ToString() => $"{File}:{Line}: {Problem} ({Expression})";
}

/// <summary>Reads a '.tscn' as text and reports the visible texts that are not English keys (ADR-0027 «Tests» 3).</summary>
internal static partial class SceneTextScanner
{
    private static readonly string[] TextProperties = ["text", "tooltip_text", "placeholder_text", "title"];

    public static IReadOnlyList<LiteralFinding> Scan(string file, string content, IReadOnlySet<string> englishKeys)
    {
        var findings = new List<LiteralFinding>();
        var inNode = false;
        foreach (Match match in SectionOrStringProperty().Matches(content))
        {
            if (match.Groups["section"].Success)
            {
                inNode = match.Groups["section"].Value == "node";
                continue;
            }

            var property = match.Groups["property"].Value;
            var value = match.Groups["value"].Value;
            if (inNode && IsVisibleText(property) && value.Length > 0 && !englishKeys.Contains(value))
            {
                var line = content.AsSpan(0, match.Index).Count('\n') + 1;
                findings.Add(new LiteralFinding(file, line, $"{property} = \"{value}\"", "not an English text key"));
            }
        }

        return findings;
    }

    // The last segment, so that the items of a menu ('popup/item_0/text') are checked too.
    private static bool IsVisibleText(string property) => TextProperties.Contains(property.Split('/')[^1]);

    // A string value is consumed whole, so that its own lines are never read as sections or properties.
    [GeneratedRegex(
        """^(?:\[(?<section>\w+)[^\r\n]*\]|(?<property>[\w/]+)[ \t]*=[ \t]*"(?<value>(?:\\.|[^"\\])*)")""",
        RegexOptions.Multiline)]
    private static partial Regex SectionOrStringProperty();
}
