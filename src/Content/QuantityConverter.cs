using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Content;

/// <summary>Converts the numbers of one file into exact amounts from their text (ADR-0004, D4).</summary>
/// <remarks>
/// Fields are given as JSON pointers; an element of a list is written in the unit of the list. A time is
/// only read if the schema of the document says with "x-flow" whether it is a duration or a rate. Asking
/// for a field that is not in the file, whose name carries the unit of another magnitude, or as what its
/// schema does not mark it, is a bug of the caller and throws.
/// </remarks>
public sealed class QuantityConverter(string file, JsoncDocument document)
{
    private const string WorldSuffix = "_world";

    // Minimum units of ADR-0004 in one unit written in data/: universal constants, not balance.
    private static readonly Unit[] VolumeUnits = [new("_m3", 1_000_000)];
    private static readonly Unit[] WaterUnits = [new("_l", 10), new("_m3", 10_000)];
    private static readonly Unit[] MassUnits = [new("_kg", 1_000)];

    // Of a time, the schema says whether it is a rate: its name is not asked.
    private static readonly Unit[] DurationUnits =
        [new("_s", 1_000, MayBeQuotient: false), new("_h", 3_600_000, MayBeQuotient: false)];

    // Game days are counted whole.
    private static readonly Unit[] GameDayUnits = [new("_days", 1, MayBeQuotient: false)];

    // Symbols of what data/ measures: one of them right before the unit of an amount makes the name a
    // quotient, as in "_kg_m3". Universal constants, not balance.
    private static readonly string[] UnitSymbols =
        ["m", "m2", "m3", "mm", "cm", "km", "l", "g", "kg", "j", "kj", "w", "kw", "unit", "deg"];

    private readonly FileReport _report = new(file, document);

    public bool TryVolume(string jsonPointer, out Volume volume, [NotNullWhen(false)] out ContentError? error)
    {
        var converted = TryAmount(jsonPointer, VolumeUnits, out var amount, out error);
        volume = new Volume(amount);
        return converted;
    }

    public bool TryWater(string jsonPointer, out WaterVolume water, [NotNullWhen(false)] out ContentError? error)
    {
        var converted = TryAmount(jsonPointer, WaterUnits, out var amount, out error);
        water = new WaterVolume(amount);
        return converted;
    }

    public bool TryMass(string jsonPointer, out Mass mass, [NotNullWhen(false)] out ContentError? error)
    {
        var converted = TryAmount(jsonPointer, MassUnits, out var amount, out error);
        mass = new Mass(amount);
        return converted;
    }

    /// <param name="unitsPerMetre">How many of the unit the simulation stores the length in make a metre.</param>
    public bool TryLength(
        string jsonPointer, int unitsPerMetre, out int length, [NotNullWhen(false)] out ContentError? error)
    {
        var converted = TryAmount(jsonPointer, [new("_m", unitsPerMetre)], out var amount, out error);
        var fits = amount is >= int.MinValue and <= int.MaxValue;
        length = fits ? (int)amount : 0;
        return converted && Succeeded(jsonPointer, fits ? null : ErrorMessages.AmountOutOfRange, out error);
    }

    public bool TryDuration(string jsonPointer, out Duration duration, [NotNullWhen(false)] out ContentError? error)
    {
        DemandMark(jsonPointer, new FlowMarks(Rate: false, Duration: true));
        var converted = TryAmount(jsonPointer, DurationUnits, out var amount, out error);
        duration = new Duration(amount);
        return converted;
    }

    /// <summary>A rate, exact, in the units it is written in.</summary>
    public bool TryRate(string jsonPointer, out Ratio rate, [NotNullWhen(false)] out ContentError? error)
    {
        DemandMark(jsonPointer, new FlowMarks(Rate: true, Duration: false));
        return TryExactNumber(jsonPointer, out rate, out error);
    }

    private bool TryExactNumber(string jsonPointer, out Ratio rate, [NotNullWhen(false)] out ContentError? error)
    {
        rate = default;
        var reason = NumberText(_report.NodeAt(jsonPointer)) is { } number
            ? ReadExactRatio(number, out rate)
            : ErrorMessages.NotANumber;
        return Succeeded(jsonPointer, reason, out error);
    }

    /// <summary>A rate per game day, which the calendar factor does not scale ("x-clock").</summary>
    public bool TryRatePerGameDay(string jsonPointer, out Ratio rate, [NotNullWhen(false)] out ContentError? error)
    {
        DemandMark(jsonPointer, new FlowMarks(Rate: true, Duration: false, GameDay: true));
        return TryExactNumber(jsonPointer, out rate, out error);
    }

