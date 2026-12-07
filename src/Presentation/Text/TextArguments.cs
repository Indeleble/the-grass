using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>
/// The named values of a phrase. Allowed values: text (a quantity arrives already formatted), <c>int</c>, <c>long</c>,
/// <c>decimal</c> already rounded to the decimals shown, <see cref="ContentArgument"/>, <see cref="SettlerArgument"/>
/// and <see cref="SettlerGroupArgument"/> (which delivers <c>count</c>, not its own name). <c>default</c> holds no values.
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

            Deliver(formatterValues, name, value);
        }

        return new TextArguments(result, formatterValues);
    }

    // Built once in Of, so composing a phrase without references or missing values copies nothing.
    internal Dictionary<string, object?> ToFormatterArguments() => _formatterValues ?? EmptyValues;

    internal TextArguments With(IReadOnlyDictionary<string, object?> extra)
    {
        var formatterValues = new Dictionary<string, object?>(ToFormatterArguments(), StringComparer.Ordinal);
        foreach (var (name, value) in extra)
        {
            formatterValues[name] = value;
        }

        return new TextArguments(_values ?? EmptyValues, formatterValues);
    }

    // The library collapses '' in the whole output, values included, so a text value doubles its apostrophes
    // to come out exactly as given (CA-15: a value is never read as a pattern).
    internal static string EscapeApostrophes(string text) => text.Replace("'", "''", StringComparison.Ordinal);

    // A content reference delivers nothing here: its name depends on the language (see AgreementArguments).
    private static void Deliver(Dictionary<string, object?> formatterValues, string name, object value)
    {
        switch (value)
        {
            case SettlerArgument settler:
                formatterValues[name] = EscapeApostrophes(settler.Name);
                formatterValues[ReservedSuffixes.SexOf(name)] = settler.SexValue;
                break;
            case SettlerGroupArgument group:
                AddCount(formatterValues, group.Count);
                break;
            case ContentArgument:
                break;
            case string text:
                AddValue(formatterValues, name, EscapeApostrophes(text));
                break;
            default:
                AddValue(formatterValues, name, value);
                break;
        }
    }

    private static void AddValue(Dictionary<string, object?> formatterValues, string name, object value)
    {
        if (name == AgreementArguments.Count)
        {
            AddCount(formatterValues, value);
        }
        else
        {
            formatterValues[name] = value;
        }
    }

    private static void AddCount(Dictionary<string, object?> formatterValues, object count)
    {
        if (!formatterValues.TryAdd(AgreementArguments.Count, count))
        {
            throw new ArgumentException("A phrase takes one 'count': a settler group delivers it.", nameof(count));
        }
    }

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
            case string or int or long or decimal or ContentArgument or SettlerArgument or SettlerGroupArgument:
                return;
            case double or float:
                throw new ArgumentException($"The argument '{name}' is floating point: pass a decimal already rounded to the decimals shown.", nameof(value));
            default:
                throw new ArgumentException($"The argument '{name}' has an unsupported value type.", nameof(value));
        }
    }

    private static bool IsNameCharacter(char character) => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_';
}
