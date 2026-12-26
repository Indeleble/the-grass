using TheGrass.Game.Valley;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tests.Time;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Time;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

/// <summary>Story herramientas-de-trazado 027b: when the clock label composes its text again.</summary>
public sealed class ClockTextGateTests
{
    // CA-H027b-1: before the game exists nothing is shown.
    [Fact]
    public void BeforeAttaching_ThereIsNoText() => Assert.Null(new ClockTextGate().TextToShow());

    // CA-H027b-1: the date and the state, from the keys of the catalogue.
    [Theory]
    [InlineData("en", "Day 1, Spring · 06:00\nPaused")]
    [InlineData("es", "Día 1, Primavera · 06:00\nEn pausa")]
    public void TheFirstText_IsTheDateAndTheStateOfTheLanguage(string language, string expected)
    {
        var (gate, _) = AttachedTo(new ClockRig(), language);

        Assert.Equal(expected, gate.TextToShow());
    }

    [Fact]
    public void TheSpeedText_ComesFromTheSpeedKey()
    {
        var rig = new ClockRig();
        var (gate, _) = AttachedTo(rig, "es");
        rig.Resume(ClockRig.FiveTimes);

        Assert.EndsWith("\n5x", gate.TextToShow());
    }

    // CA-H027b-3: the text is not given again while the readout does not change.
    [Fact]
    public void WhileTheReadoutDoesNotChange_ThereIsNoNewText()
    {
        var (gate, _) = AttachedTo(new ClockRig(), "es");
        Assert.NotNull(gate.TextToShow());

        Assert.Null(gate.TextToShow());
        Assert.Null(gate.TextToShow());
    }

    [Fact]
    public void WhenTheReadoutChanges_TheNewTextIsGivenOnce()
    {
        var rig = new ClockRig();
        var (gate, _) = AttachedTo(rig, "es");
        gate.TextToShow();
        rig.Resume(ClockRig.OneTimes);

        Assert.EndsWith("\n1x", gate.TextToShow());
        Assert.Null(gate.TextToShow());
    }

    [Fact]
    public void AttachingAgain_GivesTheTextOfTheNewClock()
    {
        var rig = new ClockRig();
        var (gate, catalogue) = AttachedTo(rig, "es");
        gate.TextToShow();

        gate.Attach(() => rig.Clock.Readout, catalogue);

        Assert.Equal("Día 1, Primavera · 06:00\nEn pausa", gate.TextToShow());
    }

    // CA-H028-1: the same readout, another language (the game may stay paused for ever).
    [Theory]
    [InlineData("en", "es", "Día 1, Primavera · 06:00\nEn pausa")]
    [InlineData("es", "en", "Day 1, Spring · 06:00\nPaused")]
    public void AfterTheLanguageChanges_TheTextIsGivenAgainInTheNewOne(string before, string after, string expected)
    {
        var (gate, catalogue) = AttachedTo(new ClockRig(), before);
        gate.TextToShow();

        catalogue.SelectLanguage(after);

        Assert.Equal(expected, gate.TextToShow());
        // CA-H028-2: once given, nothing changes until the readout or the language do.
        Assert.Null(gate.TextToShow());
    }

    // CA-H028-2: choosing the language already chosen is not a change.
    [Fact]
    public void ChoosingTheSameLanguage_GivesNoNewText()
    {
        var (gate, catalogue) = AttachedTo(new ClockRig(), "es");
        gate.TextToShow();

        catalogue.SelectLanguage("es");

        Assert.Null(gate.TextToShow());
    }

    // Attaching again leaves the previous catalogue behind.
    [Fact]
    public void AfterAttachingAgain_ThePreviousCatalogueNoLongerAsksForANewText()
    {
        var rig = new ClockRig();
        var (gate, previous) = AttachedTo(rig, "es");
        var (_, next) = AttachedTo(rig, "es");
        gate.Attach(() => rig.Clock.Readout, next);
        gate.TextToShow();

        previous.SelectLanguage("en");

        Assert.Null(gate.TextToShow());
    }

    // The label leaving the tree lets go of the catalogue, which outlives it.
    [Fact]
    public void AfterDetaching_ALanguageChangeGivesNoText()
    {
        var (gate, catalogue) = AttachedTo(new ClockRig(), "es");
        gate.TextToShow();

        gate.Detach();
        catalogue.SelectLanguage("en");

        Assert.Null(gate.TextToShow());
    }

    private static (ClockTextGate Gate, ITextCatalogue Catalogue) AttachedTo(ClockRig rig, string language)
    {
        var translated = LocaleData.Base().Translated;
        var metadata = new LanguageMetadataValidator(LocaleData.Origin).Validate(translated);
        var catalogue = new TextCatalogue(translated, [.. metadata.Languages]);
        catalogue.SelectLanguage(language);
        var gate = new ClockTextGate();
        gate.Attach(() => rig.Clock.Readout, catalogue);
        return (gate, catalogue);
    }
}
