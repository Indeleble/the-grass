using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Hashing;

/// <summary>Writes a whole column of values at once (ADR-0006, D8).</summary>
public static class CanonicalBlock
{
    /// <summary>
    /// Writes the same bytes as writing every field of every value in declaration order, with no count
    /// in front. A type whose memory is not that encoding, for instance a struct with padding, throws
    /// <see cref="InvalidOperationException"/>; NaN or infinity throw <see cref="ArgumentException"/>.
    /// Nothing is written when it throws.
    /// </summary>
    public static void WriteBlock<T>(this ICanonicalWriter writer, ReadOnlySpan<T> values)
        where T : unmanaged
    {
        // Only on a little-endian machine is the memory of the values already little-endian.
        if (!BitConverter.IsLittleEndian || Layout<T>.DoubleOffsets is not { } doubleOffsets)
        {
            throw new InvalidOperationException(
                $"'{typeof(T)}' cannot be written in bulk on this machine; write it field by field.");
        }

        var bytes = MemoryMarshal.AsBytes(values);
        if (!AreFinite(bytes, Unsafe.SizeOf<T>(), doubleOffsets))
        {
            throw new ArgumentException("NaN and infinity cannot enter the state.", nameof(values));
        }

        writer.Write(bytes);
    }

    private static bool AreFinite(ReadOnlySpan<byte> bytes, int valueSize, int[] doubleOffsets)
    {
        foreach (var offset in doubleOffsets)
        {
            for (var at = offset; at < bytes.Length; at += valueSize)
            {
                if (!double.IsFinite(MemoryMarshal.Read<double>(bytes[at..])))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // Where the doubles of a value are, or null if its memory cannot be written as it is: its fields
    // must be types with a fixed canonical form, in declaration order and with no gap between them.
    private static int[]? FindDoubleOffsets(Type type, int size)
    {
        var doubleOffsets = new List<int>();
        var covered = 0;
        var isCanonical = TryCover(type, ref covered, doubleOffsets);
        return isCanonical && covered == size ? [.. doubleOffsets] : null;
    }

    private static bool TryCover(Type type, ref int covered, List<int> doubleOffsets)
    {
        var leafSize = LeafSize(type);
        if (leafSize > 0)
        {
            if (type == typeof(double))
            {
                doubleOffsets.Add(covered);
            }

            covered += leafSize;
            return true;
        }

        // Any other primitive has no canonical form, and only a sequential layout keeps the order.
        if (type.IsPrimitive || !type.IsValueType || !type.IsLayoutSequential)
        {
            return false;
        }

        // Metadata tokens follow the declaration order, which reflection alone does not promise.
        var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .OrderBy(field => field.MetadataToken);
        foreach (var field in fields)
        {
            if (!TryCover(field.FieldType, ref covered, doubleOffsets))
            {
                return false;
            }
        }

        return true;
    }

    // Universal sizes of the types the canonical form accepts; an enum counts as its underlying type.
    private static int LeafSize(Type type) => Type.GetTypeCode(type) switch
    {
        TypeCode.Boolean or TypeCode.SByte or TypeCode.Byte => sizeof(byte),
        TypeCode.Int16 or TypeCode.UInt16 => sizeof(short),
        TypeCode.Int32 or TypeCode.UInt32 => sizeof(int),
        TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Double => sizeof(long),
        _ => 0,
    };

    // The layout of a type never changes, so it is examined once.
    private static class Layout<T>
        where T : unmanaged
    {
        public static readonly int[]? DoubleOffsets = FindDoubleOffsets(typeof(T), Unsafe.SizeOf<T>());
    }
}
