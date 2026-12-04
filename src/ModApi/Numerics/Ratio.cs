using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact fraction of two <see cref="long"/> values (ADR-0004).</summary>
public readonly record struct Ratio : IComparable<Ratio>
{
    // Stored shifted so that the zeroed memory of default(Ratio) reads as 0/1.
    private readonly long _denominatorMinusOne;

    public Ratio(long numerator, long denominator)
    {
        if (denominator == 0)
        {
            throw new ArgumentException("The denominator cannot be zero.", nameof(denominator));
        }

        // Int128 because negating long.MinValue does not fit in a long before reducing.
        int sign = denominator < 0 ? -1 : 1;
        Int128 signedNumerator = (Int128)numerator * sign;
        Int128 positiveDenominator = (Int128)denominator * sign;
        Int128 divisor = GreatestCommonDivisor(Int128.Abs(signedNumerator), positiveDenominator);

        Numerator = checked((long)(signedNumerator / divisor));
        _denominatorMinusOne = checked((long)(positiveDenominator / divisor)) - 1;
    }

    public long Numerator { get; }

    public long Denominator => _denominatorMinusOne + 1;

    /// <summary>Parses unsigned digits with an optional decimal point, e.g. "4" or "0.25".</summary>
    public static Ratio ParseDecimal(ReadOnlySpan<char> text)
    {
        int point = text.IndexOf('.');
        ReadOnlySpan<char> integerPart = point < 0 ? text : text[..point];
        ReadOnlySpan<char> fractionPart = point < 0 ? default : text[(point + 1)..];
        if (!IsDigitSequence(integerPart) || (point >= 0 && !IsDigitSequence(fractionPart)))
        {
            throw new FormatException($"'{text}' is not a decimal number.");
        }

        long numerator = AppendDigits(AppendDigits(0, integerPart), fractionPart);
        long denominator = 1;
        for (int i = 0; i < fractionPart.Length; i++)
        {
            denominator = checked(denominator * 10);
        }

        return new Ratio(numerator, denominator);
    }

    /// <summary>Returns the floor of <paramref name="amount"/> times this ratio.</summary>
    public long FloorOf(long amount)
    {
        Int128 product = (Int128)amount * Numerator;
        Int128 quotient = product / Denominator;

        // Integer division truncates toward zero, which is one above the floor for negative results.
        if (product % Denominator < 0)
        {
            quotient--;
        }

        return checked((long)quotient);
    }

    // Denominators are positive, so cross-multiplying keeps the order, and the product of two
    // longs always fits in an Int128.
    public int CompareTo(Ratio other) =>
        ((Int128)Numerator * other.Denominator).CompareTo((Int128)other.Numerator * Denominator);

    public static bool operator <(Ratio left, Ratio right) => left.CompareTo(right) < 0;

    public static bool operator >(Ratio left, Ratio right) => left.CompareTo(right) > 0;

    public static bool operator <=(Ratio left, Ratio right) => left.CompareTo(right) <= 0;

    public static bool operator >=(Ratio left, Ratio right) => left.CompareTo(right) >= 0;

    private static Int128 GreatestCommonDivisor(Int128 first, Int128 second)
    {
        while (second != 0)
        {
            (first, second) = (second, first % second);
        }

        return first;
    }

    private static bool IsDigitSequence(ReadOnlySpan<char> text)
    {
        return !text.IsEmpty && text.IndexOfAnyExceptInRange('0', '9') < 0;
    }

    private static long AppendDigits(long value, ReadOnlySpan<char> digits)
    {
        foreach (char digit in digits)
        {
            value = checked((value * 10) + (digit - '0'));
        }

        return value;
    }
}
