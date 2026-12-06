using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>The order in which languages are tried for a key: the language, its fallbacks, then English.</summary>
public static class LanguageChain
{
    public static IReadOnlyList<string> Resolve(string language, IReadOnlyDictionary<string, LanguageMetadata> metadata)
    {
        _ = (language, metadata);
        throw new NotImplementedException();
    }
}
