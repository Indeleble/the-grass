using System;

namespace TheGrass.Simulation.Geometry;

public readonly struct Mm2 : IEquatable<Mm2>
{
    public Mm2(int x, int z) => throw new NotImplementedException();

    public int X => throw new NotImplementedException();

    public int Z => throw new NotImplementedException();

    public static bool operator ==(Mm2 left, Mm2 right) => left.Equals(right);

    public static bool operator !=(Mm2 left, Mm2 right) => !left.Equals(right);

    public bool Equals(Mm2 other) => throw new NotImplementedException();

    public override bool Equals(object? obj) => throw new NotImplementedException();

    public override int GetHashCode() => throw new NotImplementedException();
}
