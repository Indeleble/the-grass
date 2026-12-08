using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>
/// One text failure of an origin. <paramref name="Kind"/> is a technical identifier and <paramref name="Detail"/>
/// is English: neither is translated (ADR-0026 R8). <paramref name="Line"/> is 0 when no line applies.
/// </summary>
/// <remarks>The game layer builds these from the notices of the content layer, which Presentation never sees (ADR-0027 D7).</remarks>
public sealed record ModTextIssue(
    string Origin,
    TextSeverity Severity,
    string Kind,
    string File,
    int Line,
    string Key,
    string Detail);

/// <summary>The text failures of one mod.</summary>
public sealed record ModTextSection(string Origin, IReadOnlyList<ModTextIssue> Errors, IReadOnlyList<ModTextIssue> Warnings)
{
    /// <summary>The number the mod manager shows; its sentence comes from the language files, not from here.</summary>
    public int FailureCount => Errors.Count + Warnings.Count;
}

/// <summary>The text failures of every mod that has any, in load order. <c>default</c> is an empty report.</summary>
public readonly struct ModTextReport
{
    private readonly IReadOnlyList<ModTextSection>? _mods;

    internal ModTextReport(IReadOnlyList<ModTextSection> mods) => _mods = mods;

    public IReadOnlyList<ModTextSection> Mods => _mods ?? [];
}
