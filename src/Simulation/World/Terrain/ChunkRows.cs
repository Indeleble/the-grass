using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The rows of a sparse layer that belong to one chunk, in ascending key order (ADR-0008 D9). Valid only
/// until the layer changes.
/// </summary>
public readonly ref struct ChunkRows<TRow>
    where TRow : unmanaged
{
    public Enumerator GetEnumerator() => throw new NotImplementedException();

    public ref struct Enumerator
    {
        public readonly TRow Current => throw new NotImplementedException();

        public bool MoveNext() => throw new NotImplementedException();
    }
}