    /// <summary>A whole number of game days, which the calendar factor does not scale ("x-clock").</summary>
    public bool TryGameDays(string jsonPointer, out long days, [NotNullWhen(false)] out ContentError? error)
    {
        DemandMark(jsonPointer, new FlowMarks(Rate: false, Duration: true, GameDay: true));
        return TryAmount(jsonPointer, GameDayUnits, out days, out error);
    }

    /// <summary>A factor is written as a decimal number or as a text "n/d".</summary>
    public bool TryFactor(string jsonPointer, out Ratio factor, [NotNullWhen(false)] out ContentError? error)
    {
        factor = default;
        var node = _report.NodeAt(jsonPointer);
        var reason = NumberText(node) is { } number ? ReadExactRatio(number, out factor) : ReadFraction(node, out factor);
        return Succeeded(jsonPointer, reason, out error);
    }

    /// <summary>For real parameters, which are not conserved amounts.</summary>
    public bool TryReal(string jsonPointer, out double real, [NotNullWhen(false)] out ContentError? error)
    {
        var number = NumberText(_report.NodeAt(jsonPointer));
        real = number is null ? 0 : double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);
        return Succeeded(jsonPointer, number is null ? ErrorMessages.NotANumber : null, out error);
    }

    private bool TryAmount(string jsonPointer, Unit[] units, out long amount, [NotNullWhen(false)] out ContentError? error)
    {
        var minimumUnits = MinimumUnitsPerWritten(jsonPointer, units);
        amount = 0;
        var reason = NumberText(_report.NodeAt(jsonPointer)) is { } number
            ? ReadAmount(number, minimumUnits, out amount)
            : ErrorMessages.NotANumber;
        return Succeeded(jsonPointer, reason, out error);
    }

    private bool Succeeded(string jsonPointer, string? reason, [NotNullWhen(false)] out ContentError? error)
    {
        error = reason is null ? null : _report.At(jsonPointer, reason);
        return error is null;
    }

    private void DemandMark(string jsonPointer, FlowMarks demanded)
    {
        var marks = document.Schema is { } schema
            ? SchemaConventions.MarksAt(schema, document, NamePointer(jsonPointer), jsonPointer)
            : default;
        if (marks != demanded)
        {
            var sameKind = marks.Rate == demanded.Rate && marks.Duration == demanded.Duration;
            throw new ArgumentException(
                sameKind ? ClockMismatch(jsonPointer, marks) : Mismatch(jsonPointer, marks), nameof(jsonPointer));
        }
    }

    private static string ClockMismatch(string jsonPointer, FlowMarks marks) => marks.GameDay
        ? $"The field '{jsonPointer}' is counted per game day ('x-clock'): read it as such."
        : $"No schema says with 'x-clock' that the field '{jsonPointer}' is counted per game day.";

    private static string Mismatch(string jsonPointer, FlowMarks marks) => marks switch
    {
        { Rate: true, Duration: false } => $"The field '{jsonPointer}' is marked as a rate, not a duration.",
        { Rate: false, Duration: true } => $"The field '{jsonPointer}' is marked as a duration, not a rate.",
        { Rate: true, Duration: true } => $"The schema marks the field '{jsonPointer}' both as a duration and as a rate.",
        { Rate: false, Duration: false } =>
            $"No schema says with 'x-flow' whether the field '{jsonPointer}' is a duration or a rate.",
    };

    private long MinimumUnitsPerWritten(string jsonPointer, Unit[] units)
    {
        var field = NamePointer(jsonPointer);
        var name = field.AsSpan(field.LastIndexOf('/') + 1);
        if (name.EndsWith(WorldSuffix, StringComparison.Ordinal))
        {
            name = name[..^WorldSuffix.Length];
        }

        foreach (var unit in units)
        {
            if (name.EndsWith(unit.Suffix, StringComparison.Ordinal)
                && !(unit.MayBeQuotient && IsQuotient(name[..^unit.Suffix.Length])))
            {
                return unit.MinimumUnits;
            }
        }

        throw new ArgumentException($"The field '{jsonPointer}' is not written in a unit of this magnitude.", nameof(jsonPointer));
    }

    // An element of a list has no name of its own: the nearest list that has one carries the unit.
    private string NamePointer(string jsonPointer)
    {
        var field = jsonPointer;
        var slash = field.LastIndexOf('/');
        while (slash > 0 && _report.NodeAt(field[..slash]) is JsonArray)
        {
            field = field[..slash];
            slash = field.LastIndexOf('/');
        }

        return field;
    }

    // "mass_per_unit_kg" is a mass per unit of a resource, not a quotient: after "per" the symbol is a plain word.
    private static bool IsQuotient(ReadOnlySpan<char> numerator)
    {
        var cut = numerator.LastIndexOf('_');
        var symbol = numerator[(cut + 1)..].ToString();
        var afterPer = cut >= 0 && numerator[..cut].EndsWith("_per", StringComparison.Ordinal);
        return !afterPer && Array.IndexOf(UnitSymbols, symbol) >= 0;
    }

    /// <returns>The number as written in the file; null if the node is not a number.</returns>
    private static string? NumberText(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue(out JsonElement element) && element.ValueKind == JsonValueKind.Number
            ? element.GetRawText()
            : null;

    /// <returns>Why the number is not an exact amount; null if it is.</returns>
    private static string? ReadAmount(string number, long minimumUnits, out long amount)
    {
        amount = 0;
        if (!DecimalText.TryParse(number, out var numerator, out var denominator))
        {
            return ErrorMessages.AmountOutOfRange;
        }

        var units = BigInteger.DivRem(numerator * minimumUnits, denominator, out var remainder);
        if (!remainder.IsZero)
        {
            return ErrorMessages.NotAMultipleOfUnit;
        }

        if (!FitsInLong(units))
        {
            return ErrorMessages.AmountOutOfRange;
        }

        amount = (long)units;
        return null;
    }

    private static string? ReadExactRatio(string number, out Ratio factor)
    {
        factor = default;
        if (!DecimalText.TryParse(number, out var numerator, out var denominator))
        {
            return ErrorMessages.AmountOutOfRange;
        }

        var divisor = BigInteger.GreatestCommonDivisor(numerator, denominator);
        numerator /= divisor;
        denominator /= divisor;
        if (!FitsInLong(numerator) || !FitsInLong(denominator))
        {
            return ErrorMessages.AmountOutOfRange;
        }

        factor = new Ratio((long)numerator, (long)denominator);
        return null;
    }

    private static string? ReadFraction(JsonNode? node, out Ratio factor)
    {
        factor = default;
        if (node is not JsonValue value || !value.TryGetValue(out string? text))
        {
            return ErrorMessages.NotAFactor;
        }

        var parts = text.Split('/');
        if (parts.Length != 2 || !TryParseDigits(parts[0], out var numerator)
            || !TryParseDigits(parts[1], out var denominator) || denominator == 0)
        {
            return ErrorMessages.NotAFactor;
        }

        factor = new Ratio(numerator, denominator);
        return null;
    }

    private static bool TryParseDigits(string text, out long value) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

    private static bool FitsInLong(BigInteger value) => value >= long.MinValue && value <= long.MaxValue;

    private readonly record struct Unit(string Suffix, long MinimumUnits, bool MayBeQuotient = true);

    /// <summary>Reads the text of a JSON number as an exact fraction: neither double nor decimal, which round.</summary>
    private static class DecimalText
    {
        // Far beyond what a long can express in any minimum unit; it only bounds the size of the powers of ten.
        private const int LargestScale = 100;

        /// <returns>False if the number is too large or too fine to be worth expanding.</returns>
        public static bool TryParse(string number, out BigInteger numerator, out BigInteger denominator)
        {
            var exponentAt = number.IndexOfAny(['e', 'E']);
            var significand = exponentAt < 0 ? number : number[..exponentAt];
            var exponent = exponentAt < 0 ? BigInteger.Zero : Integer(number[(exponentAt + 1)..]);
            var point = significand.IndexOf('.', StringComparison.Ordinal);
            var fractionDigits = point < 0 ? 0 : significand.Length - point - 1;

            numerator = Integer(significand.Replace(".", string.Empty, StringComparison.Ordinal));
            denominator = BigInteger.One;
            var scale = exponent - fractionDigits;

            // Trailing zeros are not precision: without them, the scale tells how fine the number is.
            while (!numerator.IsZero && (numerator % 10).IsZero)
            {
                numerator /= 10;
                scale++;
            }

            if (numerator.IsZero)
            {
                return true;
            }

            if (BigInteger.Abs(scale) > LargestScale)
            {
                return false;
            }

            var power = BigInteger.Pow(10, Math.Abs((int)scale));
            (numerator, denominator) = scale.Sign < 0 ? (numerator, power) : (numerator * power, denominator);
            return true;
        }

        private static BigInteger Integer(string digits) =>
            BigInteger.Parse(digits, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }
}
