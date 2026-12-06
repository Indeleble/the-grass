using System;
using System.Globalization;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class TextCultureTests
{
    [Theory]
    [InlineData("pt_BR", "pt-BR")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("en", "en")]
    [InlineData("es", "es")]
    public void Ca04_TheFolderCodeIsNormalisedToBcp47(string folderCode, string expectedName)
    {
        var culture = TextCulture.Create(folderCode, '.', ',');

        Assert.Equal(expectedName, culture.Name);
        Assert.False(culture.UseUserOverride);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pt BR")]
    [InlineData("pt.BR")]
    [InlineData("ñ")]
    [InlineData("../en")]
    public void Ca04_AnInvalidFolderCode_Throws(string folderCode)
    {
        Assert.Throws<ArgumentException>(() => TextCulture.Create(folderCode, '.', ','));
    }

    [Fact]
    public void TheNumberFormatUsesTheSeparatorsOfTheLanguageAndTheInvariantRest()
    {
        var culture = TextCulture.Create("es", ',', '.');

        Assert.Equal(",", culture.NumberFormat.NumberDecimalSeparator);
        Assert.Equal(".", culture.NumberFormat.NumberGroupSeparator);
        Assert.Equal(CultureInfo.InvariantCulture.NumberFormat.NegativeSign, culture.NumberFormat.NegativeSign);
        Assert.Equal(CultureInfo.InvariantCulture.NumberFormat.NumberGroupSizes, culture.NumberFormat.NumberGroupSizes);
    }

    [Fact]
    public void TheMachineCultureNeverLeaksIntoTheNumberFormat()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var culture = TextCulture.Create("en", '.', ',');

            Assert.Equal(".", culture.NumberFormat.NumberDecimalSeparator);
            Assert.Equal(",", culture.NumberFormat.NumberGroupSeparator);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
