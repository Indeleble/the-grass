using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>An entity of any table: its kind and its id inside that table (ADR-0006 D1).</summary>
public readonly record struct FootprintOwner(byte Kind, long Id) : IComparable<FootprintOwner>
{
    public static bool operator <(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) < 0;

    public static bool operator <=(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) <= 0;

    public static bool operator >(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) > 0;

    public static bool operator >=(FootprintOwner left, FootprintOwner right) => left.CompareTo(right) >= 0;

    public int CompareTo(FootprintOwner other) => throw new NotImplementedException();
}

/// <summary>The entities that touch each chunk of the grid.</summary>
public sealed class FootprintIndex
{
    public void Add(FootprintOwner owner, GridFootprint footprint) => throw new NotImplementedException();

    public void Remove(FootprintOwner owner) => throw new NotImplementedException();

    public void Move(FootprintOwner owner, GridFootprint footprint) => throw new NotImplementedException();

    public ReadOnlySpan<FootprintOwner> InChunk(TerrainChunk chunk) => throw new NotImplementedException();
}
