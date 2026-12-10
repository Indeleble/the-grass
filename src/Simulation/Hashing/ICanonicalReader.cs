using System;

namespace TheGrass.Simulation.Hashing;

/// <summary>
/// Reads back what an <see cref="ICanonicalWriter"/> wrote (ADR-0012, "Interfaces"). Whatever cannot be read
/// throws <see cref="System.IO.InvalidDataException"/>.
/// </summary>
public interface ICanonicalReader
{
    long ReadInt64();

    int ReadInt32();

    byte ReadByte();

    bool ReadBoolean();

    Int128 ReadInt128();

    double ReadDouble();

    string ReadString();

    /// <summary>Fills the whole of <paramref name="destination"/>.</summary>
    void ReadBytes(Span<byte> destination);

    /// <summary>
    /// Reads the number of elements that goes in front of a collection. Never more than the bytes left, so the caller
    /// can reserve room for them: every element takes at least a byte.
    /// </summary>
    int ReadCount();
}
