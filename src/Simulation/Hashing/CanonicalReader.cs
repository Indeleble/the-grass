using System;

namespace TheGrass.Simulation.Hashing;

/// <summary>In-memory <see cref="ICanonicalReader"/>.</summary>
public sealed class CanonicalReader : ICanonicalReader
{
    public CanonicalReader(ReadOnlyMemory<byte> bytes)
    {
    }

    public long ReadInt64() => throw new NotImplementedException();

    public int ReadInt32() => throw new NotImplementedException();

    public byte ReadByte() => throw new NotImplementedException();

    public bool ReadBoolean() => throw new NotImplementedException();

    public Int128 ReadInt128() => throw new NotImplementedException();

    public double ReadDouble() => throw new NotImplementedException();

    public string ReadString() => throw new NotImplementedException();

    public void ReadBytes(Span<byte> destination) => throw new NotImplementedException();

    public int ReadCount() => throw new NotImplementedException();
}
