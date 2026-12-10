using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace TheGrass.Simulation.Hashing;

/// <summary>In-memory <see cref="ICanonicalReader"/>: the reverse of <see cref="CanonicalWriter"/>.</summary>
public sealed class CanonicalReader(ReadOnlyMemory<byte> bytes) : ICanonicalReader
{
    private int _position;

    public long ReadInt64() => BinaryPrimitives.ReadInt64LittleEndian(Take(sizeof(long)));

    public int ReadInt32() => BinaryPrimitives.ReadInt32LittleEndian(Take(sizeof(int)));

    public byte ReadByte() => Take(sizeof(byte))[0];

    public bool ReadBoolean() => ReadByte() != 0;

    public Int128 ReadInt128()
    {
        // The low half goes first.
        var low = unchecked((ulong)ReadInt64());
        return new Int128(unchecked((ulong)ReadInt64()), low);
    }

    public double ReadDouble() => BitConverter.Int64BitsToDouble(ReadInt64());

    public string ReadString() => Encoding.UTF8.GetString(Take(ReadInt32()));

    public void ReadBytes(Span<byte> destination) => Take(destination.Length).CopyTo(destination);

    public int ReadCount()
    {
        var count = ReadInt32();
        return count >= 0 ? count : throw new InvalidDataException($"Negative number of elements ({count}).");
    }

    private ReadOnlySpan<byte> Take(int length)
    {
        var left = bytes.Length - _position;
        if (length < 0 || length > left)
        {
            throw new InvalidDataException($"The data is cut short ({length} bytes asked for, {left} left).");
        }

        var taken = bytes.Span.Slice(_position, length);
        _position += length;
        return taken;
    }
}
