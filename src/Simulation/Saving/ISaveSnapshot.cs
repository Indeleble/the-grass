using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// The copy of the state of one system, taken at a step boundary (ADR-0012 D9). It may be read from the save thread,
/// so it touches only the copy.
/// </summary>
public interface ISaveSnapshot
{
    /// <summary>The bytes the live system would have hashed when the copy was taken.</summary>
    void WriteState(ICanonicalWriter writer);

    /// <summary>The bytes the live system would have exported when the copy was taken.</summary>
    void ExportState(ICanonicalWriter writer) => WriteState(writer);
}

/// <summary>Where <see cref="ISavableState.CaptureForSave"/> puts its copies.</summary>
public interface ISnapshotArena
{
    /// <summary>Copies the values into storage that belongs to the save until it finishes.</summary>
    ReadOnlyMemory<T> Copy<T>(ReadOnlySpan<T> source)
        where T : unmanaged;
}
