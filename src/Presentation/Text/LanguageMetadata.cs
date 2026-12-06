using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>
/// Validated metadata of one language. <c>default</c> is not a valid language (<see cref="IsValid"/> is false).
/// <paramref name="Fallback"/> is null when the language declares none; an empty value is an error, never stored here.
/// </summary>
public readonly record struct LanguageMetadata(
    string Code,
    string Name,
    string? Fallback,
    char DecimalSeparator,
    char GroupSeparator,
    IReadOnlyList<string> Genders,
    IReadOnlyList<string> PluralCategories)
{
    public bool IsValid => Code is not null;
}
