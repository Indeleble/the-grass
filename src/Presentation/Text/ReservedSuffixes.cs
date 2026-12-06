using System;

namespace TheGrass.Presentation.Text;

/// <summary>The parameter suffixes the composer reserves for what it generates (ADR-0027 D5).</summary>
internal static class ReservedSuffixes
{
    public const string Gender = "_gender";
    public const string Sex = "_sex";

    public static string GenderOf(string parameter) => parameter + Gender;

    public static string SexOf(string parameter) => parameter + Sex;

    public static bool EndsWithGender(string name) => name.EndsWith(Gender, StringComparison.Ordinal);

    public static bool EndsWithSex(string name) => name.EndsWith(Sex, StringComparison.Ordinal);

    /// <summary>True when <paramref name="name"/> ends with a reserved suffix; the part before it is the stem.</summary>
    public static bool TryGetStem(string name, out string stem)
    {
        var suffix = EndsWithGender(name) ? Gender : EndsWithSex(name) ? Sex : null;
        stem = suffix is null ? name : name[..^suffix.Length];
        return suffix is not null;
    }
}
