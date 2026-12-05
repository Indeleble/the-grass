using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Resources;

/// <summary>Exact mass of an amount of a resource (F2).</summary>
/// <param name="Whole">The whole grams.</param>
/// <param name="RemainderGrams">The fraction of a gram left over, from zero to below one.</param>
public readonly record struct ResourceMass(Mass Whole, Ratio RemainderGrams)
{
    /// <param name="resource">The definition the amount belongs to.</param>
    /// <param name="quantity">The amount, in the minimum units of the unit of the resource.</param>
    public static ResourceMass Of(ResourceDefinition resource, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);

        long minimumUnitsPerUnit = resource.Unit.MinimumUnitsPerUnit();

        // The product of two longs always fits in an Int128; only the grams have to fit in a long.
        Int128 product = (Int128)quantity * resource.MassPerUnit.Grams;
        (Int128 grams, Int128 rest) = Int128.DivRem(product, minimumUnitsPerUnit);
        return new ResourceMass(new Mass(checked((long)grams)), new Ratio((long)rest, minimumUnitsPerUnit));
    }
}
