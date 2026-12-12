using System;
using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The fields that several resource commands share. Whatever a constructor or a shape check would refuse throws
/// <see cref="InvalidDataException"/> instead, so that loading never sees another exception (TD-314).
/// </summary>
internal static class ResourceCommandFields
{
    // Every command that carries a quantity refuses one that is not above zero.
    public static long ReadQuantity(ICanonicalReader reader)
    {
        var quantity = reader.ReadInt64();
        Require(quantity > 0, $"the quantity {quantity} is not above zero");
        return quantity;
    }

    public static CellIndex ReadCell(ICanonicalReader reader)
    {
        var cell = reader.ReadInt32();
        Require(cell >= 0, $"the cell {cell} is negative");
        return new CellIndex(cell);
    }

    /// <summary>The enumerations of these commands are written as a byte.</summary>
    public static TEnum ReadKind<TEnum>(ICanonicalReader reader)
        where TEnum : struct, Enum
    {
        var value = (TEnum)Enum.ToObject(typeof(TEnum), reader.ReadByte());
        Require(Enum.IsDefined(value), $"{value} is not a {typeof(TEnum).Name}");
        return value;
    }

    public static void WriteSums(ImmutableArray<Int128> sums, ICanonicalWriter writer)
    {
        writer.WriteCount(sums.Length);
        foreach (var sum in sums)
        {
            writer.Write(sum);
        }
    }

    public static ImmutableArray<Int128> ReadSums(ICanonicalReader reader)
    {
        var sums = ImmutableArray.CreateBuilder<Int128>(reader.ReadCount());
        for (var at = 0; at < sums.Capacity; at++)
        {
            sums.Add(reader.ReadInt128());
        }

        return sums.MoveToImmutable();
    }

    public static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw Corrupt(problem);
        }
    }

    public static InvalidDataException Corrupt(string problem, Exception? inner = null) =>
        new($"A resource command is corrupt: {problem}.", inner);

    /// <summary>For a load integer that names nothing, which only a bug can make: it is never saved as another.</summary>
    public static InvalidOperationException Unnamed(string what) =>
        new($"A resource command cannot be written: {what} names nothing in the content of this game.");
}
