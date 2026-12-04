using System;

namespace TheGrass.Simulation.Hashing;

/// <summary>Canonical encoding of the state that is hashed and saved (ADR-0002 D11).</summary>
public interface ICanonicalWriter
{
    void Write(long value);

    void Write(int value);

    void Write(byte value);

    void Write(bool value);

    /// <summary>Writes two 64-bit halves, the low one first.</summary>
    void Write(Int128 value);

    /// <summary>Writes the raw bits, so -0 and 0 differ; NaN and infinity throw.</summary>
    void Write(double value);

    /// <summary>Writes the UTF-8 byte length as an int and then the bytes.</summary>
    void Write(string value);

    /// <summary>Writes the bytes as they are, with no length in front.</summary>
    void Write(ReadOnlySpan<byte> value);

    /// <summary>Writes the number of elements that goes in front of a collection.</summary>
    void WriteCount(int count);
}
