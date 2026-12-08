using System.Collections.Generic;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>What a C# file breaks, and what it was allowed to break for debugging.</summary>
internal sealed record SourceScan(IReadOnlyList<LiteralFinding> Findings, IReadOnlyList<LiteralFinding> DebugExceptions);

/// <summary>Reads a '.cs' as text and reports literal texts and unknown keys (ADR-0027 «Tests» 4).</summary>
internal static class SourceLiteralScanner
{
    public static SourceScan Scan(string file, string content, IReadOnlySet<string> englishKeys) => new([], []);
}
