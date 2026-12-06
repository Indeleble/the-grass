using System;
using System.Collections.Generic;
using System.Globalization;
using Jeffijoe.MessageFormat;
using Jeffijoe.MessageFormat.Formatting;
using Jeffijoe.MessageFormat.Parsing;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

// Characterisation of MessageFormat 8.0.0: the composition layer (story 007) must catch every one of these.
public class MessageFormatExceptionsTests
{
    private static readonly CultureInfo English = new("en", useUserOverride: false);

    private readonly MessageFormatter _formatter = new(useCache: true);

    [Fact]
    public void MissingParameter_ThrowsVariableNotFound()
    {
        Assert.Throws<VariableNotFoundException>(() => Compose("{x}", new Dictionary<string, object?>()));
    }

    [Fact]
    public void PluralWithoutMatchingBranchAndNoOther_ThrowsMessageFormatterException()
    {
        var thrown = Assert.Throws<MessageFormatterException>(() => Compose("{n, plural, one {a}}", Args("n", 5)));

        Assert.Equal(typeof(MessageFormatterException), thrown.GetType());
    }

    [Fact]
    public void StringValueInPlural_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => Compose("{n, plural, one {a} other {b}}", Args("n", "many")));
    }

    [Fact]
    public void UnknownFormatterType_ThrowsFormatterNotFound()
    {
        Assert.Throws<FormatterNotFoundException>(() => Compose("{x, foo}", Args("x", 1)));
    }

    [Fact]
    public void UnknownNumberStyle_ThrowsUnsupportedFormatStyle()
    {
        Assert.Throws<UnsupportedFormatStyleException>(() => Compose("{x, number, foo}", Args("x", 1)));
    }

    [Fact]
    public void UnbalancedBraces_ThrowsUnbalancedBraces()
    {
        Assert.Throws<UnbalancedBracesException>(() => Compose("{x", Args("x", 1)));
    }

    [Fact]
    public void EveryLibraryException_DerivesFromMessageFormatterException()
    {
        Assert.True(typeof(MessageFormatterException).IsAssignableFrom(typeof(VariableNotFoundException)));
        Assert.True(typeof(MessageFormatterException).IsAssignableFrom(typeof(FormatterNotFoundException)));
        Assert.True(typeof(MessageFormatterException).IsAssignableFrom(typeof(UnsupportedFormatStyleException)));
        Assert.True(typeof(MessageFormatterException).IsAssignableFrom(typeof(UnbalancedBracesException)));
    }

    [Fact]
    public void MessageFormatterException_IsNotAFormatException()
    {
        Assert.False(typeof(FormatException).IsAssignableFrom(typeof(MessageFormatterException)));
    }

    private string Compose(string pattern, Dictionary<string, object?> args) =>
        _formatter.FormatMessage(pattern, args, English);

    private static Dictionary<string, object?> Args(string name, object value) => new() { [name] = value };
}
