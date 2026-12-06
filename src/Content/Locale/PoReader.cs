using System;

namespace TheGrass.Content.Locale;

/// <summary>Reads the subset of PO that ADR-0027 D3 admits and validates only its form.</summary>
/// <remarks>One reader per origin: it remembers the keys it has seen, so a key repeated in two files of the same origin is an error.</remarks>
public sealed class PoReader
{
    /// <param name="origin">The layer the files belong to.</param>
    /// <param name="language">The language folder the files are in; the header must say the same.</param>
    public PoReader(string origin, string language)
    {
        throw new NotImplementedException();
    }

    public PoReadResult Read(string file, string text)
    {
        throw new NotImplementedException();
    }
}
