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
