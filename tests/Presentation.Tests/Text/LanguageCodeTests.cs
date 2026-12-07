using System;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class LanguageCodeTests
{
    [Theory]
    [InlineData("en", "en")]
    [InlineData("ES", "es")]
    [InlineData("pt_br", "pt-BR")]
    [InlineData("pt_BR", "pt-BR")]
    [InlineData("Pt-bR", "pt-BR")]
    [InlineData("es_MX", "es-MX")]
    [InlineData("es-419", "es-419")]
    [InlineData("ZH_hans_cn", "zh-Hans-CN")]
    public void Code_IsNormalisedToBcp47(string written, string expected)
    {
        Assert.Equal(expected, new LanguageCode(written).Value);
        Assert.Equal(expected, new LanguageCode(written).ToString());
    }

    [Fact]
    public void Ca04_UnderscoreAndHyphen_AreTheSameCode()
    {
        Assert.Equal(new LanguageCode("pt_BR"), new LanguageCode("pt-br"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("es MX")]
    [InlineData("es.UTF-8")]
    [InlineData("españa")]
    [InlineData("-")]
    [InlineData("es-")]
    [InlineData("_es")]
    [InlineData("pt__BR")]
    public void InvalidCode_Throws(string written)
    {
        Assert.Throws<ArgumentException>(() => new LanguageCode(written));
        Assert.False(LanguageCode.TryCreate(written, out _));
    }

    [Fact]
    public void NullCode_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new LanguageCode(null!));
        Assert.False(LanguageCode.TryCreate(null, out _));
    }

    [Fact]
    public void TryCreate_WithAValidCode_GivesTheNormalisedCode()
    {
        Assert.True(LanguageCode.TryCreate("pt_br", out var code));
        Assert.Equal("pt-BR", code.Value);
    }

    [Fact]
    public void DefaultCode_ThrowsWhenUsed()
    {
        Assert.Throws<InvalidOperationException>(() => default(LanguageCode).Value);
        Assert.Throws<InvalidOperationException>(() => default(LanguageCode).ToString());
    }
}
