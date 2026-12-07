using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class QuantityFormatterTests
{
    // Test set: the admitted symbols will come from data/ with the resources and units content.
    private static readonly HashSet<string> Symbols = new(StringComparer.Ordinal) { "m", "m²", "m³", "kg", "L" };

    private static readonly TextKey Pieces = new("units.pieces");
    private static readonly TextKey Days = new("units.days");

    [Theory]
    [InlineData("es", "12", "m", 0, "12 m")]
    [InlineData("es", "3.5", "kg", 1, "3.5 kg")]
    [InlineData("en", "40", "L", 0, "40 L")]
    [InlineData("en", "8", "m³", 0, "8 m³")]
    [InlineData("en", "2", "m²", 2, "2.00 m²")]
    [InlineData("es", "1234.5", "kg", 1, "1,234.5 kg")]
    [InlineData("es", "1000000", "L", 0, "1,000,000 L")]
    [InlineData("en", "-3.5", "m", 1, "-3.5 m")]
    public void Ca19_AQuantityKeepsItsSymbolAfterANonBreakingSpace(
        string language, string value, string unit, int decimals, string expected)
    {
        var quantity = new Quantity(Number(value), unit, decimals);

        Assert.Equal(expected, Formatter(language).Format(quantity));
    }

    [Theory]
    [InlineData("3.45", 1, "3.5")]
    [InlineData("3.44", 1, "3.4")]
    [InlineData("2.5", 0, "3")]
    [InlineData("-2.5", 0, "-3")]
    [InlineData("-0.04", 1, "0.0")]
    [InlineData("3", 1, "3.0")]
    public void Ca19_TheValueIsRoundedToTheDecimalsShown(string value, int decimals, string shown)
    {
        var quantity = new Quantity(Number(value), "m", decimals);

        Assert.Equal(shown + " m", Formatter("en").Format(quantity));
    }

    [Fact]
    public void Ca19_TheSeparatorsAreThoseOfTheLanguageNeverOfTheMachine()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        try
        {
            Assert.Equal("1,234.5 kg", Formatter("es").Format(new Quantity(1234.5m, "kg", 1)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Ca19_TheSeparatorsFollowTheLanguageOfTheCatalogue()
    {
        var catalogue = Catalogue("en");
        var formatter = new QuantityFormatter(catalogue, Languages(), Symbols);
        var quantity = new Quantity(1234.5m, "m", 1);
        Assert.Equal("1,234.5 m", formatter.Format(quantity));

        catalogue.SelectLanguage("xx");

        Assert.Equal("1.234,5 m", formatter.Format(quantity));
    }

    [Fact]
    public void Ca19_AFormattedQuantityIsInsertedInAPhraseAsItIs()
    {
        var catalogue = Catalogue("en");
        var formatter = new QuantityFormatter(catalogue, Languages(), Symbols);
        var amount = formatter.Format(new Quantity(8, "m³", 0));

        var text = catalogue.Format(new TextKey("ui.dug"), TextArguments.Of(("amount", amount)));

        Assert.Equal("Dug 8 m³", text);
    }

    [Theory]
    [InlineData("es", "1", 0, "1 pieza")]
    [InlineData("es", "3", 0, "3 piezas")]
    [InlineData("en", "1", 0, "1 piece")]
    [InlineData("en", "3", 0, "3 pieces")]
    [InlineData("en", "1.0", 0, "1 piece")]
    [InlineData("en", "0.5", 0, "1 piece")]
    [InlineData("en", "1.4", 0, "1 piece")]
    [InlineData("en", "1.5", 0, "2 pieces")]
    [InlineData("es", "1234", 0, "1,234 piezas")]
    [InlineData("en", "3.45", 1, "3.5 pieces")]
    public void NonSiUnit_IsAPluralKeyChosenWithTheRoundedValue(string language, string value, int decimals, string expected)
    {
        Assert.Equal(expected, Formatter(language).FormatCounted(Pieces, Number(value), decimals));
    }

    [Theory]
    [InlineData(1, "1 día")]
    [InlineData(3, "3 días")]
    public void NonSiUnit_DaysArePluralToo(int value, string expected)
    {
        Assert.Equal(expected, Formatter("es").FormatCounted(Days, value, 0));
    }

    [Theory]
    [InlineData("ft")]
    [InlineData("lb")]
    [InlineData("M")]
    [InlineData("pieces")]
    public void Types_ASymbolOutsideTheAdmittedSetIsRejected(string unit)
    {
        var formatter = Formatter("en");

        Assert.Throws<ArgumentException>(() => formatter.Format(new Quantity(1, unit, 0)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Types_AQuantityNeedsASymbol(string? unit)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Quantity(1, unit!, 0));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(29)]
    public void Types_TheDecimalsShownAreWithinWhatADecimalHolds(int decimals)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(1, "m", decimals));
        Assert.Throws<ArgumentOutOfRangeException>(() => Formatter("en").FormatCounted(Pieces, 1, decimals));
    }

    [Fact]
    public void Types_TheValuesAreKept()
    {
        var quantity = new Quantity(3.45m, "kg", 1);

        Assert.Equal((3.45m, "kg", 1), (quantity.Value, quantity.UnitSymbol, quantity.Decimals));
    }

    private static decimal Number(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static QuantityFormatter Formatter(string language) => new(Catalogue(language), Languages(), Symbols);

    // 'xx' is a test language with the opposite separators, to tell whose they are.
    private static LanguageMetadata[] Languages() =>
        [Meta("en", '.', ','), Meta("es", '.', ','), Meta("xx", ',', '.')];

    private static TextCatalogue Catalogue(string language)
    {
        var catalogue = new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>>
            {
                ["en"] = Entries(
                    (Pieces.Value, "{count, plural, one {{count, number} piece} other {{count, number} pieces}}"),
                    (Days.Value, "{count, plural, one {{count, number} day} other {{count, number} days}}"),
                    ("ui.dug", "Dug {amount}")),
                ["es"] = Entries(
                    (Pieces.Value, "{count, plural, one {{count, number} pieza} other {{count, number} piezas}}"),
                    (Days.Value, "{count, plural, one {{count, number} día} other {{count, number} días}}")),
            },
            Languages());
        catalogue.SelectLanguage(language);
        return catalogue;
    }

    private static TextEntry[] Entries(params (string Key, string Text)[] entries) =>
        [.. entries.Select(entry => new TextEntry(entry.Key, entry.Text, "base", "x.po", 1))];

    private static LanguageMetadata Meta(string code, char decimalSeparator, char groupSeparator) =>
        new(code, code, null, decimalSeparator, groupSeparator, ["none"], ["one", "other"]);
}
