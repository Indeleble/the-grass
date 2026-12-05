using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Resources;

/// <summary>The closed set of units of a resource; zero is left out so that <c>default</c> is no unit.</summary>
public enum ResourceUnit
{
    CubicMetre = 1,
    Kilogram = 2,
    Litre = 3,
    Piece = 4,
}

public static class ResourceUnits
{
    /// <summary>The unit written as <paramref name="text"/> in data/.</summary>
    public static ResourceUnit Parse(string text) => text switch
    {
        "m3" => ResourceUnit.CubicMetre,
        "kg" => ResourceUnit.Kilogram,
        "l" => ResourceUnit.Litre,
        "pieza" => ResourceUnit.Piece,
        _ => throw new FormatException($"'{text}' is not a unit; the units are 'm3', 'kg', 'l' and 'pieza'."),
    };

    /// <summary>How many of the minimum units of ADR-0004, the ones amounts are stored in, make one unit.</summary>
    public static long MinimumUnitsPerUnit(this ResourceUnit unit) => unit switch
    {
        // Universal constants, not balance: cm3 per m3, g per kg, tenths of a litre, whole pieces.
        ResourceUnit.CubicMetre => 1_000_000,
        ResourceUnit.Kilogram => 1_000,
        ResourceUnit.Litre => 10,
        ResourceUnit.Piece => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Not a resource unit."),
    };

    /// <summary>Converts an amount written in <paramref name="unit"/> to its minimum units, never rounding.</summary>
    public static long ToMinimumUnits(this ResourceUnit unit, Ratio amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount.Numerator, nameof(amount));

        Int128 scaled = (Int128)amount.Numerator * unit.MinimumUnitsPerUnit();
        (Int128 whole, Int128 rest) = Int128.DivRem(scaled, amount.Denominator);
        if (rest != 0)
        {
            throw new ArgumentException(
                $"{amount.Numerator}/{amount.Denominator} is not a whole number of minimum units of {unit}.",
                nameof(amount));
        }

        return checked((long)whole);
    }
}
