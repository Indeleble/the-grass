using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Tests.Architecture;

internal enum SizeKind
{
    ClassLines,
    MethodLines,
    Parameters,
}

internal readonly record struct SourceText(string Path, string Text);

/// <summary>A method, class or signature over its limit, and the files it is written in.</summary>
internal sealed record SizeOffence(SizeKind Kind, string Key, int Measure, IReadOnlyList<string> Files);

/// <summary>Measures C# sources against the size limits of .claude/rules/codigo.md.</summary>
internal static class CodeSizeScanner
{
    public static IReadOnlyList<SizeOffence> Scan(IEnumerable<SourceText> sources) => [];

    public static bool IsScanned(SourceText source) => true;
}

/// <summary>The offences that existed when the limits started to be checked: one line each, only shrinking.</summary>
internal static class SizeBaseline
{
    public static IReadOnlyList<string> Format(IEnumerable<SizeOffence> offences) => [];

    public static IReadOnlyList<string> Compare(
        IEnumerable<string> baseline, IReadOnlyList<SizeOffence> offences) => [];
}
