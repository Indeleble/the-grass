using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>Joins the diagnostics of every source into one report per mod, without reading files.</summary>
/// <param name="baseOrigin">The origin of the base game, which never gets a report.</param>
/// <param name="loadOrder">Every origin in load order (ADR-0021 D5).</param>
public sealed class ModTextReportBuilder(string baseOrigin, IReadOnlyList<string> loadOrder)
{
    private readonly List<ModTextIssue> _issues = [];

    public ModTextReportBuilder Add(IEnumerable<ModTextIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        _issues.AddRange(issues.Where(BelongsToAMod));
        return this;
    }

    public ModTextReportBuilder Add(IEnumerable<TextDiagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);
        return Add(diagnostics.Select(diagnostic => new ModTextIssue(
            diagnostic.Origin,
            diagnostic.Severity,
            diagnostic.Kind.ToString(),
            diagnostic.File,
            diagnostic.Line,
            diagnostic.Key,
            diagnostic.Detail)));
    }

    public ModTextReport Build()
    {
        var sections = _issues
            .Distinct()
            .GroupBy(issue => issue.Origin, StringComparer.Ordinal)
            .OrderBy(group => LoadPosition(group.Key))
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new ModTextSection(
                group.Key,
                OfSeverity(group, TextSeverity.Error),
                OfSeverity(group, TextSeverity.Warning)))
            .ToArray();
        return new ModTextReport(Array.AsReadOnly(sections));
    }

    private static ReadOnlyCollection<ModTextIssue> OfSeverity(IEnumerable<ModTextIssue> issues, TextSeverity severity) =>
        Array.AsReadOnly(issues.Where(issue => issue.Severity == severity).ToArray());

    // Runtime diagnostics of the catalogue have an empty origin: there is no mod row to put them on.
    private bool BelongsToAMod(ModTextIssue issue) =>
        issue.Origin.Length > 0 && !string.Equals(issue.Origin, baseOrigin, StringComparison.Ordinal);

    // An origin missing from the load order is still reported, after the known ones, rather than lost.
    private int LoadPosition(string origin)
    {
        for (var position = 0; position < loadOrder.Count; position++)
        {
            if (string.Equals(loadOrder[position], origin, StringComparison.Ordinal))
            {
                return position;
            }
        }

        return int.MaxValue;
    }
}
