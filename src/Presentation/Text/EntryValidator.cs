using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>Result of validating the meaning of every entry (ADR-0027 D9, points 2 to 6).</summary>
public sealed record EntryValidationResult(
    IReadOnlyList<TextDiagnostic> Diagnostics,
    IReadOnlySet<(string Language, string Key)> Discarded)
{
    public bool BlocksStartup => Diagnostics.Any(diagnostic => diagnostic.BlocksStartup);
}

/// <summary>
/// Validates patterns, holes, plurals, genders and sex. <paramref name="signatures"/> maps a text key to the kind of
/// each of its parameters; a parameter not listed is plain.
/// </summary>
public sealed class EntryValidator(
    string baseOrigin,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, ParameterKind>> signatures)
{
    public EntryValidationResult Validate(
        IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages,
        IReadOnlyList<LanguageMetadata> metadata)
    {
        _ = (baseOrigin, signatures, languages, metadata);
        throw new NotImplementedException();
    }
}
