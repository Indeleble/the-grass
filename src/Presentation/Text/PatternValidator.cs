using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>Checks a translated pattern against the ICU subset of ADR-0027 D4.</summary>
public sealed class PatternValidator
{
    public IReadOnlyList<PatternIssue> Validate(PatternSource source, string pattern) =>
        throw new NotImplementedException();
}
