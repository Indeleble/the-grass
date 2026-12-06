using System;
using System.Text.RegularExpressions;

namespace TheGrass.Content.Saves;

/// <summary>The exact name of a temporary: <c>&lt;file&gt;.tgsave.&lt;token&gt;.tmp</c> (ADR-0025 D3).</summary>
internal static class TemporaryFileName
{
    private const string TokenFormat = "N"; // 32 lower-case hexadecimal digits

    private static readonly Regex Pattern = new(
        @"\A.+\.tgsave\.[0-9a-f]{32}\.tmp\z",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>A fresh temporary path in the destination's folder; the token avoids clashing with an orphan or another instance.</summary>
    public static string NextTo(string destinationPath) =>
        $"{destinationPath}.{Guid.NewGuid().ToString(TokenFormat)}.tmp";

    public static bool Matches(string fileName) => Pattern.IsMatch(fileName);
}
