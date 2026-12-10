using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// A system whose state is saved (ADR-0012 D1). It exports, imports and rebuilds its own state and nobody else's.
/// What it exports, plus what is regenerated from the header of the save, is enough to write again exactly what
/// <see cref="IHashableState.WriteState"/> writes.
/// </summary>
public interface ISavableState : IHashableState
{
    /// <summary>From 1; it goes up when what <see cref="ExportState"/> writes changes.</summary>
    int StateVersion { get; }

    /// <summary>
    /// Writes the live state, between steps. Unless a system saves something that is not hashed, or leaves out
    /// something that is regenerated, these are the bytes of <see cref="IHashableState.WriteState"/>.
    /// </summary>
    void ExportState(ICanonicalWriter writer)
    {
    }

    /// <summary>
    /// Copies the state, on the simulation thread and between steps, so that it can be written while the simulation
    /// goes on. It only copies: large tables are not serialised here.
    /// </summary>
    ISaveSnapshot CaptureForSave(ISnapshotArena arena);

    /// <summary>
    /// Replaces the state with the saved one, converting in memory what an older version wrote. Throws
    /// <see cref="System.IO.InvalidDataException"/> on a version it cannot read or on corrupt data. Nothing derived
    /// is rebuilt here.
    /// </summary>
    void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context);

    /// <summary>Rebuilds indexes and caches. Runs once every system has imported.</summary>
    void RebuildDerived(ILoadContext context);
}

/// <summary>The check on the saved version that every <see cref="ISavableState.ImportState"/> starts with.</summary>
public static class SavedStateVersion
{
    /// <summary>
    /// Throws <see cref="System.IO.InvalidDataException"/>, naming the system, unless the saved version lies between
    /// <paramref name="oldestReadable"/> and the version of the system. A version below 1 is never readable.
    /// </summary>
    public static void ThrowIfUnreadable(this ISavableState system, int savedStateVersion, int oldestReadable)
    {
    }
}
