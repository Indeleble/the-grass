using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>
/// The named values of a phrase. Allowed values: text (a quantity arrives already formatted), <c>int</c>, <c>long</c>
/// and <c>decimal</c> already rounded to the decimals shown. <c>default</c> holds no values.
/// </summary>
public readonly struct TextArguments
{
    private readonly Dictionary<string, object?>? _values;
    private readonly Dictionary<string, object?>? _formatterValues;

    private TextArguments(Dictionary<string, object?> values, Dictionary<string, object?> formatterValues)
    {
        _values = values;
        _formatterValues = formatterValues;
    }

    public IReadOnlyDictionary<string, object?> Values => _values ?? EmptyValues;

    private static Dictionary<string, object?> EmptyValues { get; } = [];

    public static TextArguments Of(params (string Name, object Value)[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        var formatterValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (name, value) in values)
        {
            CheckName(name);
            CheckValue(name, value);
            if (!result.TryAdd(name, value))
            {
                throw new ArgumentException($"The argument '{name}' is given twice.", nameof(values));
            }

            formatterValues[name] = value is string text ? EscapeApostrophes(text) : value;
        }

        return new TextArguments(result, formatterValues);
    }

    // Built once in Of, so composing a phrase copies nothing.
    internal Dictionary<string, object?> ToFormatterArguments() => _formatterValues ?? EmptyValues;

    // The library collapses '' in the whole output, values included, so a text value doubles its apostrophes
    // to come out exactly as given (CA-15: a value is never read as a pattern).
    private static string EscapeApostrophes(string text) => text.Replace("'", "''", StringComparison.Ordinal);

    private static void CheckName(string name)
    {
        if (string.IsNullOrEmpty(name) || !name.All(IsNameCharacter))
        {
            throw new ArgumentException($"'{name}' is not a valid argument name: use lowercase ASCII letters, digits and '_'.", nameof(name));
        }

        if (ReservedSuffixes.EndsWithGender(name) || ReservedSuffixes.EndsWithSex(name))
        {
            throw new ArgumentException($"'{name}' ends with a suffix reserved for what the composer generates.", nameof(name));
        }
    }

    private static void CheckValue(string name, object? value)
    {
        switch (value)
        {
            case string or int or long or decimal:
                return;
            case double or float:
                throw new ArgumentException($"The argument '{name}' is floating point: pass a decimal already rounded to the decimals shown.", nameof(value));
            default:
                throw new ArgumentException($"The argument '{name}' has an unsupported value type.", nameof(value));
        }
    }

    private static bool IsNameCharacter(char character) => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_';
}
