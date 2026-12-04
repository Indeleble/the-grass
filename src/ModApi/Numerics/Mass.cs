namespace TheGrass.ModApi.Numerics;

/// <summary>Exact mass (ADR-0004).</summary>
public readonly record struct Mass(long Grams)
{
    public static Mass operator +(Mass left, Mass right) => new(checked(left.Grams + right.Grams));

    public static Mass operator -(Mass left, Mass right) => new(checked(left.Grams - right.Grams));

    public static bool operator <(Mass left, Mass right) => left.Grams < right.Grams;

    public static bool operator >(Mass left, Mass right) => left.Grams > right.Grams;

    public static bool operator <=(Mass left, Mass right) => left.Grams <= right.Grams;

    public static bool operator >=(Mass left, Mass right) => left.Grams >= right.Grams;
}
