namespace TheGrass.Content.Locale;

/// <summary>What a notice is about. Only 'FormError' is an error; the others are warnings.</summary>
public enum LocaleNoticeKind
{
    /// <summary>The reader found a form error: the whole origin is left out of the merge.</summary>
    FormError,

    /// <summary>A language folder without 'language.po': the language is not offered.</summary>
    LanguageWithoutLanguageFile,

    /// <summary>A later origin changed a name and kept the gender of an earlier one (ADR-0027 N7).</summary>
    InheritedGender,
}

/// <summary>A diagnostic tied to the origin that caused it, so the mod manager can show it on the mod's row.</summary>
public sealed record LocaleNotice(string Origin, LocaleNoticeKind Kind, ContentError Detail)
{
    public bool IsError => Kind == LocaleNoticeKind.FormError;
}
