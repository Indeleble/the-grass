using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Text;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Hashing;

/// <summary>In-memory <see cref="ICanonicalWriter"/>: little-endian, fixed width (ADR-0002 D11).</summary>
public sealed class CanonicalWriter : ICanonicalWriter
{
    // Strict: a lenient encoder would turn different invalid texts into the same bytes. The reader decodes with it too.
    internal static readonly UTF8Encoding StrictUtf8 = new(
        encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly ArrayBufferWriter<byte> _buffer = new();

    /// <summary>Valid until the next write or reset.</summary>
    public ReadOnlySpan<byte> WrittenBytes => _buffer.WrittenSpan;

    public ulong ComputeHash() => XxHash64.Hash(WrittenBytes, seed: 0);

    public void Reset() => _buffer.ResetWrittenCount();

    public void Write(long value)
    {
        BinaryPrimitives.WriteInt64LittleEndian(_buffer.GetSpan(sizeof(long)), value);
        _buffer.Advance(sizeof(long));
    }

    public void Write(int value)
    {
        BinaryPrimitives.WriteInt32LittleEndian(_buffer.GetSpan(sizeof(int)), value);
        _buffer.Advance(sizeof(int));
    }

    public void Write(byte value)
    {
        _buffer.GetSpan(sizeof(byte))[0] = value;
        _buffer.Advance(sizeof(byte));
    }

    public void Write(bool value) => Write(value ? (byte)1 : (byte)0);

    public void Write(Int128 value)
    {
        Write(unchecked((long)(ulong)value));
        Write(unchecked((long)(ulong)(value >> 64)));
    }

    public void Write(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("NaN and infinity cannot enter the state.", nameof(value));
        }

        Write(BitConverter.DoubleToInt64Bits(value));
    }

    public void Write(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        // Counting first rejects invalid text before anything is written.
        var length = StrictUtf8.GetByteCount(value);
        Write(length);
        _buffer.Advance(StrictUtf8.GetBytes(value, _buffer.GetSpan(length)));
    }

    public void Write(ReadOnlySpan<byte> value) => _buffer.Write(value);

    public void WriteCount(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        Write(count);
    }
}
