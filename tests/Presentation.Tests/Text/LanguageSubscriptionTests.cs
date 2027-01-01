using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>Story textos-traducibles 028b: a listener of the language that can let go of the catalogue.</summary>
public sealed class LanguageSubscriptionTests
{
    // CA-H028b-1
    [Fact]
    public void AChangeOfLanguage_RunsTheAction()
    {
        var catalogue = SpanishCatalogue();
        var heard = 0;
        using var subscription = new LanguageSubscription(catalogue, () => heard++);

        catalogue.SelectLanguage("en");

        Assert.Equal(1, heard);
    }

    // CA-H028b-2: the catalogue outlives its listeners.
    [Fact]
    public void AfterDisposing_AChangeOfLanguageIsNotHeard()
    {
        var catalogue = SpanishCatalogue();
        var heard = 0;
        var subscription = new LanguageSubscription(catalogue, () => heard++);
        catalogue.SelectLanguage("en");

        subscription.Dispose();
        subscription.Dispose();
        catalogue.SelectLanguage("es");

        Assert.Equal(1, heard);
    }

    private static TextCatalogue SpanishCatalogue()
    {
        var translated = LocaleData.Base().Translated;
        var metadata = new LanguageMetadataValidator(LocaleData.Origin).Validate(translated);
        var catalogue = new TextCatalogue(translated, [.. metadata.Languages]);
        catalogue.SelectLanguage("es");
        return catalogue;
    }
}
