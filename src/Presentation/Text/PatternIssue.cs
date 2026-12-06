using System.Globalization;

namespace TheGrass.Presentation.Text;

/// <summary>Why a translated pattern was rejected (technical identifiers, English only: ADR-0026).</summary>
public enum PatternIssueKind
{
    UnbalancedBraces,
    InvalidParameterName,
    UnsupportedConstruct,
    UnsupportedNumberStyle,
    UnsupportedExtension,
    InvalidPluralKey,
    MissingOther,
    PoundInPlural,
    Unparseable,
}

/// <summary>Where a pattern comes from: the catalogue file, the line of the entry and its key.</summary>
public sealed record PatternSource(string File, int Line, string Key);

/// <summary>One problem found in a pattern. Position is the offset inside the text level where it was found.</summary>
public sealed record PatternIssue(PatternSource Source, PatternIssueKind Kind, int Position, string Text)
{
    public string Describe() => string.Create(
        CultureInfo.InvariantCulture,
        $"{Source.File}:{Source.Line}: entry '{Source.Key}': {Kind} at {Position} ('{Text}')");
}
