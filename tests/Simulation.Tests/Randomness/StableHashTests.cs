using System.Globalization;
using System.Text;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class StableHashTests
{
    [Fact]
    public void OfText_EmptyText_IsOfficialEmptyVector()
    {
        var hash = StableHash.OfText("");

        Assert.Equal(0xEF46DB3751D8E999UL, hash);
    }

    [Theory]
    [InlineData("partida.fundador")]
    [InlineData("Ñandú, árbol y 🌱")]
    [InlineData("a text whose UTF-8 form is clearly longer than one 32 byte stripe")]
    public void OfText_AnyText_IsSeedZeroHashOfItsUtf8Bytes(string text)
    {
        var hash = StableHash.OfText(text);

        Assert.Equal(HashOfUtf8(text), hash);
    }

    // Long enough to overflow any small stack buffer, with 1 and 3 byte characters.
    [Theory]
    [InlineData(85)]
    [InlineData(86)]
    [InlineData(10_000)]
    public void OfText_LongText_IsSeedZeroHashOfItsUtf8Bytes(int repetitions)
    {
        var text = new StringBuilder().Insert(0, "a€b", repetitions).ToString();

        var hash = StableHash.OfText(text);

        Assert.Equal(HashOfUtf8(text), hash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("es-ES")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    public void OfText_UnderAnyCulture_IsTheSame(string cultureName)
    {
        const string Text = "Título iI 1,5 ß";
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

            var hash = StableHash.OfText(Text);

            Assert.Equal(HashOfUtf8(Text), hash);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void OfText_NfcAndNfdForms_HashDifferently()
    {
        var composed = StableHash.OfText("ñ");

        var decomposed = StableHash.OfText("ñ");

        Assert.NotEqual(composed, decomposed);
    }

    [Theory]
    [InlineData(" valle")]
    [InlineData("valle ")]
    [InlineData("\tvalle\n")]
    public void OfText_BorderWhitespace_IsNotTrimmed(string padded)
    {
        var hash = StableHash.OfText(padded);

        Assert.NotEqual(StableHash.OfText("valle"), hash);
        Assert.Equal(HashOfUtf8(padded), hash);
    }

    private static ulong HashOfUtf8(string text) => XxHash64.Hash(Encoding.UTF8.GetBytes(text), 0);
}
