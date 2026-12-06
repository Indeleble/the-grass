using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Content.Locale;

/// <summary>The merged texts of every language and what was found on the way.</summary>
/// <param name="Languages">Entries per language, each list sorted by key in ordinal order. A language without entries is not here.</param>
/// <param name="Notices">Errors and warnings, in layer, language and file order.</param>
public sealed record LocaleSet(
    IReadOnlyDictionary<string, IReadOnlyList<PoEntry>> Languages,
    IReadOnlyList<LocaleNotice> Notices)
{
    public bool HasErrors => Notices.Any(notice => notice.IsError);
}
