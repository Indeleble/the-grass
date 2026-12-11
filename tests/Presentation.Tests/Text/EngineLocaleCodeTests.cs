using System;
using TheGrass.Game.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class EngineLocaleCodeTests
{
    [Theory]
    [InlineData("es", "es")]
    [InlineData("pt-BR", "pt_BR")]
    [InlineData("pt_br", "pt_BR")]
    [InlineData("zh-Hans-CN", "zh_Hans_CN")]
    public void ToEngine_UsesTheUnderscoreOfTheEngine(string language, string expected) =>
        Assert.Equal(expected, EngineLocaleCode.ToEngine(language));

    [Theory]
    [InlineData("es", "es")]
    [InlineData("pt_BR", "pt-BR")]
    [InlineData("zh_Hans_CN", "zh-Hans-CN")]
    public void FromEngine_UsesTheFormOfDotNet(string locale, string expected) =>
        Assert.Equal(expected, EngineLocaleCode.FromEngine(locale));

    [Theory]
    [InlineData("")]
    [InlineData("pt-")]
    [InlineData("es ES")]
    public void SomethingThatIsNotACode_IsRejected(string value)
    {
        Assert.Throws<ArgumentException>(() => EngineLocaleCode.ToEngine(value));
        Assert.Throws<ArgumentException>(() => EngineLocaleCode.FromEngine(value));
    }
}
