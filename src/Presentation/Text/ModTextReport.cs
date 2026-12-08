using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>One text failure of an origin. <paramref name="Line"/> is 0 when the failure is not tied to a line.</summary>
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
    public int FailureCount => throw new NotImplementedException();
}

/// <summary>The text failures of every mod.</summary>
public readonly struct ModTextReport
{
    public IReadOnlyList<ModTextSection> Mods => throw new NotImplementedException();
}
