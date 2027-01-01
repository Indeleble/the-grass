using System;

namespace TheGrass.Presentation.Text;

/// <summary>
/// A listener of the changes of language until it is disposed. The catalogue outlives the screens that show its
/// texts, so each one has to let go of it when it leaves (story textos-traducibles 028b).
/// </summary>
public sealed class LanguageSubscription : IDisposable
{
    private readonly ITextCatalogue _catalogue;
    private readonly Action _onChange;

    public LanguageSubscription(ITextCatalogue catalogue, Action onChange)
    {
        (_catalogue, _onChange) = (catalogue, onChange);
        catalogue.LanguageChanged += onChange;
    }

    public void Dispose() => _catalogue.LanguageChanged -= _onChange;
}
