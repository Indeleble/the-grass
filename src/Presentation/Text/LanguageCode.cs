using System;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>
/// A language code normalised to BCP 47 casing and hyphens, so <c>pt_br</c> and <c>pt-BR</c> are the same
/// language. <c>default</c> is not a code and throws when used.
/// </summary>
public readonly record struct LanguageCode
{
    private const char Separator = '-';
    private const char FolderSeparator = '_';

    // BCP 47 shapes (universal constants): a two-letter subtag is a region, a four-letter one a script.
    private const int RegionLength = 2;
    private const int ScriptLength = 4;

    private readonly string? _value;

    public LanguageCode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        _value = Normalise(value)
            ?? throw new ArgumentException($"'{value}' is not a valid language code.", nameof(value));
    }

    private LanguageCode(string normalised, bool _) => _value = normalised;

    public string Value => _value ?? throw new InvalidOperationException("The default LanguageCode is not a language.");

    public static bool TryCreate(string? value, out LanguageCode code)
    {
        var normalised = value is null ? null : Normalise(value);
        code = normalised is null ? default : new LanguageCode(normalised, true);
        return normalised is not null;
    }

    /// <summary>The code without its last subtag: the region goes before the script, the script before the language.</summary>
    public bool TryGetParent(out LanguageCode parent)
    {
        var cut = Value.LastIndexOf(Separator);
        parent = cut < 0 ? default : new LanguageCode(Value[..cut], true);
        return cut >= 0;
    }

    public override string ToString() => Value;

    private static string? Normalise(string value)
    {
        var subtags = value.Split(Separator, FolderSeparator);
        if (subtags.Any(subtag => subtag.Length == 0 || !subtag.All(char.IsAsciiLetterOrDigit)))
        {
            return null;
        }

        return string.Join(Separator, subtags.Select(Cased));
    }

    private static string Cased(string subtag, int position) => (position, subtag.Length) switch
    {
        ( > 0, RegionLength) => subtag.ToUpperInvariant(),
        ( > 0, ScriptLength) => char.ToUpperInvariant(subtag[0]) + subtag[1..].ToLowerInvariant(),
        _ => subtag.ToLowerInvariant(),
    };
}
