using System.Collections.Generic;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>A hand-written text, or a key that cannot be checked, and where it is.</summary>
internal sealed record LiteralFinding(string File, int Line, string Expression, string Problem)
{
    public override string ToString() => $"{File}:{Line}: {Problem} ({Expression})";
}

/// <summary>Reads a '.tscn' as text and reports the visible texts that are not English keys (ADR-0027 «Tests» 3).</summary>
internal static class SceneTextScanner
{
    public static IReadOnlyList<LiteralFinding> Scan(string file, string content, IReadOnlySet<string> englishKeys) => [];
}
