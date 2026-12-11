using System;

namespace TheGrass.Presentation.Text;

/// <summary>
/// A phrase kept as its key and its values, never as text, so that it can be written again in whatever
/// language is in use (ADR-0027 D10). View models that outlive a language change hold these.
/// </summary>
public sealed class RecomposableText
{
    private readonly TextKey _key;
    private readonly TextArguments _arguments;

    public RecomposableText(TextKey key, TextArguments arguments = default)
    {
        if (key == default)
        {
            throw new ArgumentException("A recomposable text needs a key.", nameof(key));
        }

        _key = key;
        _arguments = arguments;
    }

    public string Recompose(ITextCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        return catalogue.Format(_key, _arguments);
    }
}
