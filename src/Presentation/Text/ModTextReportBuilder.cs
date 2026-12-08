using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>Joins the diagnostics of every source into one report per mod.</summary>
public sealed class ModTextReportBuilder(string baseOrigin, IReadOnlyList<string> loadOrder)
{
    public ModTextReportBuilder Add(IEnumerable<ModTextIssue> issues) => throw new NotImplementedException();

    public ModTextReportBuilder Add(IEnumerable<TextDiagnostic> diagnostics) => throw new NotImplementedException();

    public ModTextReport Build() => throw new NotImplementedException($"{baseOrigin} {loadOrder.Count}");
}
