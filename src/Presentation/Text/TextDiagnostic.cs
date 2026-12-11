using System.Globalization;

namespace TheGrass.Presentation.Text;

/// <summary>What a text diagnostic is about (technical identifiers, English only: ADR-0026).</summary>
public enum TextDiagnosticKind
{
    MissingName,
    InvalidDecimalSeparator,
    InvalidGroupSeparator,
    EqualSeparators,
    InvalidGenders,
    InvalidPluralCategories,
    EmptyFallback,
    FallbackNotInstalled,
    FallbackCycle,
    InvalidPattern,
    UnknownParameter,
    ReservedSuffix,
    UndeclaredPluralCategory,
    DuplicateBranch,
    InvalidGenderValue,
    GenderNotAllowed,
    MissingGender,
    InvalidGenderBranch,
    InvalidSexBranch,
    MissingEnglishName,
    MissingTranslation,
    MissingKey,
    CompositionFailed,
    SubscriberFailed,
}

/// <summary>An error drops the entry (mod) or blocks the start (base game); a warning only informs.</summary>
public enum TextSeverity
{
    Error,
    Warning,
}

/// <summary>
/// One problem found while validating texts. <paramref name="BlocksStartup"/> is true when the origin is the
/// base game (ADR-0027 D9); a mod problem only drops the affected language or contribution.
/// </summary>
public sealed record TextDiagnostic(
    TextDiagnosticKind Kind,
    string Origin,
    string File,
    int Line,
    string Key,
    string Detail,
    bool BlocksStartup,
    TextSeverity Severity = TextSeverity.Error)
{
    public string Describe() => string.Create(
        CultureInfo.InvariantCulture,
        $"{File}:{Line}: entry '{Key}' ({Origin}): {Kind}: {Detail}");
}
