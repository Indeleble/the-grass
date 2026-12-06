using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>Result of validating the metadata of every installed language.</summary>
public sealed record LanguageMetadataResult(
    IReadOnlyList<LanguageMetadata> Languages,
    IReadOnlyList<TextDiagnostic> Diagnostics)
{
    public bool BlocksStartup => throw new NotImplementedException();
}

/// <summary>Validates <c>language.*</c> entries and the fallback chain (ADR-0027 D9, point 1).</summary>
public sealed class LanguageMetadataValidator
{
    public LanguageMetadataValidator(string baseOrigin)
    {
        _ = baseOrigin;
    }

    public LanguageMetadataResult Validate(IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages)
    {
        throw new NotImplementedException();
    }
}
