using System;
using TheGrass.Presentation.Input;
using Xunit;

namespace TheGrass.Presentation.Tests.Input;

// Non-ASCII input is written with escapes so that no editor can silently normalise the vectors.
public sealed class SeedTextTests
{
    [Theory]
    [InlineData("  valle-1 ")]
    [InlineData("valle-1")]
    [InlineData("\t\r\nvalle-1\n")]
    [InlineData(" valle-1　")]
    public void Normalise_SurroundingWhiteSpace_IsRemoved(string typed) =>
        Assert.Equal("valle-1", SeedText.Normalise(typed));

    [Theory]
    [InlineData("café", "café")]
    [InlineData("Å", "Å")]
    [InlineData("Å", "Å")]
    [InlineData("가", "가")]
    [InlineData("ạ́", "ạ́")]
    [InlineData("क़", "क़")]
    public void Normalise_EquivalentSequences_GiveTheSameNfcText(string nfc, string other)
    {
        Assert.Equal(nfc, SeedText.Normalise(nfc), StringComparer.Ordinal);
        Assert.Equal(nfc, SeedText.Normalise(other), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("ﬁn")]
    [InlineData("valle²")]
    public void Normalise_CompatibilityCharacters_AreKept(string typed) =>
        Assert.Equal(typed, SeedText.Normalise(typed), StringComparer.Ordinal);

    [Theory]
    [InlineData("Valle-1")]
    [InlineData("VALLE 1")]
    [InlineData("valle  del\trío")]
    public void Normalise_CaseAndInnerSpaces_AreKept(string typed) =>
        Assert.Equal(typed, SeedText.Normalise($" {typed} "), StringComparer.Ordinal);

    [Fact]
    public void Normalise_SingleCharacter_IsKept() =>
        Assert.Equal("a", SeedText.Normalise(" a "));

    [Fact]
    public void Normalise_LongText_IsNotShortened()
    {
        var typed = new string('a', 10_000);

        Assert.Equal(typed, SeedText.Normalise(typed));
    }

    [Fact]
    public void Normalise_Null_Throws() =>
        Assert.Throws<ArgumentNullException>("text", () => SeedText.Normalise(null!));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" \t\r\n 　")]
    public void Normalise_NothingLeftAfterTrimming_Throws(string typed) =>
        Assert.Throws<ArgumentException>("text", () => SeedText.Normalise(typed));

    // Built from a char: attribute arguments cannot carry a lone surrogate.
    [Fact]
    public void Normalise_UnpairedSurrogate_Throws()
    {
        var typed = "valle" + '\uD800';

        Assert.ThrowsAny<ArgumentException>(() => SeedText.Normalise(typed));
    }
}
