using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace TheGrass.Simulation.Hashing;

/// <summary>In-memory <see cref="ICanonicalReader"/>: the reverse of <see cref="CanonicalWriter"/>.</summary>
public sealed class CanonicalReader(ReadOnlyMemory<byte> bytes) : ICanonicalReader
{
    private int _position;

    private int BytesLeft => bytes.Length - _position;

    /// <summary>Whether everything has been read.</summary>
    internal bool AtEnd => BytesLeft == 0;

    public long ReadInt64() => BinaryPrimitives.ReadInt64LittleEndian(Take(sizeof(long)));

    public int ReadInt32() => BinaryPrimitives.ReadInt32LittleEndian(Take(sizeof(int)));

    public byte ReadByte() => Take(sizeof(byte))[0];

    public bool ReadBoolean() => ReadByte() switch
    {
        0 => false,
        1 => true,
        var other => throw new InvalidDataException($"A boolean must be 0 or 1 ({other} read)."),
    };

    public Int128 ReadInt128()
    {
        // The low half goes first.
        var low = unchecked((ulong)ReadInt64());
        return new Int128(unchecked((ulong)ReadInt64()), low);
    }

    public double ReadDouble()
    {
        var value = BitConverter.Int64BitsToDouble(ReadInt64());
        return double.IsFinite(value)
            ? value
            : throw new InvalidDataException("NaN and infinity cannot be part of the state.");
    }

    public string ReadString()
    {
        var text = Take(ReadInt32());
        try
        {
            return CanonicalWriter.StrictUtf8.GetString(text);
        }
        catch (DecoderFallbackException error)
        {
            throw new InvalidDataException("A text is not valid UTF-8.", error);
        }
    }

    public void ReadBytes(Span<byte> destination) => Take(destination.Length).CopyTo(destination);

    public int ReadCount()
    {
        var count = ReadInt32();
        if (count < 0)
        {
            throw new InvalidDataException($"Negative number of elements ({count}).");
        }

        // Every element takes at least a byte: checked here, before the caller reserves room for them.
        return count <= BytesLeft
            ? count
            : throw new InvalidDataException($"More elements than data ({count} elements, {BytesLeft} bytes left).");
    }

    private ReadOnlySpan<byte> Take(int length)
    {
        if (length < 0 || length > BytesLeft)
        {
            throw new InvalidDataException($"The data is cut short ({length} bytes asked for, {BytesLeft} left).");
        }

        var taken = bytes.Span.Slice(_position, length);
        _position += length;
        return taken;
    }
}
