using System;

namespace TheGrass.Simulation.Hashing;

/// <summary>In-memory <see cref="ICanonicalWriter"/>: little-endian, fixed width (ADR-0002 D11).</summary>
public sealed class CanonicalWriter : ICanonicalWriter
{
    public ReadOnlySpan<byte> WrittenBytes => throw new NotImplementedException();

    public ulong ComputeHash() => throw new NotImplementedException();

    public void Reset() => throw new NotImplementedException();

    public void Write(long value) => throw new NotImplementedException();

    public void Write(int value) => throw new NotImplementedException();

    public void Write(byte value) => throw new NotImplementedException();

    public void Write(bool value) => throw new NotImplementedException();

    public void Write(Int128 value) => throw new NotImplementedException();

    public void Write(double value) => throw new NotImplementedException();

    public void Write(string value) => throw new NotImplementedException();

    public void Write(ReadOnlySpan<byte> value) => throw new NotImplementedException();

    public void WriteCount(int count) => throw new NotImplementedException();
}
